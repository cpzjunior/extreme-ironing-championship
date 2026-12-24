using System;

namespace ExtremeIroningChampionship.Core;

/// <summary>
/// Setting up the board: an inverted pendulum. Left alone, the tilt grows; the athlete pushes
/// it back and must keep it level for a while. How cleanly it is done decides how stable the
/// station is while ironing.
/// </summary>
public sealed class BoardSetup
{
    /// <summary>Seconds with a level board needed to finish.</summary>
    public const float LevelSecondsNeeded = 3f;

    /// <summary>The board is level while the tilt stays within this value on both sides.</summary>
    public const float LevelTilt = 0.25f;

    /// <summary>Each fall of the board costs this much stability.</summary>
    private const float FumblePenalty = 0.25f;

    private const float FallAcceleration = 2.2f;
    private const float PushAcceleration = 5.5f;
    private const float Damping = 1.4f;

    private readonly float _wobble;
    private readonly float _phase;
    private float _time;

    /// <summary>Starts setting up.</summary>
    /// <param name="wobble">How much the place shakes, from the rules and the station.</param>
    /// <param name="random">Seeded source of the first tilt.</param>
    public BoardSetup(float wobble, Random random)
    {
        _wobble = wobble;
        _phase = random.NextSingle() * MathF.Tau;
        Tilt = random.NextSingle() < 0.5f ? -0.55f : 0.55f;
    }

    /// <summary>Tilt of the board: 0 is level, 1 or -1 falls.</summary>
    public float Tilt { get; private set; }

    /// <summary>Speed of the tilt, per second.</summary>
    public float TiltSpeed { get; private set; }

    /// <summary>Seconds with a level board so far.</summary>
    public float LevelSeconds { get; private set; }

    /// <summary>How many times the board fell.</summary>
    public int Fumbles { get; private set; }

    /// <summary>True once the board has been level long enough.</summary>
    public bool IsDone => LevelSeconds >= LevelSecondsNeeded;

    /// <summary>
    /// Stability earned, from 0.2 to 1: the share of the time the board was level, minus the falls.
    /// </summary>
    public float Stability => Math.Clamp((_time > 0f ? LevelSeconds / _time : 1f) - Fumbles * FumblePenalty, 0.2f, 1f);

    /// <summary>One step of balancing.</summary>
    /// <param name="push">Direction of the push, from -1 to 1.</param>
    /// <param name="deltaSeconds">Step duration.</param>
    /// <returns>True if the board fell in this step.</returns>
    public bool Step(float push, float deltaSeconds)
    {
        _time += deltaSeconds;

        // Two sines of unrelated frequencies look random but stay repeatable.
        var shake = _wobble * (4.5f * MathF.Sin(_time * 2.3f + _phase) + 3.5f * MathF.Sin(_time * 4.1f + _phase * 2f));
        TiltSpeed += (Tilt * FallAcceleration + shake + Math.Clamp(push, -1f, 1f) * PushAcceleration) * deltaSeconds;
        TiltSpeed *= MathF.Exp(-Damping * deltaSeconds);
        Tilt += TiltSpeed * deltaSeconds;

        if (MathF.Abs(Tilt) >= 1f)
        {
            Fumbles++;
            Tilt = 0f;
            TiltSpeed = 0f;
            return true;
        }

        if (MathF.Abs(Tilt) <= LevelTilt)
        {
            LevelSeconds += deltaSeconds;
        }

        return false;
    }
}
