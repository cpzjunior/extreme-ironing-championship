using System;
using System.Collections.Generic;

namespace ExtremeIroningChampionship.Core;

/// <summary>Best quick event score of each scenery.</summary>
public sealed class QuickRecords
{
    /// <summary>Best scores.</summary>
    public Dictionary<Scenery, float> Best { get; set; } = new();

    /// <summary>Best score in a scenery, or 0.</summary>
    /// <param name="scenery">The scenery.</param>
    public float BestOf(Scenery scenery) => Best.GetValueOrDefault(scenery);

    /// <summary>Stores a score if it is a new record.</summary>
    /// <param name="scenery">The scenery.</param>
    /// <param name="score">The score.</param>
    /// <returns>True if it is a new record.</returns>
    public bool Submit(Scenery scenery, float score)
    {
        if (score <= BestOf(scenery))
        {
            return false;
        }

        Best[scenery] = score;
        return true;
    }

    /// <summary>Repairs values edited by hand.</summary>
    public void Sanitize()
    {
        Best ??= new Dictionary<Scenery, float>();
        foreach (var (scenery, score) in new Dictionary<Scenery, float>(Best))
        {
            if (!Enum.IsDefined(scenery) || !float.IsFinite(score) || score is < 0f or > 100f)
            {
                Best.Remove(scenery);
            }
        }
    }
}
