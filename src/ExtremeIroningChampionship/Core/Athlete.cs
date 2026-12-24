using System;
using System.Numerics;

namespace ExtremeIroningChampionship.Core;

/// <summary>
/// What a controller (keyboard, gamepad, CPU) wants to do in one step. The same buttons mean
/// different things in each phase, but the command only carries intentions: the rules decide.
/// </summary>
/// <param name="Move">Direction, each axis from -1 to 1; positive Y is down.</param>
/// <param name="JumpPressed">Jump went down in this step.</param>
/// <param name="JumpHeld">Jump is held (higher jumps; steam while ironing).</param>
/// <param name="TrickPressed">Trick in the air, or a pose while ironing.</param>
/// <param name="ActionPressed">Set up the station.</param>
/// <param name="ActionHeld">Press the iron against the cloth.</param>
/// <param name="FinishPressed">Show the garment to the judges.</param>
public readonly record struct AthleteCommand(
    Vector2 Move,
    bool JumpPressed = false,
    bool JumpHeld = false,
    bool TrickPressed = false,
    bool ActionPressed = false,
    bool ActionHeld = false,
    bool FinishPressed = false);

/// <summary>State and movement constants of the athlete on the course.</summary>
/// <remarks>
/// The position is the middle of the feet. Only <see cref="Performance"/> changes the state, so
/// the setters are internal.
/// </remarks>
public sealed class Athlete
{
    /// <summary>Running speed in units per second.</summary>
    public const float RunSpeed = 270f;

    /// <summary>Upward speed at the start of a jump.</summary>
    public const float JumpSpeed = 620f;

    /// <summary>Gravity in units per second squared.</summary>
    public const float Gravity = 1600f;

    /// <summary>Fastest fall.</summary>
    public const float TerminalSpeed = 800f;

    /// <summary>Climbing speed.</summary>
    public const float ClimbSpeed = 150f;

    /// <summary>Half of the body width, used against rocks.</summary>
    public const float HalfWidth = 13f;

    /// <summary>Body height.</summary>
    public const float BodyHeight = 56f;

    /// <summary>
    /// The feet still count as on a platform this far beyond its edge. Half a foot of kindness:
    /// players judge edges by the drawing, not by a mathematical point.
    /// </summary>
    public const float EdgeGrace = 10f;

    /// <summary>Middle of the feet.</summary>
    public Vector2 Position { get; internal set; }

    /// <summary>Velocity in units per second.</summary>
    public Vector2 Velocity { get; internal set; }

    /// <summary>Index of the platform under the feet, or null in the air or on a climb.</summary>
    public int? StandingOn { get; internal set; }

    /// <summary>What the athlete is climbing, or null.</summary>
    public Climbable? Climbing { get; internal set; }

    /// <summary>-1 facing left, 1 facing right.</summary>
    public int Facing { get; internal set; } = 1;

    /// <summary>Strength left in the arms, from 0 to 1.</summary>
    public float Stamina { get; internal set; } = 1f;

    /// <summary>Seconds left of being dazed after a stumble or a rock; commands are ignored.</summary>
    public float Dazed { get; internal set; }

    /// <summary>Trick in progress, or null.</summary>
    public TrickKind? Trick { get; internal set; }

    /// <summary>Seconds since the trick started.</summary>
    public float TrickElapsed { get; internal set; }

    /// <summary>True while on a platform.</summary>
    public bool IsOnGround => StandingOn is not null;

    /// <summary>
    /// Longest horizontal distance a full jump covers when it lands <paramref name="rise"/>
    /// units above the start. The course generator uses it to never build an impossible gap.
    /// </summary>
    /// <param name="rise">Height of the landing point relative to the start (negative = lower).</param>
    /// <param name="gravityScale">Gravity multiplier of the rules.</param>
    public static float JumpReach(float rise, float gravityScale) => RunSpeed * AirTime(rise, gravityScale);

    /// <summary>Seconds in the air of a full jump that lands <paramref name="rise"/> units higher; 0 if too high.</summary>
    /// <param name="rise">Height of the landing point relative to the start (negative = lower).</param>
    /// <param name="gravityScale">Gravity multiplier of the rules.</param>
    public static float AirTime(float rise, float gravityScale)
    {
        // rise = v*t - g*t²/2, solved for the later t (coming down).
        var gravity = Gravity * gravityScale;
        var discriminant = JumpSpeed * JumpSpeed - 2f * gravity * rise;
        return discriminant < 0f ? 0f : (JumpSpeed + MathF.Sqrt(discriminant)) / gravity;
    }
}
