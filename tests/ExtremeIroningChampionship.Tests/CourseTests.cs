using System;
using System.Linq;
using ExtremeIroningChampionship.Core;
using Xunit;

namespace ExtremeIroningChampionship.Tests;

public class CourseTests
{
    public static TheoryData<Scenery, EventModifier> Everything()
    {
        var data = new TheoryData<Scenery, EventModifier>();
        foreach (var scenery in Enum.GetValues<Scenery>())
        {
            foreach (var modifier in Enum.GetValues<EventModifier>())
            {
                data.Add(scenery, modifier);
            }
        }

        return data;
    }

    [Fact]
    public void Same_seed_gives_the_same_course()
    {
        var rules = RulesCatalog.For(Discipline.Urban);

        var first = CourseGenerator.Generate(rules, 7);
        var second = CourseGenerator.Generate(rules, 7);

        Assert.Equal(first.Platforms, second.Platforms);
        Assert.Equal(first.Links, second.Links);
        Assert.NotEqual(first.Platforms, CourseGenerator.Generate(rules, 8).Platforms);
    }

    [Theory]
    [MemberData(nameof(Everything))]
    public void Every_course_has_three_still_stations_in_order_of_risk(Scenery scenery, EventModifier modifier)
    {
        foreach (var length in Enum.GetValues<CourseLength>())
        {
            var course = CourseGenerator.Generate(RulesCatalog.ForScenery(scenery).WithLength(length).Apply(modifier), 3);

            var stations = course.Platforms.Where(p => p.Station is not null).ToArray();

            Assert.Equal(new StationRisk?[] { StationRisk.Safe, StationRisk.Risky, StationRisk.Insane }, stations.Select(s => s.Station));
            Assert.All(stations, station => Assert.False(station.IsMoving));
            Assert.Same(course.Platforms[^1], stations[^1]);
        }
    }

    [Theory]
    [MemberData(nameof(Everything))]
    public void No_jump_is_longer_than_possible(Scenery scenery, EventModifier modifier)
    {
        var rules = RulesCatalog.ForScenery(scenery).Apply(modifier);
        for (var seed = 0; seed < 100; seed++)
        {
            var course = CourseGenerator.Generate(rules, seed);
            for (var i = 0; i < course.Links.Count; i++)
            {
                if (course.Links[i] != LinkKind.Jump)
                {
                    continue;
                }

                // With both platforms at their middle position; moving ones also come closer than this.
                var from = course.Platforms[i];
                var to = course.Platforms[i + 1];
                var gap = to.Rest.X - from.Rest.X - from.Width;
                Assert.InRange(gap, 0f, Athlete.JumpReach(from.Rest.Y - to.Rest.Y, 1f) * 0.9f);
            }
        }
    }

    [Theory]
    [MemberData(nameof(Everything))]
    public void No_climb_needs_more_stamina_than_there_is(Scenery scenery, EventModifier modifier)
    {
        var rules = RulesCatalog.ForScenery(scenery).Apply(modifier);

        Assert.True(CourseGenerator.MaxClimb / Athlete.ClimbSpeed < rules.StaminaSeconds);
    }

    [Theory]
    [InlineData(190f)]
    [InlineData(CourseGenerator.MaxClimb)]
    public void There_is_always_time_to_climb_between_two_rocks(float height)
    {
        // The simulation found this one: with a rock every 3 s, tall walls were impossible.
        var climb = new Climbable(0f, -height, 0f, IsRope: false, CourseGenerator.FairRockPeriod(1f, height));
        var start = 0f;
        while (climb.RockAt(start) is not { } rock || rock < -10f)
        {
            start += 0.01f;
        }

        // Even starting most of the slack later, no rock touches the climber on the way up.
        start += Climbable.RockRadius * 2f / Climbable.RockSpeed + CourseGenerator.RockSlack * 0.8f;
        for (var t = 0f; t < height / Athlete.ClimbSpeed; t += 0.01f)
        {
            var feet = -t * Athlete.ClimbSpeed;
            if (climb.RockAt(start + t) is { } y)
            {
                Assert.True(y < feet - Athlete.BodyHeight - Climbable.RockRadius, $"t {t} rock {y} feet {feet}");
            }
        }
    }

    [Fact]
    public void What_follows_a_fragile_platform_never_makes_the_player_wait()
    {
        var found = 0;
        foreach (var scenery in Enum.GetValues<Scenery>())
        {
            var rules = RulesCatalog.ForScenery(scenery);
            for (var seed = 0; seed < 100; seed++)
            {
                var course = CourseGenerator.Generate(rules, seed);
                for (var i = 0; i < course.Links.Count; i++)
                {
                    if (!course.Platforms[i].IsFragile)
                    {
                        continue;
                    }

                    found++;
                    var next = course.Platforms[i + 1];
                    Assert.Null(course.Platforms[i].Station);
                    Assert.Equal(LinkKind.Jump, course.Links[i]);
                    Assert.False(next.IsMoving || next.IsFragile);

                    // Even walking the whole platform takes less than the time it lasts.
                    Assert.True(course.Platforms[i].Width / Athlete.RunSpeed < Performance.CrumbleSeconds);
                }
            }
        }

        Assert.True(found > 100);
    }

    [Fact]
    public void The_forest_has_no_fragile_platforms()
    {
        for (var seed = 0; seed < 50; seed++)
        {
            Assert.DoesNotContain(CourseGenerator.Generate(RulesCatalog.For(Discipline.Forest), seed).Platforms, p => p.IsFragile);
        }
    }

    [Fact]
    public void Wind_grows_with_height_up_to_a_limit()
    {
        Assert.Equal(1f, Weather.HeightFactor(300f));
        Assert.Equal(1.25f, Weather.HeightFactor(-600f));
        Assert.Equal(1.5f, Weather.HeightFactor(-9000f));
    }

    [Fact]
    public void Platforms_and_rocks_depend_only_on_time()
    {
        var course = CourseGenerator.Generate(RulesCatalog.For(Discipline.Rocky), 2);
        var climb = course.Climbables.First(c => c is { RockPeriod: > 0f })!;

        Assert.Equal(climb.RockAt(3f), climb.RockAt(3f));

        // Within one period the rock crosses the whole climb and then there is a pause.
        var samples = Enumerable.Range(0, 200).Select(i => climb.RockAt(i * climb.RockPeriod / 200f)).ToArray();
        Assert.Contains(samples, y => y is not null);
        Assert.Contains(samples, y => y is null);
    }

    [Fact]
    public void A_full_jump_reaches_what_the_formula_promises()
    {
        // 2 * 620 / 1600 = 0.775 s in the air; at 270 units per second that is about 209 units.
        Assert.Equal(209f, Athlete.JumpReach(0f, 1f), 0);
        Assert.Equal(0f, Athlete.JumpReach(500f, 1f));
    }
}
