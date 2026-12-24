using System;
using System.Collections.Generic;
using System.Linq;

namespace ExtremeIroningChampionship.Core.Championship;

/// <summary>A named competitor of the championship.</summary>
/// <param name="Id">Identifier used in translation keys, e.g. "rival.Greta.intro".</param>
/// <param name="Name">Name shown on screen (never translated).</param>
/// <param name="Skill">Skill from 0 to 1, on the same scale as the CPU profiles.</param>
/// <param name="Favorite">Discipline where the rival does better than usual.</param>
/// <param name="Consistency">From 0 (unpredictable) to 1 (always the same).</param>
public sealed record Rival(string Id, string Name, float Skill, Discipline Favorite, float Consistency);

/// <summary>The seven rivals and how their scores are decided.</summary>
/// <remarks>
/// Rivals do not play the event: simulating seven of them would take seconds and nobody would
/// see it. Their scores come from a formula fitted to hundreds of CPU events of the same
/// skill, so they are as good as if they had played (a test keeps the two together).
/// </remarks>
public static class RivalCatalog
{
    /// <summary>All rivals, from the weakest to the champion.</summary>
    public static IReadOnlyList<Rival> All { get; } = new[]
    {
        new Rival("Becky", "Board Becky", 0.05f, Discipline.Water, 0.3f),
        new Rival("Vinnie", "Vinnie Vapore", 0.18f, Discipline.Urban, 0.2f),
        new Rival("Crispin", "Sir Crispin Collar", 0.32f, Discipline.Forest, 0.9f),
        new Rival("Paula", "Paula Passaferro", 0.45f, Discipline.Freestyle, 0.5f),
        new Rival("Ray", "Steamy Ray", 0.55f, Discipline.Water, 0.4f),
        new Rival("Greta", "Greta Falten", 0.64f, Discipline.Rocky, 0.9f),
        new Rival("Flo", "Flo Pressman", 0.74f, Discipline.Freestyle, 0.8f),
    };

    /// <summary>Extra skill in the favorite discipline.</summary>
    private const float FavoriteBonus = 0.1f;

    /// <summary>Finds a rival.</summary>
    /// <param name="id">Identifier.</param>
    public static Rival Find(string id) => All.First(rival => rival.Id == id);

    /// <summary>
    /// Average score of a skill in a discipline: straight lines between the averages measured
    /// with CPU events at skills 0, 0.25, 0.5, 0.75 and 1.
    /// </summary>
    /// <param name="discipline">The discipline.</param>
    /// <param name="skill">Skill from 0 to 1.</param>
    public static float ExpectedScore(Discipline discipline, float skill)
    {
        var averages = discipline switch
        {
            Discipline.Forest => new[] { 42f, 53f, 75f, 93f, 98f },
            Discipline.Water => new[] { 44f, 55f, 78f, 93f, 98f },
            Discipline.Rocky => new[] { 41f, 52f, 74f, 91f, 98f },
            Discipline.Urban => new[] { 36f, 53f, 75f, 90f, 97f },
            _ => new[] { 38f, 53f, 72f, 88f, 95f },
        };
        var position = Math.Clamp(skill, 0f, 1f) * (averages.Length - 1);
        var index = Math.Min((int)position, averages.Length - 2);
        return averages[index] + (averages[index + 1] - averages[index]) * (position - index);
    }

    /// <summary>Score of a rival in one event. The same random sequence always gives the same score.</summary>
    /// <param name="rival">The rival.</param>
    /// <param name="discipline">The discipline.</param>
    /// <param name="random">Seeded source of good and bad days.</param>
    public static float ScoreOf(Rival rival, Discipline discipline, Random random)
    {
        var skill = rival.Skill + (rival.Favorite == discipline ? FavoriteBonus : 0f);

        // The average of two random numbers: ordinary days are common, extreme ones are rare.
        var form = (random.NextSingle() + random.NextSingle()) - 1f;
        var spread = 9f - 6f * rival.Consistency;
        var score = Math.Clamp(ExpectedScore(discipline, skill) + form * spread, 5f, 97f);
        return MathF.Round(score, 1);
    }
}
