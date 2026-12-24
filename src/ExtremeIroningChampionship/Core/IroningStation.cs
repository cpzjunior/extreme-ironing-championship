using System;
using System.Numerics;

namespace ExtremeIroningChampionship.Core;

/// <summary>What happened in one step of ironing, for the performance to score and announce.</summary>
/// <param name="CellsBurned">Cells burned in this step.</param>
/// <param name="JoltWarning">A jolt was announced.</param>
/// <param name="JoltHit">A jolt caught the iron on the cloth.</param>
/// <param name="JoltDodged">A jolt passed while the iron was lifted.</param>
/// <param name="PoseCompleted">Pose held until the end, or null.</param>
public readonly record struct IroningStep(int CellsBurned, bool JoltWarning, bool JoltHit, bool JoltDodged, PoseKind? PoseCompleted);

/// <summary>
/// The ironing itself: moving the iron, steam, poses and the jolts of the environment.
/// </summary>
public sealed class IroningStation
{
    /// <summary>Half of the width of the iron, in cloth units.</summary>
    public const float IronHalfWidth = 58f;

    /// <summary>Half of the height of the iron, in cloth units.</summary>
    public const float IronHalfHeight = 40f;

    /// <summary>Top speed of the iron.</summary>
    public const float IronSpeed = 430f;

    /// <summary>Seconds between the warning and the jolt: time to lift the iron.</summary>
    public const float WarningSeconds = 0.9f;

    /// <summary>Seconds a pose must be held.</summary>
    public const float PoseSeconds = 0.9f;

    /// <summary>Seconds of steam in a full tank.</summary>
    public const float SteamSeconds = 3.5f;

    private const float SteamRefillPerSecond = 0.16f;
    private const float SteamRestart = 0.12f;
    private const float JoltCrumple = 0.35f;
    private const float JoltPush = 700f;

    /// <summary>Drift of the iron, in units per second, for a wobble of 1.</summary>
    private const float DriftSpeed = 150f;

    /// <summary>How quickly the iron follows the hand (higher = snappier).</summary>
    private const float Response = 11f;

    private readonly Random _random;
    private readonly float _wobble;
    private readonly float _joltInterval;
    private readonly float _phase;
    private Vector2 _velocity;
    private float _time;
    private float _nextJolt;
    private bool _warned;
    private bool _steamLocked;

    /// <summary>Starts ironing.</summary>
    /// <param name="cloth">The garment.</param>
    /// <param name="wobble">How much the place shakes.</param>
    /// <param name="stability">Result of the board setup, from 0 to 1.</param>
    /// <param name="joltInterval">Average seconds between jolts.</param>
    /// <param name="random">Seeded source of the jolts.</param>
    public IroningStation(Cloth cloth, float wobble, float stability, float joltInterval, Random random)
    {
        Cloth = cloth;
        Stability = stability;
        _random = random;

        // A perfect setup absorbs 60% of the shaking; a terrible one only 12%.
        _wobble = wobble * (1f - 0.6f * stability);
        _joltInterval = joltInterval;
        _phase = random.NextSingle() * MathF.Tau;
        _nextJolt = NextInterval();
    }

    /// <summary>The garment.</summary>
    public Cloth Cloth { get; }

    /// <summary>How well the board was set up, from 0 to 1.</summary>
    public float Stability { get; }

    /// <summary>Center of the iron, in cloth units.</summary>
    public Vector2 Iron { get; private set; } = new(Cloth.Width / 2f, Cloth.Height / 2f);

    /// <summary>True while the iron touches the cloth.</summary>
    public bool IsPressed { get; private set; }

    /// <summary>True while steam is coming out.</summary>
    public bool IsSteaming { get; private set; }

    /// <summary>Steam left, from 0 to 1.</summary>
    public float Steam { get; private set; } = 1f;

    /// <summary>Pose being held, or null.</summary>
    public PoseKind? Pose { get; private set; }

    /// <summary>Seconds the pose has been held.</summary>
    public float PoseElapsed { get; private set; }

