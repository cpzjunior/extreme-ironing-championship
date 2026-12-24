using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Microsoft.Xna.Framework;
using ExtremeIroningChampionship.Audio;
using ExtremeIroningChampionship.Core;
using ExtremeIroningChampionship.Core.Championship;
using ExtremeIroningChampionship.Rendering;
using ExtremeIroningChampionship.UI;

namespace ExtremeIroningChampionship.Scenes;

/// <summary>What the score meant, besides the score itself.</summary>
public abstract record Outcome;

/// <summary>Outcome of a championship event.</summary>
/// <param name="Discipline">The event.</param>
/// <param name="Ranking">Everybody's score.</param>
/// <param name="Place">The player's place, from 1.</param>
/// <param name="Qualified">True if the place is enough to go on.</param>
public sealed record ChampionshipOutcome(Discipline Discipline, IReadOnlyList<EventPlace> Ranking, int Place, bool Qualified) : Outcome;

/// <summary>Outcome of a quick event.</summary>
/// <param name="IsRecord">True if the score is a new record.</param>
/// <param name="PreviousBest">Record before the event, or 0.</param>
/// <param name="Again">Builds another event with the same choices.</param>
public sealed record QuickOutcome(bool IsRecord, float PreviousBest, Func<IScene> Again) : Outcome;

/// <summary>The judges show their cards one by one; then the total and the ranking or the record.</summary>
public sealed class ResultScene : Scene
{
    private const float CardSeconds = 0.55f;
    private const int CardCount = 5;
    private const string CreativityKey = "score.creativity";
    private const float CardWidth = 212f;

    private readonly PerformanceResult _result;
    private readonly Outcome _outcome;
    private readonly Menu _menu;
    private readonly (string Key, float Points, float Max)[] _cards;
    private float _elapsed;
    private int _shown;

    /// <summary>Creates the result screen.</summary>
    /// <param name="services">Shared game services.</param>
    /// <param name="result">Scores and statistics.</param>
    /// <param name="outcome">What the score meant.</param>
    public ResultScene(GameServices services, PerformanceResult result, Outcome outcome)
        : base(services)
    {
        _result = result;
        _outcome = outcome;
        var score = result.Score;
        _cards = new[]
        {
            ("score.quality", score.Quality, ScoreCard.MaxQuality),
            ("score.difficulty", score.Difficulty, ScoreCard.MaxDifficulty),
            ("score.style", score.Style, ScoreCard.MaxStyle),
            (CreativityKey, score.Creativity, ScoreCard.MaxCreativity),
            ("score.time", score.Time, ScoreCard.MaxTime),
        };

        _menu = new Menu { Top = 584f, RowHeight = 48f, Width = 560f, TextScale = 0.85f };
        if (outcome is QuickOutcome quick)
        {
            _menu.Add(new ButtonItem(() => Text.Get("result.again"), () => Services.Scenes.Switch(quick.Again())));
            _menu.Add(new ButtonItem(() => Text.Get("options.back"), () => Services.Scenes.Switch(new QuickEventScene(Services))));
        }
        else
        {
            _menu.Add(new ButtonItem(() => Text.Get("result.continue"), () => Services.Scenes.Switch(new ChampionshipScene(Services))));
        }
    }

    /// <summary>True once every card is on the table.</summary>
    private bool AllShown => _shown > CardCount;

    /// <inheritdoc />
    public override void Update(float deltaSeconds)
    {
        Services.Backdrop.Update(deltaSeconds);
        _elapsed += deltaSeconds;
        if (AllShown)
        {
            _menu.Update(Input, Services.Audio);
            return;
        }

        // Any confirmation skips the ceremony.
        if (Input.Confirm || Input.LeftClicked)
        {
            _elapsed = CardSeconds * (CardCount + 1);
        }

        var due = Math.Min(CardCount + 1, (int)(_elapsed / CardSeconds));
        if (due > _shown)
        {
            _shown = due;
            Services.Audio.Play(AllShown ? FinalSound() : SoundCue.ScoreCard, pitch: AllShown ? 0f : _shown * 0.1f);
        }
    }

