using System;
using System.Linq;
using ExtremeIroningChampionship.Core;
using ExtremeIroningChampionship.Core.Championship;
using Xunit;

namespace ExtremeIroningChampionship.Tests;

/// <summary>
/// CPU athletes play hundreds of events. These tests do not prove that the game is fun, but they
/// catch an impossible course, a stage that became too hard and rivals who forgot their level.
/// </summary>
public class BalanceTests
{
    private const int Count = 30;

    /// <summary>Freestyle has no fixed rules: this is a typical choice of a good athlete.</summary>
    private static EventRules RulesOf(Discipline discipline) => discipline == Discipline.Freestyle
        ? RulesCatalog.Freestyle(Scenery.Rocky, GarmentKind.SilkDress, EventModifier.Gale)
        : RulesCatalog.For(discipline);

    public static TheoryData<Discipline> Disciplines() => new(Enum.GetValues<Discipline>());

    [Theory]
    [MemberData(nameof(Disciplines))]
    public void Better_athletes_get_better_scores(Discipline discipline)
    {
        var averages = new[] { 0f, 0.5f, 1f }
            .Select(skill => TestTools.SimulateMany(RulesOf(discipline), skill, Count).Average(r => r.Score.Total))
            .ToArray();

        Assert.True(averages[0] + 15f < averages[1], $"{averages[0]} {averages[1]}");
        Assert.True(averages[1] + 10f < averages[2], $"{averages[1]} {averages[2]}");
    }

    [Theory]
    [MemberData(nameof(Disciplines))]
    public void Rival_scores_match_what_a_cpu_of_the_same_skill_gets(Discipline discipline)
    {
        foreach (var skill in new[] { 0f, 0.5f, 1f })
        {
            var played = TestTools.SimulateMany(RulesOf(discipline), skill, Count).Average(r => r.Score.Total);

            Assert.InRange(RivalCatalog.ExpectedScore(discipline, skill), played - 6f, played + 6f);
        }
    }

    [Fact]
    public void Even_a_weak_athlete_finishes_every_event_at_every_station()
    {
        foreach (var discipline in Enum.GetValues<Discipline>())
        {
            foreach (var risk in Enum.GetValues<StationRisk>())
            {
                var results = TestTools.SimulateMany(RulesOf(discipline), 0.1f, 10, risk);

                Assert.All(results, result => Assert.Equal(risk, result.Station));
            }
        }
    }

    [Theory]
    [InlineData(EventModifier.Chaos)]
    [InlineData(EventModifier.LowGravity)]
    public void Special_rules_can_be_finished_everywhere(EventModifier modifier)
    {
        foreach (var scenery in Enum.GetValues<Scenery>())
        {
            var results = TestTools.SimulateMany(RulesCatalog.ForScenery(scenery).Apply(modifier), 0.8f, 15, StationRisk.Insane);

            Assert.True(results.Count(r => r.Station == StationRisk.Insane) >= 14, $"{scenery} {modifier}");
        }
    }
}
