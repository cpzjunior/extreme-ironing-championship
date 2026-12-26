using System;
using Microsoft.Xna.Framework.Input;
using ExtremeIroningChampionship.Core;
using ExtremeIroningChampionship.Core.Controllers;
using ExtremeIroningChampionship.Rendering;
using ExtremeIroningChampionship.Settings;
using Vector2 = System.Numerics.Vector2;

namespace ExtremeIroningChampionship.Input;

/// <summary>Creates the controller that matches the player's chosen <see cref="ControlScheme"/>.</summary>
public static class AthleteControllerFactory
{
    /// <summary>Returns a controller for a scheme.</summary>
    /// <param name="scheme">Chosen device.</param>
    /// <param name="input">Shared input snapshot.</param>
    public static IAthleteController Create(ControlScheme scheme, InputState input) => scheme switch
    {
        ControlScheme.Mouse => new MouseAthleteController(input),
        ControlScheme.Gamepad => new GamePadAthleteController(input),
        ControlScheme.Touch => new TouchAthleteController(input),
        _ => new KeyboardAthleteController(input),
    };
}

/// <summary>Arrows or WASD to move, Space to jump and steam, X or K for tricks, E or J for actions, Enter to finish.</summary>
public sealed class KeyboardAthleteController : IAthleteController
{
    private readonly InputState _input;

    /// <summary>Creates the controller.</summary>
    /// <param name="input">Shared input snapshot.</param>
    public KeyboardAthleteController(InputState input)
    {
        _input = input;
    }

    /// <inheritdoc />
    public AthleteCommand GetCommand(IPerformanceView view, float deltaSeconds) => new(
        new Vector2(Axis(Keys.Left, Keys.A, Keys.Right, Keys.D), Axis(Keys.Up, Keys.W, Keys.Down, Keys.S)),
        JumpPressed: _input.Pressed(Keys.Space),
        JumpHeld: _input.IsDown(Keys.Space),
        TrickPressed: _input.Pressed(Keys.X) || _input.Pressed(Keys.K),
        ActionPressed: _input.Pressed(Keys.E) || _input.Pressed(Keys.J),
        ActionHeld: _input.IsDown(Keys.E) || _input.IsDown(Keys.J),

        // Alt+Enter is fullscreen, so it must not call the judges.
        FinishPressed: _input.Pressed(Keys.Enter) && !_input.FullscreenToggle);

    /// <summary>-1, 0 or 1 from two pairs of keys; opposite keys cancel out.</summary>
    private float Axis(Keys negative, Keys negativeAlternative, Keys positive, Keys positiveAlternative) =>
        (_input.IsDown(positive) || _input.IsDown(positiveAlternative) ? 1f : 0f)
        - (_input.IsDown(negative) || _input.IsDown(negativeAlternative) ? 1f : 0f);
}

/// <summary>
/// Keyboard on the course and mouse on the cloth: the iron follows the cursor, the left button
/// presses it, the right one gives steam and the middle one strikes a pose.
/// </summary>
public sealed class MouseAthleteController : IAthleteController
{
    /// <summary>Distance at which the iron moves at full speed towards the cursor.</summary>
    private const float FullSpeedDistance = 45f;

    private readonly InputState _input;
    private readonly KeyboardAthleteController _keyboard;

    /// <summary>Creates the controller.</summary>
    /// <param name="input">Shared input snapshot.</param>
    public MouseAthleteController(InputState input)
    {
        _input = input;
        _keyboard = new KeyboardAthleteController(input);
    }

    /// <inheritdoc />
    public AthleteCommand GetCommand(IPerformanceView view, float deltaSeconds)
    {
        var keys = _keyboard.GetCommand(view, deltaSeconds);
        if (view.Station is not { } station)
        {
            return keys;
        }

        var move = TowardsCursor(_input.MousePosition, station.Iron);
        var trick = keys.TrickPressed || _input.MiddleClicked;
        if (trick && keys.Move.Y != 0f)
        {
            // W or S still chooses the pose.
            move.Y = keys.Move.Y;
        }

        return keys with
        {
            Move = move,
            JumpHeld = keys.JumpHeld || _input.RightHeld,
            ActionHeld = keys.ActionHeld || _input.LeftHeld,
            TrickPressed = trick,
        };
    }

