using System;
using System.Collections.Generic;
using System.Numerics;
using ExtremeIroningChampionship.Core;
using ExtremeIroningChampionship.Core.Events;
using Xunit;

namespace ExtremeIroningChampionship.Tests;

public class PerformanceTests
{
    private static readonly AthleteCommand Right = new(new Vector2(1f, 0f));
    private static readonly AthleteCommand Jump = new(Vector2.Zero, JumpPressed: true, JumpHeld: true);
    private static readonly AthleteCommand HoldJump = new(Vector2.Zero, JumpHeld: true);

    private static List<TEvent> Listen<TEvent>(EventBus bus)
    {
        var received = new List<TEvent>();
        bus.Subscribe<TEvent>(received.Add);
        return received;
    }

    [Fact]
    public void Nobody_moves_during_the_countdown()
    {
        var performance = new Performance(RulesCatalog.For(Discipline.Forest), 1, new EventBus());

        performance.Run(Right, 2f);

        Assert.Equal(PerformancePhase.Countdown, performance.Phase);
        Assert.Equal(0f, performance.Athlete.Position.X);
        Assert.Equal(0f, performance.Clock);
    }

    [Fact]
    public void Running_reaches_the_top_speed_and_not_more()
    {
        var performance = TestTools.Started();

        performance.Run(Right, 0.4f);

        Assert.InRange(performance.Athlete.Velocity.X, Athlete.RunSpeed * 0.95f, Athlete.RunSpeed + 0.01f);
    }

    [Fact]
    public void Holding_jump_goes_higher_than_tapping()
    {
        Assert.InRange(HeightOf(HoldJump), 115f, 128f);
        Assert.True(HeightOf(default) < HeightOf(HoldJump) * 0.6f);
    }

    [Fact]
    public void Jump_works_just_after_leaving_the_edge()
    {
        // Coyote time: 0.1 s of forgiveness.
        var bus = new EventBus();
        var jumps = Listen<Jumped>(bus);
        var performance = TestTools.Started(events: bus);
        while (performance.Athlete.IsOnGround)
        {
            performance.Step(Right, TestTools.Step);
        }

        performance.Run(Right, 0.05f);
        performance.Step(Jump, TestTools.Step);

        Assert.Single(jumps);
        Assert.True(performance.Athlete.Velocity.Y < 0f);
    }

    [Fact]
    public void Falling_returns_to_the_last_platform_and_costs_time()
    {
        var bus = new EventBus();
        var falls = Listen<Fell>(bus);
        var performance = TestTools.Started(events: bus);
        performance.Athlete.StandingOn = null;
        performance.Athlete.Position = new Vector2(-600f, 0f);

        while (falls.Count == 0)
        {
            performance.Step(default, TestTools.Step);
        }

        Assert.Equal(0, performance.Athlete.StandingOn);
        Assert.Equal(1, performance.Falls);
        Assert.Equal(performance.WorldTime + Performance.FallPenaltySeconds, performance.Clock, 0.05f);
    }

    [Fact]
    public void A_fragile_platform_cracks_falls_and_comes_back()
    {
        var bus = new EventBus();
        var cracks = Listen<PlatformCracked>(bus);
        var breaks = Listen<PlatformBroke>(bus);
        var (performance, index) = LandOnFragile(bus);

        Assert.Equal(index, Assert.Single(cracks).Index);
        Assert.Equal(index, performance.Athlete.StandingOn);

        performance.Run(default, Performance.CrumbleSeconds + 0.05f);
        Assert.Single(breaks);
        Assert.Null(performance.Athlete.StandingOn);

        performance.Run(default, Performance.RebuildSeconds);
        Assert.Null(performance.CrackedFor(index));
    }

    [Fact]
    public void Falling_from_a_fragile_platform_returns_to_the_last_solid_one()
    {
        var bus = new EventBus();
        var plummets = Listen<Plummeting>(bus);
        var (performance, index) = LandOnFragile(bus);

        while (performance.Falls == 0)
        {
            performance.Step(default, TestTools.Step);
        }

        Assert.Single(plummets);
        Assert.False(performance.IsPlummeting);
        Assert.NotEqual(index, performance.Athlete.StandingOn);
        Assert.True(performance.Athlete.IsOnGround);
    }

