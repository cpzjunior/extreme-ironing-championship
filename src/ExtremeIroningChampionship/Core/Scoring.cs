using System;
using System.Collections.Generic;

namespace ExtremeIroningChampionship.Core;

/// <summary>The five scores of the judges; together they are worth 100 points.</summary>
/// <param name="Quality">How well the garment is ironed (up to 40).</param>
/// <param name="Difficulty">How daring the station was (up to 20).</param>
/// <param name="Style">Tricks, poses and dodges (up to 15).</param>
/// <param name="Creativity">Variety of techniques (up to 15).</param>
/// <param name="Time">Speed (up to 10).</param>
public readonly record struct ScoreCard(float Quality, float Difficulty, float Style, float Creativity, float Time)
{
    /// <summary>Maximum of <see cref="Quality"/>.</summary>
    public const float MaxQuality = 40f;

    /// <summary>Maximum of <see cref="Difficulty"/>.</summary>
    public const float MaxDifficulty = 20f;

    /// <summary>Maximum of <see cref="Style"/>.</summary>
    public const float MaxStyle = 15f;

    /// <summary>Maximum of <see cref="Creativity"/>.</summary>
    public const float MaxCreativity = 15f;

    /// <summary>Maximum of <see cref="Time"/>.</summary>
    public const float MaxTime = 10f;

    /// <summary>Sum of the five scores, from 0 to 100.</summary>
    public float Total => Quality + Difficulty + Style + Creativity + Time;
}

/// <summary>
/// The different techniques shown in an event. Six yes-or-no answers fit in the bits of a
/// number, which can be copied and compared like any value.
/// </summary>
/// <param name="Mask">One bit per technique: tricks first, then poses.</param>
public readonly record struct TechniquesShown(int Mask)
{
    /// <summary>Number of techniques: three tricks and three poses.</summary>
    public const int Total = 6;

    private const int TrickCount = 3;

    /// <summary>All of them.</summary>
    public static TechniquesShown All { get; } = new((1 << Total) - 1);

    /// <summary>How many different techniques were shown.</summary>
    public int Count => System.Numerics.BitOperations.PopCount((uint)Mask);

    /// <summary>True if the trick was landed.</summary>
    /// <param name="kind">The trick.</param>
    public bool Has(TrickKind kind) => (Mask & (1 << (int)kind)) != 0;

    /// <summary>True if the pose was held.</summary>
    /// <param name="kind">The pose.</param>
    public bool Has(PoseKind kind) => (Mask & (1 << (TrickCount + (int)kind))) != 0;

    /// <summary>The same techniques plus a trick.</summary>
    /// <param name="kind">The trick.</param>
    public TechniquesShown With(TrickKind kind) => new(Mask | (1 << (int)kind));

    /// <summary>The same techniques plus a pose.</summary>
    /// <param name="kind">The pose.</param>
    public TechniquesShown With(PoseKind kind) => new(Mask | (1 << (TrickCount + (int)kind)));
}

/// <summary>
/// Collects what the judges like during the event. Repeating the same trick is worth half every
/// time, so a varied show always beats a repeated one.
/// </summary>
public sealed class StyleJudge
{
    /// <summary>Points of the first trick of a kind.</summary>
    public const float TrickPoints = 2.5f;

    /// <summary>Points of the first pose of a kind.</summary>
    public const float PosePoints = 2f;

    /// <summary>Points for lifting the iron before a jolt.</summary>
    public const float DodgePoints = 0.5f;

    /// <summary>Points lost by landing in the middle of a trick.</summary>
    public const float StumblePenalty = 1f;

    /// <summary>Creativity points of each different trick or pose (six in total).</summary>
    public const float TechniquePoints = ScoreCard.MaxCreativity / TechniquesShown.Total;

    private readonly Dictionary<TrickKind, int> _tricks = new();
    private readonly Dictionary<PoseKind, int> _poses = new();
    private float _style;

    /// <summary>Style score so far.</summary>
    public float Style => Math.Clamp(_style, 0f, ScoreCard.MaxStyle);

    /// <summary>Creativity score so far.</summary>
    public float Creativity => Techniques.Count * TechniquePoints;

    /// <summary>Different techniques shown so far.</summary>
    public TechniquesShown Techniques { get; private set; }

    /// <summary>How many tricks were landed.</summary>
    public int TricksLanded { get; private set; }