    /// <summary>
    /// Direction from the iron to a cursor or a finger. Only a direction is sent: the rules move
    /// the iron, so they are never faster than the keys.
    /// </summary>
    /// <param name="cursor">Position on the virtual screen.</param>
    /// <param name="iron">Center of the iron, in cloth units.</param>
    public static Vector2 TowardsCursor(Microsoft.Xna.Framework.Vector2 cursor, Vector2 iron)
    {
        var move = (IroningView.ScreenToCloth(cursor) - iron) / FullSpeedDistance;
        return move.LengthSquared() > 1f ? Vector2.Normalize(move) : move;
    }
}

/// <summary>Fingers on the screen (see <see cref="TouchAthlete"/>). A keyboard still works, if there is one.</summary>
public sealed class TouchAthleteController : IAthleteController
{
    private readonly InputState _input;
    private readonly KeyboardAthleteController _keyboard;

    /// <summary>Creates the controller.</summary>
    /// <param name="input">Shared input snapshot.</param>
    public TouchAthleteController(InputState input)
    {
        _input = input;
        _keyboard = new KeyboardAthleteController(input);
    }

    /// <summary>State of the fingers, which is also drawn.</summary>
    public TouchAthlete Fingers { get; } = new();

    /// <inheritdoc />
    public AthleteCommand GetCommand(IPerformanceView view, float deltaSeconds)
    {
        // Read every step, even with a key down, or it would miss a finger that leaves.
        var fingers = Fingers.Read(_input.Touches, view);
        return _input.UsingTouch ? fingers : _keyboard.GetCommand(view, deltaSeconds);
    }
}

/// <summary>Left stick or D-pad to move, A to jump, X for tricks, B or RT for actions, LT for steam, Y to finish.</summary>
public sealed class GamePadAthleteController : IAthleteController
{
    private const float DeadZone = 0.2f;
    private const float TriggerThreshold = 0.4f;

    private readonly InputState _input;

    /// <summary>Creates the controller.</summary>
    /// <param name="input">Shared input snapshot.</param>
    public GamePadAthleteController(InputState input)
    {
        _input = input;
    }

    /// <inheritdoc />
    public AthleteCommand GetCommand(IPerformanceView view, float deltaSeconds)
    {
        var pad = _input.Pad;

        // MonoGame's stick points up with positive Y; the game's Y points down.
        var move = new Vector2(pad.ThumbSticks.Left.X, -pad.ThumbSticks.Left.Y);
        move = new Vector2(Filter(move.X), Filter(move.Y));
        move.X = _input.IsDown(Buttons.DPadLeft) ? -1f : _input.IsDown(Buttons.DPadRight) ? 1f : move.X;
        move.Y = _input.IsDown(Buttons.DPadUp) ? -1f : _input.IsDown(Buttons.DPadDown) ? 1f : move.Y;

        return new AthleteCommand(
            move,
            JumpPressed: _input.Pressed(Buttons.A),
            JumpHeld: _input.IsDown(Buttons.A) || pad.Triggers.Left > TriggerThreshold,
            TrickPressed: _input.Pressed(Buttons.X),
            ActionPressed: _input.Pressed(Buttons.B),
            ActionHeld: _input.IsDown(Buttons.B) || pad.Triggers.Right > TriggerThreshold,
            FinishPressed: _input.Pressed(Buttons.Y));
    }

    /// <summary>Ignores tiny stick movements.</summary>
    private static float Filter(float value) => MathF.Abs(value) < DeadZone ? 0f : value;
}