    [Fact]
    public void A_fast_fall_never_passes_through_a_platform()
    {
        var performance = TestTools.Started();
        performance.Athlete.StandingOn = null;
        performance.Athlete.Position = new Vector2(0f, -5f);
        performance.Athlete.Velocity = new Vector2(0f, Athlete.TerminalSpeed);

        performance.Step(default, TestTools.Step);

        Assert.Equal(0, performance.Athlete.StandingOn);
        Assert.Equal(0f, performance.Athlete.Position.Y);
    }

    [Fact]
    public void A_trick_started_early_scores_and_a_late_one_is_a_stumble()
    {
        var early = TestTools.Started();
        early.Step(Jump, TestTools.Step);
        early.Step(HoldJump with { TrickPressed = true }, TestTools.Step);
        early.Run(HoldJump, 1f);
        Assert.Equal(1, early.Judge.TricksLanded);
        Assert.Equal(StyleJudge.TrickPoints, early.Judge.Style);

        var late = TestTools.Started();
        late.Step(Jump, TestTools.Step);
        late.Run(HoldJump, 0.55f);
        late.Step(HoldJump with { TrickPressed = true }, TestTools.Step);
        late.Run(HoldJump, 0.3f);
        Assert.Equal(0, late.Judge.TricksLanded);
        Assert.True(late.Athlete.Dazed > 0f);
    }

    [Fact]
    public void Only_the_first_trick_of_a_kind_is_new()
    {
        var bus = new EventBus();
        var landed = Listen<TrickLanded>(bus);
        var performance = TestTools.Started(events: bus);
        for (var i = 0; i < 2; i++)
        {
            performance.Step(Jump, TestTools.Step);
            performance.Step(HoldJump with { TrickPressed = true }, TestTools.Step);
            performance.Run(HoldJump, 1f);
        }

        Assert.Equal(new[] { true, false }, landed.ConvertAll(trick => trick.IsNew));
    }

    [Fact]
    public void Direction_chooses_the_trick()
    {
        var bus = new EventBus();
        var tricks = Listen<TrickStarted>(bus);
        foreach (var vertical in new[] { 0f, -1f, 1f })
        {
            var performance = TestTools.Started(events: bus);
            performance.Step(Jump, TestTools.Step);
            performance.Step(new AthleteCommand(new Vector2(0f, vertical), JumpHeld: true, TrickPressed: true), TestTools.Step);
        }

        Assert.Equal(new[] { TrickKind.BoardSpin, TrickKind.Somersault, TrickKind.BoardSurf }, tricks.ConvertAll(t => t.Kind));
    }

    [Fact]
    public void Arms_give_up_when_the_stamina_ends()
    {
        var bus = new EventBus();
        var exhausted = Listen<Exhausted>(bus);
        var performance = TestTools.Started(RulesCatalog.For(Discipline.Rocky) with { RockPeriod = 0f }, events: bus);
        var climb = Grab(performance);

        // Going up and down forever is not a way to rest.
        for (var i = 0; i < 20 && exhausted.Count == 0; i++)
        {
            performance.Run(new AthleteCommand(new Vector2(0f, i % 2 == 0 ? -1f : 1f)), 0.4f);
        }

        Assert.Single(exhausted);
        Assert.Null(performance.Athlete.Climbing);
        Assert.True(climb.Top < performance.Athlete.Position.Y);
    }

    [Fact]
    public void Climbing_to_the_top_ends_on_the_next_platform()
    {
        var performance = TestTools.Started(RulesCatalog.For(Discipline.Rocky) with { RockPeriod = 0f });
        var climb = Grab(performance);

        performance.Run(new AthleteCommand(new Vector2(0f, -1f)), 2.6f);

        Assert.True(performance.Athlete.IsOnGround);
        Assert.Equal(climb.Top, performance.Athlete.Position.Y);
    }

    [Fact]
    public void A_rock_knocks_the_climber_down()
    {
        var bus = new EventBus();
        var hits = Listen<HitByRock>(bus);
        var performance = TestTools.Started(RulesCatalog.For(Discipline.Rocky) with { RockPeriod = 2f, StaminaSeconds = 100f }, events: bus);
        Grab(performance);

        performance.Run(default, 5f);

        Assert.NotEmpty(hits);
        Assert.Null(performance.Athlete.Climbing);
    }

