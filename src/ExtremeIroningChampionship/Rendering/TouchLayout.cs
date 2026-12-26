using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using ExtremeIroningChampionship.Core;
using ExtremeIroningChampionship.Input;

namespace ExtremeIroningChampionship.Rendering;

/// <summary>Buttons that menus show on the screen for fingers, like the ones of an arcade cabinet.</summary>
public enum MenuButton
{
    /// <summary>Previous row.</summary>
    Up,

    /// <summary>Next row.</summary>
    Down,

    /// <summary>Previous value of the row.</summary>
    Left,

    /// <summary>Next value of the row.</summary>
    Right,

    /// <summary>Choose the row.</summary>
    Confirm,

    /// <summary>Leave the screen.</summary>
    Back,
}

/// <summary>What a finger can do during an event.</summary>
public enum TouchControl
{
    /// <summary>Jump; held, jumps higher.</summary>
    Jump,

    /// <summary>Trick in the air.</summary>
    Trick,

    /// <summary>Set up the board at this station.</summary>
    SetUp,

    /// <summary>Push the board to the left.</summary>
    PushLeft,

    /// <summary>Push the board to the right.</summary>
    PushRight,

    /// <summary>Move the iron, pressed against the cloth.</summary>
    Cloth,

    /// <summary>Steam while held.</summary>
    Steam,

    /// <summary>Pose: arm to the sky. The poses follow the order of <see cref="PoseKind"/>.</summary>
    OneArm,

    /// <summary>Pose: flamingo.</summary>
    Flamingo,

    /// <summary>Pose: bow.</summary>
    Bow,

    /// <summary>Show the garment to the judges.</summary>
    Finish,
}

/// <summary>
/// Where the on-screen buttons of the touch controls sit, on the 1280x720 virtual screen.
/// Shared by the drawing and the input, so what is seen is what is touched.
/// </summary>
public static class TouchLayout
{
    /// <summary>Center of the pause button: in the corner, on the bar.</summary>
    public static readonly Vector2 Pause = new(1248f, 25f);

    /// <summary>Drawn radius of the pause button.</summary>
    public const float PauseRadius = 21f;

    /// <summary>Where the stick is drawn while nobody holds it.</summary>
    public static readonly Vector2 StickHome = new(130f, 590f);

    /// <summary>Center of the jump button: under the right thumb.</summary>
    public static readonly Vector2 Jump = new(1166f, 606f);

    /// <summary>Center of the trick button: the thumb slides to it from the jump.</summary>
    public static readonly Vector2 Trick = new(1000f, 636f);

    /// <summary>Center of the button that sets up the board, only shown at a station.</summary>
    public static readonly Vector2 SetUp = new(1180f, 420f);

    /// <summary>Center of the arrow that pushes the board to the left.</summary>
    public static readonly Vector2 PushLeft = new(116f, 600f);

    /// <summary>Center of the arrow that pushes the board to the right.</summary>
    public static readonly Vector2 PushRight = new(1164f, 600f);

    /// <summary>Center of the steam button: held by the left thumb while the right hand irons.</summary>
    public static readonly Vector2 Steam = new(106f, 606f);

    /// <summary>Button that delivers the garment: far from both thumbs, because it ends the event.</summary>
    public static readonly Rectangle Finish = new(20, 66, 200, 60);

    /// <summary>
    /// The iron goes this far from the finger, or the hand would hide it. There is free space
    /// below the cloth, so its last row can still be reached.
    /// </summary>
    public static readonly Vector2 IronOffset = new(0f, -52f);

    /// <summary>Drawn radius of the largest buttons: jump, steam and the two arrows.</summary>
    public const float LargeRadius = 74f;

    /// <summary>Drawn radius of the trick button and of the one that sets up the board.</summary>
    public const float MediumRadius = 56f;

    /// <summary>Drawn radius of a pose button.</summary>
    public const float PoseRadius = 44f;

    /// <summary>Center of the directional pad of the menus: under the left thumb, beside the rows.</summary>
    public static readonly Vector2 MenuPad = new(106f, 420f);

    /// <summary>Drawn radius of the directional pad.</summary>
    public const float MenuPadRadius = 96f;

    /// <summary>Center of the button that chooses the row: under the right thumb.</summary>
    public static readonly Vector2 MenuConfirm = new(1174f, 450f);

    /// <summary>Drawn radius of the button that chooses the row.</summary>
    public const float MenuConfirmRadius = 70f;

    /// <summary>Center of the button that leaves the screen: above the other one, and smaller.</summary>
    public static readonly Vector2 MenuBack = new(1174f, 290f);

    /// <summary>Drawn radius of the button that leaves the screen.</summary>
    public const float MenuBackRadius = 46f;

    /// <summary>How far down the menu buttons go on screens with something to read above a menu at the bottom.</summary>
    public const float LowMenuShift = 176f;

    /// <summary>The middle of the pad has no direction, so an indecisive tap does nothing.</summary>
    private const float MenuPadDeadZone = 18f;

    /// <summary>Fingers are imprecise: buttons react a little outside their drawing.</summary>
    private const float Margin = 22f;

