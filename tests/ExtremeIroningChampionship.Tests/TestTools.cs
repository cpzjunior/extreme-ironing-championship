using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using ExtremeIroningChampionship.Core;
using ExtremeIroningChampionship.Core.Controllers;
using ExtremeIroningChampionship.Core.Events;

namespace ExtremeIroningChampionship.Tests;

/// <summary>Helpers shared by the tests of the rules.</summary>
internal static class TestTools
{
    /// <summary>The fixed step of the game.</summary>
    public const float Step = 1f / 60f;

    /// <summary>Repeats a command for some time.</summary>
    public static void Run(this Performance performance, AthleteCommand command, float seconds)
    {
        for (var i = 0; i < (int)MathF.Round(seconds / Step); i++)
        {
            performance.Step(command, Step);
        }
    }

    /// <summary>An event whose countdown has already ended.</summary>
    public static Performance Started(EventRules? rules = null, int seed = 1, IEventBus? events = null)
    {
        var performance = new Performance(rules ?? RulesCatalog.For(Discipline.Forest), seed, events ?? new EventBus());
        performance.Run(default, Performance.CountdownSeconds + 0.1f);
        return performance;
    }

    /// <summary>Puts the athlete in the middle of a station and irons nothing yet.</summary>
    public static void GoTo(this Performance performance, StationRisk risk)
    {
        var index = performance.Course.IndexOf(risk);
        performance.Athlete.Position = performance.Course.Platforms[index].CenterAt(performance.WorldTime);
        performance.Athlete.Velocity = Vector2.Zero;
        performance.Athlete.StandingOn = index;
    }

    /// <summary>Lets a CPU play a whole event.</summary>
    public static PerformanceResult Simulate(EventRules rules, int seed, float skill, StationRisk? target = null)
    {
        var performance = new Performance(rules, seed, new EventBus());
        var cpu = new CpuController(CpuProfile.FromSkill(skill, target), new Random(seed + 1));
        while (performance.Phase != PerformancePhase.Over)
        {
            performance.Step(cpu.GetCommand(performance, Step), Step);
        }

        return performance.Result!;
    }

    /// <summary>Results of many events of the same CPU.</summary>
    public static IReadOnlyList<PerformanceResult> SimulateMany(EventRules rules, float skill, int count, StationRisk? target = null) =>
        Enumerable.Range(0, count).Select(seed => Simulate(rules, seed, skill, target)).ToArray();
}
