using System;
using System.Collections.Generic;
using System.Linq;
using ExtremeIroningChampionship.Core;
using ExtremeIroningChampionship.Rendering;
using Vector2 = System.Numerics.Vector2;

namespace ExtremeIroningChampionship.Input;

/// <summary>
/// Turns fingers into commands. Every phase has its own controls, and a finger keeps the one it
/// landed on until it leaves the screen. Apart from the devices, so it can be unit tested.
/// </summary>
public sealed class TouchAthlete
{
    /// <summary>Share of the push that must go sideways to run (about 22 degrees from the vertical).</summary>
    private const float RunShare = 0.38f;

    /// <summary>
    /// Share that must go up or down to climb or choose a trick (30 degrees from the horizontal):
    /// a thumb that runs is never perfectly level, and must not grab every ladder it passes.
    /// </summary>
    private const float ClimbShare = 0.5f;

    private readonly Dictionary<int, TouchControl> _held = new();
    private PerformancePhase _phase = PerformancePhase.Countdown;

    /// <summary>The stick of the course.</summary>
    public TouchStick Stick { get; } = new(TouchLayout.IsOnStickSide);

    /// <summary>Direction of the stick in the last step, each axis -1, 0 or 1.</summary>
    public Vector2 Direction { get; private set; }

    /// <summary>True while a finger is on a control.</summary>
    /// <param name="control">The control.</param>
    public bool IsHeld(TouchControl control) => _held.ContainsValue(control);

    /// <summary>Returns the command for the next step.</summary>
    /// <param name="touches">Fingers currently on the screen.</param>
    /// <param name="view">Read-only view of the event.</param>
    public AthleteCommand Read(IReadOnlyList<TouchPoint> touches, IPerformanceView view)
    {
        if (view.Phase != _phase)
        {
            // A finger still down from the phase before does not count: the one that balanced the
            // board would burn the garment. Only the countdown lets a finger get ready.
            if (_phase != PerformancePhase.Countdown)
            {
                _held.Clear();
            }

            _phase = view.Phase;
        }

        var started = new HashSet<TouchControl>();
        var atStation = view.Athlete.StandingOn is { } index && view.Course.Platforms[index].Station is not null;
        foreach (var id in _held.Keys.Where(id => touches.All(touch => touch.Id != id || touch.Started)).ToArray())
        {
            _held.Remove(id);
        }

        foreach (var touch in touches)
        {
            if (touch.Started && TouchLayout.ControlAt(touch.Position, _phase, atStation) is { } control)
            {
                _held[touch.Id] = control;
                started.Add(control);
            }
        }

        return _phase switch
        {
            PerformancePhase.Countdown or PerformancePhase.Approach => ReadCourse(touches, started),
            PerformancePhase.Setup => new AthleteCommand(new Vector2(Held(TouchControl.PushRight) - Held(TouchControl.PushLeft), 0f)),
            PerformancePhase.Ironing => ReadIroning(touches, started, view.Station!.Iron),
            _ => default,
        };
    }

    /// <summary>
    /// Eight directions, like the arrow keys: the jumps of the course are measured for full speed,
    /// and a half pushed stick would fall short of them.
    /// </summary>
    /// <param name="push">Direction of the stick.</param>
    public static Vector2 Snap(Vector2 push)
    {
        var length = push.Length();
        return length == 0f ? Vector2.Zero : new Vector2(
            MathF.Abs(push.X) >= RunShare * length ? MathF.Sign(push.X) : 0f,
            MathF.Abs(push.Y) >= ClimbShare * length ? MathF.Sign(push.Y) : 0f);
    }

    private AthleteCommand ReadCourse(IReadOnlyList<TouchPoint> touches, HashSet<TouchControl> started)
    {
        var push = Stick.Read(touches);
        Direction = Snap(new Vector2(push.X, push.Y));
        return new AthleteCommand(
            Direction,
            JumpPressed: started.Contains(TouchControl.Jump),
            JumpHeld: IsHeld(TouchControl.Jump),
            TrickPressed: started.Contains(TouchControl.Trick),
            ActionPressed: started.Contains(TouchControl.SetUp));
    }

    /// <summary>The iron is down while a finger is on the cloth; lifting the finger lifts the iron.</summary>
    private AthleteCommand ReadIroning(IReadOnlyList<TouchPoint> touches, HashSet<TouchControl> started, Vector2 iron)
    {
        var move = Vector2.Zero;
        foreach (var touch in touches)
        {
            if (_held.TryGetValue(touch.Id, out var control) && control == TouchControl.Cloth)
            {
                move = MouseAthleteController.TowardsCursor(touch.Position + TouchLayout.IronOffset, iron);
                break;
            }
        }

        // The rules choose the pose by the direction, for one step: too short to move the iron.
        PoseKind? pose = null;
        foreach (var kind in Enum.GetValues<PoseKind>())
        {
            if (started.Contains(TouchControl.OneArm + (int)kind))
            {
                pose = kind;
            }
        }

        if (pose is not null)
        {
            move.Y = pose switch { PoseKind.Flamingo => -1f, PoseKind.Bow => 1f, _ => 0f };
        }

        return new AthleteCommand(
            move,
            JumpHeld: IsHeld(TouchControl.Steam),
            TrickPressed: pose is not null,
            ActionHeld: IsHeld(TouchControl.Cloth),
            FinishPressed: started.Contains(TouchControl.Finish));
    }

    private float Held(TouchControl control) => IsHeld(control) ? 1f : 0f;
}