    /// <summary>The pose buttons are side by side, so half of the gap between them belongs to each.</summary>
    private const float PoseMargin = 10f;

    /// <summary>Height of the bar at the top of the event.</summary>
    private const float BarHeight = 50f;

    /// <summary>Center of the button of a pose, beside the steam.</summary>
    /// <param name="pose">The pose.</param>
    public static Vector2 PoseButton(PoseKind pose) => new(250f + (int)pose * 108f, 650f);

    /// <summary>True if a finger that lands here takes the stick: anywhere on the left half, below the bar.</summary>
    /// <param name="point">Position on the virtual screen; negative on the black bars.</param>
    public static bool IsOnStickSide(Vector2 point) => point.X < GameInfo.VirtualWidth / 2f && point.Y > BarHeight;

    /// <summary>The control of the event at a point, or null.</summary>
    /// <param name="point">Position on the virtual screen; outside of it on the black bars.</param>
    /// <param name="phase">Phase of the event: each one has its own controls.</param>
    /// <param name="atStation">True if the board can be set up here.</param>
    public static TouchControl? ControlAt(Vector2 point, PerformancePhase phase, bool atStation)
    {
        if (IsOnPause(point) || point.Y <= BarHeight)
        {
            return null;
        }

        switch (phase)
        {
            case PerformancePhase.Countdown:
            case PerformancePhase.Approach:
                if (atStation && IsOn(TowardsLeft(point, SetUp), SetUp, MediumRadius))
                {
                    return TouchControl.SetUp;
                }

                // Between the two, the closest one: there is no gap where a finger does nothing.
                var toJump = Vector2.Distance(TowardsLeft(point, Jump), Jump) - LargeRadius;
                var toTrick = Vector2.Distance(point, Trick) - MediumRadius;
                return MathF.Min(toJump, toTrick) > Margin ? null : toJump <= toTrick ? TouchControl.Jump : TouchControl.Trick;

            case PerformancePhase.Setup:
                return point.X < GameInfo.VirtualWidth / 2f ? TouchControl.PushLeft : TouchControl.PushRight;

            case PerformancePhase.Ironing:
                var finish = Finish;
                finish.Inflate(12, 10);
                if (finish.Contains(point.ToPoint()))
                {
                    return TouchControl.Finish;
                }

                foreach (var pose in Enum.GetValues<PoseKind>())
                {
                    if (Vector2.Distance(point, PoseButton(pose)) <= PoseRadius + PoseMargin)
                    {
                        return TouchControl.OneArm + (int)pose;
                    }
                }

                return IsOn(new Vector2(MathF.Max(point.X, Steam.X), point.Y), Steam, LargeRadius) ? TouchControl.Steam
                    : point.X >= GameInfo.VirtualWidth / 2f ? TouchControl.Cloth
                    : null;

            default:
                return null;
        }
    }

    /// <summary>
    /// Buttons at a side reach the edge of the phone, black bar included: a finger farther out
    /// than their center counts as right above or below it.
    /// </summary>
    private static Vector2 TowardsLeft(Vector2 point, Vector2 button) => new(MathF.Min(point.X, button.X), point.Y);

    private static bool IsOn(Vector2 point, Vector2 center, float radius) => Vector2.Distance(point, center) <= radius + Margin;

    /// <summary>True if a point touches the pause button.</summary>
    /// <param name="point">Position on the virtual screen.</param>
    public static bool IsOnPause(Vector2 point) => Vector2.Distance(point, Pause) <= PauseRadius + Margin;

    /// <summary>The menu button that a finger has just pressed, or null.</summary>
    /// <param name="touches">Fingers currently on the screen.</param>
    /// <param name="shift">How far down the buttons are drawn (0 or <see cref="LowMenuShift"/>).</param>
    public static MenuButton? PressedMenuButton(IReadOnlyList<TouchPoint> touches, float shift = 0f)
    {
        foreach (var touch in touches)
        {
            if (touch.Started && MenuButtonAt(touch.Position - new Vector2(0f, shift)) is { } button)
            {
                return button;
            }
        }

        return null;
    }

    /// <summary>
    /// The menu button at a point, or null. The pad is one large circle: the direction is the
    /// side of its center that was touched, so there are no gaps between the arrows.
    /// </summary>
    /// <param name="point">Position on the virtual screen, for buttons that are not shifted.</param>
    public static MenuButton? MenuButtonAt(Vector2 point)
    {
        if (Vector2.Distance(point, MenuConfirm) <= MenuConfirmRadius + Margin)
        {
            return MenuButton.Confirm;
        }

        if (Vector2.Distance(point, MenuBack) <= MenuBackRadius + Margin)
        {
            return MenuButton.Back;
        }

        var side = point - MenuPad;
        if (side.Length() is < MenuPadDeadZone or > MenuPadRadius)
        {
            return null;
        }

        return MathF.Abs(side.X) > MathF.Abs(side.Y)
            ? side.X < 0f ? MenuButton.Left : MenuButton.Right
            : side.Y < 0f ? MenuButton.Up : MenuButton.Down;
    }
}
