using System;
using System.Linq;
using ExtremeIroningChampionship.Core;
using ExtremeIroningChampionship.Core.Championship;
using Xunit;

namespace ExtremeIroningChampionship.Tests;

public class ChampionshipTests
{
    private static ChampionshipProgress Season(int seed = 1)
    {
        var progress = new ChampionshipProgress();
        progress.StartSeason(seed);
        return progress;
    }

    [Fact]
    public void Five_wins_make_a_champion_and_the_title_counts_once()
    {
        var season = Season();
        foreach (var discipline in ChampionshipProgress.Disciplines)
        {
            Assert.Equal(discipline, season.Next);
            var (_, place, qualified) = season.Submit(100f);
            Assert.Equal(1, place);
            Assert.True(qualified);
        }

        Assert.True(season.IsOver);
        Assert.Equal(1, season.Titles);
        Assert.Null(season.Standings()[0].Rival);
        Assert.Equal(50, season.Standings()[0].Points);
        Assert.Throws<InvalidOperationException>(() => season.Submit(100f));

        season.StartSeason(2);
        Assert.Equal(1, season.Titles);
        Assert.Equal(Discipline.Forest, season.Next);
    }

    [Fact]
    public void A_bad_score_repeats_the_event_with_another_course()
    {
        var season = Season();
        var course = season.CourseSeed;

        var (_, place, qualified) = season.Submit(1f);

        Assert.Equal(8, place);
        Assert.False(qualified);
        Assert.Equal(Discipline.Forest, season.Next);
        Assert.NotEqual(course, season.CourseSeed);
        Assert.True(season.IsStarted);
    }

    [Fact]
    public void Rankings_are_recalculated_from_the_seed()
    {
        Assert.Equal(Season(9).RankingOf(Discipline.Rocky, 0, 60f), Season(9).RankingOf(Discipline.Rocky, 0, 60f));
        Assert.NotEqual(Season(9).RankingOf(Discipline.Rocky, 0, 60f), Season(9).RankingOf(Discipline.Rocky, 1, 60f));
    }

    [Fact]
    public void The_player_wins_ties()
    {
        var season = Season();
        var best = season.RankingOf(Discipline.Forest, 0, 0f)[0].Score;

        Assert.Null(season.RankingOf(Discipline.Forest, 0, best)[0].Rival);
    }

    [Fact]
    public void Rivals_get_better_from_the_first_to_the_last()
    {
        var averages = RivalCatalog.All
            .Select(rival => Enum.GetValues<Discipline>().Average(d => Enumerable.Range(0, 100).Average(i => RivalCatalog.ScoreOf(rival, d, new Random(i)))))
            .ToArray();

        Assert.Equal(averages.OrderBy(a => a), averages);
    }

    [Fact]
    public void A_damaged_file_keeps_the_valid_part()
    {
        var season = new ChampionshipProgress { Seed = 3, Attempt = -4, Titles = -1 };
        season.Events.Add(new EventRecord { Discipline = Discipline.Forest, Score = 900f });
        season.Events.Add(new EventRecord { Discipline = Discipline.Urban, Score = 50f });

        season.Sanitize();

        Assert.Equal(100f, Assert.Single(season.Events).Score);
        Assert.Equal(0, season.Attempt);
        Assert.Equal(0, season.Titles);
    }

    [Fact]
    public void Quick_records_only_go_up()
    {
        var records = new QuickRecords();

        Assert.True(records.Submit(Scenery.Water, 50f));
        Assert.False(records.Submit(Scenery.Water, 40f));
        Assert.Equal(50f, records.BestOf(Scenery.Water));
        Assert.Equal(0f, records.BestOf(Scenery.Urban));
    }
}