    /// <inheritdoc />
    public override void Draw(Renderer renderer)
    {
        Services.Backdrop.Draw(renderer);
        var theme = renderer.Theme;
        var (title, color) = AllShown ? Headline(theme) : (Text.Get("result.judging"), theme.Text);
        ScreenDrawing.DrawShadowedText(renderer, renderer.TitleFont, title, new Vector2(640f, 14f), color, 0.8f);

        for (var i = 0; i < CardCount; i++)
        {
            DrawCard(renderer, i);
        }

        if (!AllShown)
        {
            return;
        }

        var isTable = _outcome is ChampionshipOutcome;
        var leftCenter = isTable ? 330f : 640f;
        ScreenDrawing.DrawPanel(renderer, new Rectangle((int)leftCenter - 290, 248, 580, 316));
        renderer.DrawText(renderer.UiFont, Text.Get("result.total"), new Vector2(leftCenter, 258f), theme.TextDim, TextAlign.Center, 0.7f);
        renderer.DrawText(renderer.TitleFont, Format(_result.Score.Total), new Vector2(leftCenter, 280f), theme.Accent, TextAlign.Center, 1.05f);
        DrawStatistics(renderer, leftCenter, 372f);

        switch (_outcome)
        {
            case ChampionshipOutcome championship:
                DrawRanking(renderer, championship);
                DrawQuote(renderer, championship, leftCenter);
                break;
            case QuickOutcome { PreviousBest: > 0f } quick:
                renderer.DrawText(renderer.UiFont, Text.Format("quick.previousBest", Format(quick.PreviousBest)), new Vector2(leftCenter, 524f), theme.TextDim, TextAlign.Center, 0.62f);
                break;
        }

        _menu.Draw(renderer);
    }

    /// <summary>The big title and its color.</summary>
    private (string Text, Color Color) Headline(Theme theme) => _outcome switch
    {
        ChampionshipOutcome { Discipline: Discipline.Freestyle } final => (Text.Format("result.place", final.Place), theme.Accent),
        ChampionshipOutcome { Qualified: true } => (Text.Get("result.qualified"), theme.Good),
        ChampionshipOutcome => (Text.Get("result.notQualified"), theme.Bad),
        QuickOutcome { IsRecord: true } => (Text.Get("result.record"), theme.Good),
        _ => (Text.Get("result.over"), theme.Text),
    };

    /// <summary>Sound that matches the headline.</summary>
    private SoundCue FinalSound() => _outcome switch
    {
        ChampionshipOutcome { Qualified: false } => SoundCue.Defeat,
        QuickOutcome { IsRecord: false } => SoundCue.Go,
        _ => SoundCue.Victory,
    };

    /// <summary>One judge's card; face down until its turn.</summary>
    private void DrawCard(Renderer renderer, int index)
    {
        var theme = renderer.Theme;
        var (key, points, max) = _cards[index];
        var x = 640f + (index - (CardCount - 1) / 2f) * (CardWidth + 16f) - CardWidth / 2f;
        var area = new Rectangle((int)x, 92, (int)CardWidth, 138);
        ScreenDrawing.DrawPanel(renderer, area, 0.92f);
        var label = Text.Get(key);
        var center = x + CardWidth / 2f;
        renderer.DrawText(renderer.UiFont, label, new Vector2(center, 100f), theme.TextDim, TextAlign.Center, ScreenDrawing.FitScale(renderer, renderer.UiFont, label, CardWidth - 16f, 0.66f));

        if (index >= _shown)
        {
            renderer.DrawText(renderer.TitleFont, "?", new Vector2(center, 130f), theme.TextDim * 0.5f, TextAlign.Center, 0.8f);
            return;
        }

        renderer.DrawText(renderer.TitleFont, Format(points), new Vector2(center - 14f, 134f), theme.Text, TextAlign.Center, 0.7f);
        if (key == CreativityKey)
        {
            // Six icons say more than a bar: exactly what was shown and what was missing.
            TechniqueIcons.DrawRow(renderer, _result.Techniques, new Vector2(center, 211f), 0.8f);
        }
        else
        {
            var share = Math.Clamp(points / max, 0f, 1f);
            renderer.FillRect(x + 16f, 204f, CardWidth - 32f, 8f, Color.Black * 0.4f);
            renderer.FillRect(x + 16f, 204f, (CardWidth - 32f) * share, 8f, Color.Lerp(theme.Bad, theme.Good, share));
        }

        renderer.DrawText(renderer.UiFont, $"/ {max.ToString("0", CultureInfo.InvariantCulture)}", new Vector2(x + CardWidth - 12f, 176f), theme.TextDim, TextAlign.Right, 0.5f);
    }

