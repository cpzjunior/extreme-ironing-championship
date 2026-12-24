using System;
using System.Collections.Generic;
using System.Linq;

namespace ExtremeIroningChampionship.Core.Championship;

/// <summary>One line of an event ranking.</summary>
/// <param name="Rival">The rival, or null for the player.</param>
/// <param name="Score">Score of the judges.</param>
/// <param name="Points">Championship points for the place.</param>
public sealed record EventPlace(Rival? Rival, float Score, int Points);

/// <summary>One line of the overall table.</summary>
/// <param name="Rival">The rival, or null for the player.</param>
/// <param name="Points">Championship points so far.</param>
/// <param name="ScoreSum">Sum of the scores, to break ties.</param>
public sealed record Standing(Rival? Rival, int Points, float ScoreSum);

/// <summary>The player's score in an event of the season.</summary>
public sealed class EventRecord
{
    /// <summary>The discipline.</summary>
    public Discipline Discipline { get; set; }

    /// <summary>The player's score.</summary>
    public float Score { get; set; }

    /// <summary>Number of the attempt (0 = first). It is part of the seed of the rivals' scores.</summary>
    public int Attempt { get; set; }
}

/// <summary>
/// Progress of the championship. Only the seed and the player's scores are saved: the
/// rivals' scores are calculated again from the seed, so the file stays tiny and can never
/// contradict itself.
/// </summary>
public sealed class ChampionshipProgress
{
    private static readonly int[] PointsByPlace = { 10, 8, 6, 5, 4, 3, 2, 1 };

    /// <summary>Seed of the season.</summary>
    public int Seed { get; set; }

    /// <summary>Events already qualified, in order.</summary>
    public List<EventRecord> Events { get; set; } = new();

    /// <summary>Failed attempts at the current event.</summary>
    public int Attempt { get; set; }

    /// <summary>World titles won.</summary>
    public int Titles { get; set; }

    /// <summary>True once the title of this season has been counted.</summary>
    public bool TitleCounted { get; set; }

    /// <summary>True once the first event has been attempted.</summary>
    public bool IsStarted => Events.Count > 0 || Attempt > 0;

    /// <summary>True after the last event.</summary>
    public bool IsOver => Events.Count >= Disciplines.Count;

    /// <summary>Next event, or null when the season is over.</summary>
    public Discipline? Next => IsOver ? null : Disciplines[Events.Count];

    /// <summary>The disciplines, in order.</summary>
    public static IReadOnlyList<Discipline> Disciplines { get; } = Enum.GetValues<Discipline>();

    /// <summary>Place needed to go on to the next event. The final accepts any place.</summary>
    /// <param name="discipline">The discipline.</param>
    public static int PlaceNeeded(Discipline discipline) => discipline switch
    {
        Discipline.Forest => 6,
        Discipline.Water => 6,
        Discipline.Rocky => 5,
        Discipline.Urban => 5,
        _ => 8,
    };

    /// <summary>Seed of the course and the garment of the next event; it changes on every attempt.</summary>
    public int CourseSeed => HashCode(Seed, Events.Count, Attempt, 1);

    /// <summary>Starts a new season, keeping the titles.</summary>
    /// <param name="seed">Seed of the season.</param>
    public void StartSeason(int seed)
    {
        Seed = seed;
        Events.Clear();
        Attempt = 0;
        TitleCounted = false;
    }

    /// <summary>Ranking of an event for a given score of the player. Ties favor the player.</summary>
    /// <param name="discipline">The discipline.</param>
    /// <param name="attempt">Number of the attempt.</param>
    /// <param name="playerScore">The player's score.</param>
    public IReadOnlyList<EventPlace> RankingOf(Discipline discipline, int attempt, float playerScore)
    {
        var random = new Random(HashCode(Seed, (int)discipline, attempt, 2));
        var scores = new List<(Rival? Rival, float Score)> { (null, playerScore) };
        foreach (var rival in RivalCatalog.All)
        {
            scores.Add((rival, RivalCatalog.ScoreOf(rival, discipline, random)));
        }

        // OrderBy is stable, so the player, who was added first, stays ahead in a tie.
        return scores
            .OrderByDescending(entry => entry.Score)
            .Select((entry, index) => new EventPlace(entry.Rival, entry.Score, PointsByPlace[index]))
            .ToArray();
    }

    /// <summary>Registers the player's score in the next event.</summary>
    /// <param name="score">The player's score.</param>
    /// <returns>The ranking, the player's place and whether it was enough to go on.</returns>
    public (IReadOnlyList<EventPlace> Ranking, int Place, bool Qualified) Submit(float score)
    {
        if (Next is not { } discipline)
        {
            throw new InvalidOperationException("The season is over.");
        }

        score = MathF.Round(score, 1);
        var ranking = RankingOf(discipline, Attempt, score);
        var place = PlaceOfPlayer(ranking);
        var qualified = place <= PlaceNeeded(discipline);
        if (!qualified)
        {
            Attempt++;
            return (ranking, place, false);
        }

        Events.Add(new EventRecord { Discipline = discipline, Score = score, Attempt = Attempt });
        Attempt = 0;
        if (IsOver && !TitleCounted && Standings()[0].Rival is null)
        {
            TitleCounted = true;
            Titles++;
        }

        return (ranking, place, true);
    }

    /// <summary>Overall table of the season so far.</summary>
    public IReadOnlyList<Standing> Standings()
    {
        var rankings = Events.Select(record => RankingOf(record.Discipline, record.Attempt, record.Score)).ToArray();
        return RivalCatalog.All.Cast<Rival?>().Prepend(null)
            .Select(rival =>
            {
                var places = rankings.Select(ranking => ranking.First(place => place.Rival == rival)).ToArray();
                return new Standing(rival, places.Sum(place => place.Points), places.Sum(place => place.Score));
            })
            .OrderByDescending(standing => standing.Points)
            .ThenByDescending(standing => standing.ScoreSum)
            .ToArray();
    }

    /// <summary>Place of the player in a ranking, starting at 1.</summary>
    /// <param name="ranking">The ranking.</param>
    public static int PlaceOfPlayer(IReadOnlyList<EventPlace> ranking)
    {
        for (var i = 0; i < ranking.Count; i++)
        {
            if (ranking[i].Rival is null)
            {
                return i + 1;
            }
        }

        throw new ArgumentException("The player is not in the ranking.", nameof(ranking));
    }

    /// <summary>Repairs a file that was edited by hand or saved by another version.</summary>
    public void Sanitize()
    {
        Events ??= new List<EventRecord>();
        Attempt = Math.Max(0, Attempt);
        Titles = Math.Max(0, Titles);

        // Events must follow the order of the disciplines; everything after a mistake is dropped.
        var valid = 0;
        while (valid < Events.Count && valid < Disciplines.Count && Events[valid] is { } record && record.Discipline == Disciplines[valid])
        {
            record.Score = float.IsFinite(record.Score) ? Math.Clamp(record.Score, 0f, 100f) : 0f;
            record.Attempt = Math.Max(0, record.Attempt);
            valid++;
        }

        Events.RemoveRange(valid, Events.Count - valid);
    }

    /// <summary>
    /// Mixes numbers into a seed. <see cref="System.HashCode"/> changes every time the program
    /// starts, which would change the results of a saved season.
    /// </summary>
    private static int HashCode(int a, int b, int c, int d)
    {
        unchecked
        {
            var hash = 17;
            foreach (var value in new[] { a, b, c, d })
            {
                hash = (hash * 486187739) + value;
                hash ^= hash >> 15;
            }

            return hash & int.MaxValue;
        }
    }
}