    [Fact]
    public void A_station_goes_from_setup_to_ironing_to_the_judges()
    {
        var performance = TestTools.Started();
        performance.Step(new AthleteCommand(Vector2.Zero, ActionPressed: true), TestTools.Step);
        Assert.Equal(PerformancePhase.Approach, performance.Phase); // The start is not a station.

        performance.GoTo(StationRisk.Risky);
        performance.Step(new AthleteCommand(Vector2.Zero, ActionPressed: true), TestTools.Step);
        Assert.Equal(PerformancePhase.Setup, performance.Phase);

        Balance(performance);
        Assert.Equal(PerformancePhase.Ironing, performance.Phase);

        performance.Step(new AthleteCommand(Vector2.Zero, FinishPressed: true), TestTools.Step);
        Assert.Equal(PerformancePhase.Over, performance.Phase);
        Assert.Equal(StationRisk.Risky, performance.Result!.Station);
    }

    [Fact]
    public void Time_limit_ends_the_event_without_quality_or_difficulty()
    {
        var performance = TestTools.Started();

        performance.Run(default, performance.Rules.LimitSeconds + 1f);

        Assert.Equal(PerformancePhase.Over, performance.Phase);
        Assert.Null(performance.Result!.Station);
        Assert.Equal(0f, performance.Result.Score.Total);
    }

    [Fact]
    public void Same_seed_and_commands_give_the_same_result()
    {
        var rules = RulesCatalog.For(Discipline.Water);

        Assert.Equal(TestTools.Simulate(rules, 5, 0.6f), TestTools.Simulate(rules, 5, 0.6f));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Debug_result_goes_through_the_normal_event(bool win)
    {
        var bus = new EventBus();
        var over = Listen<PerformanceOver>(bus);
        var performance = TestTools.Started(events: bus);

        performance.ForceResult(win);
        performance.ForceResult(win);

        Assert.Equal(win, Assert.Single(over).Result.Score.Total > 50f);
    }

    /// <summary>Highest point of a jump with a given command after the first step.</summary>
    private static float HeightOf(AthleteCommand afterwards)
    {
        var performance = TestTools.Started();
        performance.Step(Jump, TestTools.Step);
        var highest = 0f;
        for (var i = 0; i < 60; i++)
        {
            performance.Step(afterwards, TestTools.Step);
            highest = MathF.Max(highest, -performance.Athlete.Position.Y);
        }

        return highest;
    }

    /// <summary>Drops the athlete on the first fragile platform of a mountain course.</summary>
    private static (Performance Performance, int Index) LandOnFragile(IEventBus bus)
    {
        var performance = TestTools.Started(RulesCatalog.For(Discipline.Rocky) with { RockPeriod = 0f }, events: bus);
        for (var i = 0; i < performance.Course.Platforms.Count; i++)
        {
            if (performance.Course.Platforms[i].IsFragile)
            {
                performance.Athlete.StandingOn = null;
                performance.Athlete.Position = performance.Course.Platforms[i].CenterAt(performance.WorldTime) - new Vector2(0f, 5f);
                performance.Run(default, 0.2f);
                return (performance, i);
            }
        }

        throw new InvalidOperationException("No fragile platform in this course.");
    }

    /// <summary>Puts the athlete at the foot of the first wall and grabs it.</summary>
    private static Climbable Grab(Performance performance)
    {
        for (var i = 0; i < performance.Course.Links.Count; i++)
        {
            if (performance.Course.Links[i] == LinkKind.Climb)
            {
                var climb = performance.Course.Climbables[i]!;
                performance.Athlete.Position = new Vector2(climb.X, climb.Bottom);
                performance.Athlete.StandingOn = i;
                performance.Step(new AthleteCommand(new Vector2(0f, -1f)), TestTools.Step);
                Assert.Same(climb, performance.Athlete.Climbing);
                return climb;
            }
        }

        throw new InvalidOperationException("No climb in this course.");
    }

    /// <summary>A simple but sufficient balancing act.</summary>
    private static void Balance(Performance performance)
    {
        while (performance.Setup is { IsDone: false } setup)
        {
            var push = -Math.Clamp((setup.Tilt + setup.TiltSpeed * 0.4f) * 4f, -1f, 1f);
            performance.Step(new AthleteCommand(new Vector2(push, 0f)), TestTools.Step);
        }
    }
}