    /// <summary>Facts of the event, two per row.</summary>
    private void DrawStatistics(Renderer renderer, float centerX, float top)
    {
        var station = _result.Station is { } risk ? Text.Get($"station.{risk}") : Text.Get("station.none");
        var facts = new (string Key, string Value)[]
        {
            ("stat.station", station),
            ("stat.time", FormatTime(_result.Seconds)),
            ("stat.smooth", Percent(_result.Smoothness)),
            ("stat.burned", Percent(_result.BurnedShare)),
            ("stat.tricks", (_result.Tricks + _result.Poses).ToString(CultureInfo.InvariantCulture)),
            ("stat.falls", _result.Falls.ToString(CultureInfo.InvariantCulture)),
        };

        for (var i = 0; i < facts.Length; i++)
        {
            var left = centerX - 272f + i % 2 * 282f;
            var y = top + i / 2 * 29f;
            var label = Text.Get(facts[i].Key);
            var valueWidth = renderer.MeasureWidth(renderer.UiFont, facts[i].Value, 0.6f);
            var scale = ScreenDrawing.FitScale(renderer, renderer.UiFont, label, 252f - valueWidth, 0.6f);
            renderer.DrawText(renderer.UiFont, label, new Vector2(left, y), renderer.Theme.TextDim, TextAlign.Left, scale);
            renderer.DrawText(renderer.UiFont, facts[i].Value, new Vector2(left + 262f, y), renderer.Theme.Text, TextAlign.Right, 0.6f);
        }
    }

    /// <summary>Everybody's score, with the qualifying line.</summary>
    private void DrawRanking(Renderer renderer, ChampionshipOutcome outcome)
    {
        var theme = renderer.Theme;
        ScreenDrawing.DrawPanel(renderer, new Rectangle(640, 248, 600, 316));
        for (var i = 0; i < outcome.Ranking.Count; i++)
        {
            var place = outcome.Ranking[i];
            var y = 258f + i * 37f;
            var isPlayer = place.Rival is null;
            if (isPlayer)
            {
                renderer.FillRect(652f, y - 2f, 576f, 33f, theme.Accent * 0.2f);
            }

            var color = isPlayer ? theme.Accent : theme.Text;
            renderer.DrawText(renderer.UiFont, (i + 1).ToString(CultureInfo.InvariantCulture), new Vector2(684f, y), color, TextAlign.Right, 0.68f);
            renderer.DrawText(renderer.UiFont, place.Rival?.Name ?? Text.Get("result.you"), new Vector2(702f, y), color, TextAlign.Left, 0.68f);
            renderer.DrawText(renderer.UiFont, Format(place.Score), new Vector2(1128f, y), color, TextAlign.Right, 0.68f);
            renderer.DrawText(renderer.UiFont, $"+{place.Points}", new Vector2(1216f, y), theme.TextDim, TextAlign.Right, 0.62f);

            if (i + 1 == ChampionshipProgress.PlaceNeeded(outcome.Discipline) && i + 1 < outcome.Ranking.Count)
            {
                renderer.FillRect(652f, y + 32f, 576f, 2f, theme.Good);
            }
        }
    }

    /// <summary>The rival right ahead of the player gloats; if the player won, the second one congratulates.</summary>
    private void DrawQuote(Renderer renderer, ChampionshipOutcome outcome, float centerX)
    {
        var won = outcome.Place == 1;
        var rival = outcome.Ranking.Where(place => place.Rival is not null).ElementAt(won ? 0 : outcome.Place - 2).Rival!;
        var quote = $"\"{Text.Get($"rival.{rival.Id}.{(won ? "lose" : "win")}")}\" - {rival.Name}";
        renderer.DrawWrapped(renderer.UiFont, quote, centerX, 470f, 556f, renderer.Theme.Rival, 0.56f);
    }

    /// <summary>A score with one decimal place.</summary>
    private string Format(float score) => ChampionshipScene.FormatScore(score, Text.Culture);

    /// <summary>A share as a whole percentage.</summary>
    private static string Percent(float share) => $"{(int)MathF.Round(share * 100f)}%";

    /// <summary>Minutes and seconds.</summary>
    /// <param name="seconds">Time in seconds.</param>
    public static string FormatTime(float seconds)
    {
        var whole = (int)seconds;
        return $"{whole / 60}:{whole % 60:00}";
    }
}
