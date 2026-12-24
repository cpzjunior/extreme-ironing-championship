using System;
using ExtremeIroningChampionship.Core;
using Xunit;

namespace ExtremeIroningChampionship.Tests;

public class ScoringTests
{
    private static readonly EventRules Forest = RulesCatalog.For(Discipline.Forest);

    [Fact]
    public void The_five_scores_add_up_to_100()
    {
        var best = new ScoreCard(ScoreCard.MaxQuality, ScoreCard.MaxDifficulty, ScoreCard.MaxStyle, ScoreCard.MaxCreativity, ScoreCard.MaxTime);

        Assert.Equal(100f, best.Total);
    }

    [Fact]
    public void Repeating_a_trick_is_worth_half_every_time()
    {
        var judge = new StyleJudge();

        Assert.Equal(2.5f, judge.LandTrick(TrickKind.BoardSpin));
        Assert.Equal(1.25f, judge.LandTrick(TrickKind.BoardSpin));
        Assert.Equal(2.5f, judge.LandTrick(TrickKind.Somersault));
        Assert.Equal(StyleJudge.TechniquePoints * 2f, judge.Creativity);
    }

    [Fact]
    public void Techniques_remember_what_was_shown_and_what_is_missing()
    {
        var judge = new StyleJudge();
        judge.LandTrick(TrickKind.Somersault);
        judge.LandTrick(TrickKind.Somersault);
        judge.HoldPose(PoseKind.Bow);

        // Same number inside both enums must not be confused: Somersault is 1 and so is Flamingo.
        Assert.True(judge.Techniques.Has(TrickKind.Somersault));
        Assert.True(judge.Techniques.Has(PoseKind.Bow));
        Assert.False(judge.Techniques.Has(TrickKind.BoardSurf));
        Assert.False(judge.Techniques.Has(PoseKind.Flamingo));
        Assert.Equal(2, judge.Techniques.Count);
        Assert.Equal(2 * StyleJudge.TechniquePoints, judge.Creativity);
    }

    [Fact]
    public void Creativity_is_full_with_every_trick_and_pose()
    {
        var judge = new StyleJudge();
        foreach (var trick in Enum.GetValues<TrickKind>())
        {
            judge.LandTrick(trick);
        }

        foreach (var pose in Enum.GetValues<PoseKind>())
        {
            judge.HoldPose(pose);
        }

        Assert.Equal(ScoreCard.MaxCreativity, judge.Creativity);
        Assert.Equal(TechniquesShown.All, judge.Techniques);
    }

    [Fact]
    public void Style_never_goes_below_zero_or_above_the_maximum()
    {
        var judge = new StyleJudge();
        judge.Stumble();
        Assert.Equal(0f, judge.Style);

        for (var i = 0; i < 100; i++)
        {
            judge.Dodge();
        }

        Assert.Equal(ScoreCard.MaxStyle, judge.Style);
    }

    [Fact]
    public void Time_points_fall_from_the_par_time_to_the_limit()
    {
        Assert.Equal(10f, Scoring.Time(Forest, Forest.ParSeconds));
        Assert.Equal(5f, Scoring.Time(Forest, (Forest.ParSeconds + Forest.LimitSeconds) / 2f), 3);
        Assert.Equal(0f, Scoring.Time(Forest, Forest.LimitSeconds));
    }

    [Fact]
    public void Setting_up_and_leaving_without_ironing_earns_almost_nothing()
    {
        var cloth = new Cloth(GarmentTraits.Of(GarmentKind.TShirt), 1f, new Random(1));

        var card = Scoring.Evaluate(Forest, StationRisk.Insane, cloth, new StyleJudge(), 10f);

        Assert.InRange(card.Total, 0f, 4f);
    }

    [Fact]
    public void Freestyle_risks_pay_difficulty_up_to_the_maximum()
    {
        var plain = RulesCatalog.Freestyle(Scenery.Forest, GarmentKind.TShirt, EventModifier.None);
        var brave = RulesCatalog.Freestyle(Scenery.Rocky, GarmentKind.Tuxedo, EventModifier.Chaos);

        Assert.Equal(12f, Scoring.Difficulty(plain, StationRisk.Insane), 3);
        Assert.Equal(ScoreCard.MaxDifficulty, Scoring.Difficulty(brave, StationRisk.Insane));
    }
}