    /// <summary>Seconds until the announced jolt, or null if none is announced.</summary>
    public float? JoltCountdown => _nextJolt - _time <= WarningSeconds ? _nextJolt - _time : null;

    /// <summary>One step of ironing.</summary>
    /// <param name="command">What the athlete wants.</param>
    /// <param name="deltaSeconds">Step duration.</param>
    public IroningStep Step(AthleteCommand command, float deltaSeconds)
    {
        _time += deltaSeconds;
        IsPressed = command.ActionHeld;
        MoveIron(command.Move, deltaSeconds);
        UpdateSteam(command.JumpHeld, deltaSeconds);
        var pose = UpdatePose(command, deltaSeconds);
        var (warning, hit, dodged) = UpdateJolt();
        var burned = Cloth.Step(IsPressed ? Iron : null, IsSteaming, deltaSeconds);
        return new IroningStep(burned, warning, hit, dodged, pose);
    }

    /// <summary>Hand movement plus the drift of a shaking station.</summary>
    private void MoveIron(Vector2 move, float deltaSeconds)
    {
        if (move.LengthSquared() > 1f)
        {
            move = Vector2.Normalize(move);
        }

        _velocity += (move * IronSpeed - _velocity) * (1f - MathF.Exp(-Response * deltaSeconds));
        var drift = new Vector2(MathF.Sin(_time * 1.7f + _phase), MathF.Sin(_time * 2.6f + _phase * 3f)) * (DriftSpeed * _wobble);
        var next = Iron + (_velocity + drift) * deltaSeconds;
        Iron = new Vector2(Math.Clamp(next.X, 0f, Cloth.Width), Math.Clamp(next.Y, 0f, Cloth.Height));
    }

    /// <summary>
    /// Steam only runs while the iron is on the cloth. An empty tank must refill a little before
    /// it works again, otherwise holding the button would give a flickering trickle.
    /// </summary>
    private void UpdateSteam(bool wanted, float deltaSeconds)
    {
        IsSteaming = wanted && IsPressed && !_steamLocked && Steam > 0f;
        if (IsSteaming)
        {
            Steam = MathF.Max(0f, Steam - deltaSeconds / SteamSeconds);
            _steamLocked = Steam <= 0f;
            return;
        }

        Steam = MathF.Min(1f, Steam + SteamRefillPerSecond * deltaSeconds);
        if (Steam >= SteamRestart)
        {
            _steamLocked = false;
        }
    }

    /// <summary>A pose counts only if the iron stays on the cloth from start to end.</summary>
    private PoseKind? UpdatePose(AthleteCommand command, float deltaSeconds)
    {
        if (Pose is null)
        {
            if (command.TrickPressed && IsPressed)
            {
                Pose = command.Move.Y < -0.5f ? PoseKind.Flamingo : command.Move.Y > 0.5f ? PoseKind.Bow : PoseKind.OneArm;
                PoseElapsed = 0f;
            }

            return null;
        }

        if (!IsPressed)
        {
            Pose = null;
            return null;
        }

        PoseElapsed += deltaSeconds;
        if (PoseElapsed < PoseSeconds)
        {
            return null;
        }

        var completed = Pose;
        Pose = null;
        return completed;
    }

    /// <summary>Announces a jolt, then applies it: a pressed iron slips and crumples the cloth.</summary>
    private (bool Warning, bool Hit, bool Dodged) UpdateJolt()
    {
        var warning = !_warned && JoltCountdown is not null;
        _warned |= warning;
        if (_time < _nextJolt)
        {
            return (warning, false, false);
        }

        _warned = false;
        _nextJolt = _time + NextInterval();
        if (!IsPressed)
        {
            return (warning, false, true);
        }

        var angle = _random.NextSingle() * MathF.Tau;
        Cloth.Crumple(Iron, JoltCrumple);
        _velocity += new Vector2(MathF.Cos(angle), MathF.Sin(angle)) * JoltPush;
        Pose = null;
        return (warning, true, false);
    }

    /// <summary>Time until the next jolt: around the average, never predictable to the beat.</summary>
    private float NextInterval() => _joltInterval * (0.7f + 0.6f * _random.NextSingle());
}