    /// <summary>How many poses were held.</summary>
    public int PosesHeld { get; private set; }

    /// <summary>True if the trick has already been landed in this event.</summary>
    /// <param name="kind">The trick.</param>
    public bool HasShown(TrickKind kind) => Techniques.Has(kind);

    /// <summary>True if the pose has already been held in this event.</summary>
    /// <param name="kind">The pose.</param>
    public bool HasShown(PoseKind kind) => Techniques.Has(kind);

    /// <summary>Counts a landed trick.</summary>
    /// <param name="kind">Which trick.</param>
    /// <returns>Points earned.</returns>
    public float LandTrick(TrickKind kind)
    {
        TricksLanded++;
        Techniques = Techniques.With(kind);
        return Reward(_tricks, kind, TrickPoints);
    }

    /// <summary>Counts a completed pose.</summary>
    /// <param name="kind">Which pose.</param>
    /// <returns>Points earned.</returns>
    public float HoldPose(PoseKind kind)
    {
        PosesHeld++;
        Techniques = Techniques.With(kind);
        return Reward(_poses, kind, PosePoints);
    }

    /// <summary>Counts a dodged jolt.</summary>
    public void Dodge() => _style += DodgePoints;

    /// <summary>Counts a stumble; the style never goes below zero.</summary>
    public void Stumble() => _style = MathF.Max(0f, _style - StumblePenalty);

    /// <summary>
    /// Every repetition is worth half of the previous one. The sum can never pass twice the first
    /// value, so a single trick, no matter how often it is repeated, cannot fill the score.
    /// </summary>
    private float Reward<TKind>(Dictionary<TKind, int> counts, TKind kind, float points)
        where TKind : notnull
    {
        var repetitions = counts.GetValueOrDefault(kind);
        counts[kind] = repetitions + 1;
        var earned = points / MathF.Pow(2f, repetitions);
        _style += earned;
        return earned;
    }
}

/// <summary>Turns the facts of an event into a score card.</summary>
public static class Scoring
{
    /// <summary>Difficulty points of a station before the discipline's scale.</summary>
    /// <param name="risk">The station.</param>
    public static float StationDifficulty(StationRisk risk) => risk switch
    {
        StationRisk.Safe => 8f,
        StationRisk.Risky => 14f,
        _ => 20f,
    };

    /// <summary>Difficulty points of a station with the rules of the event.</summary>
    /// <param name="rules">Rules of the event.</param>
    /// <param name="risk">The station.</param>
    public static float Difficulty(EventRules rules, StationRisk risk) => MathF.Min(
        ScoreCard.MaxDifficulty,
        StationDifficulty(risk) * rules.StationDifficultyScale + rules.DifficultyBonus);

    /// <summary>Time points: everything up to the par time, then a straight line down to zero at the limit.</summary>
    /// <param name="rules">Rules of the event.</param>
    /// <param name="seconds">Time taken.</param>
    public static float Time(EventRules rules, float seconds) =>
        ScoreCard.MaxTime * Math.Clamp((rules.LimitSeconds - seconds) / (rules.LimitSeconds - rules.ParSeconds), 0f, 1f);

    /// <summary>
    /// The final card. Without an ironed garment there is no extreme ironing: quality,
    /// difficulty and time are only given if the athlete reached the ironing.
    /// </summary>
    /// <param name="rules">Rules of the event.</param>
    /// <param name="station">Chosen station, or null if none was set up.</param>
    /// <param name="cloth">The garment, or null if ironing never began.</param>
    /// <param name="judge">Tricks and poses.</param>
    /// <param name="seconds">Time taken.</param>
    public static ScoreCard Evaluate(EventRules rules, StationRisk? station, Cloth? cloth, StyleJudge judge, float seconds)
    {
        if (station is not { } risk || cloth is null)
        {
            return new ScoreCard(0f, 0f, judge.Style, judge.Creativity, 0f);
        }

        // Difficulty and time follow the quality up to half a garment, so setting up the board
        // at the top and leaving at once is not a strategy.
        var worked = Math.Clamp(cloth.Smoothness * 2f, 0f, 1f);
        return new ScoreCard(
            ScoreCard.MaxQuality * cloth.Quality,
            Difficulty(rules, risk) * worked,
            judge.Style,
            judge.Creativity,
            Time(rules, seconds) * worked);
    }
}
