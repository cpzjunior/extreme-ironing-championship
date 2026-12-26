using System;
using System.Globalization;
using Microsoft.Xna.Framework;
using ExtremeIroningChampionship.Core;
using ExtremeIroningChampionship.Core.Championship;
using ExtremeIroningChampionship.Rendering;
using ExtremeIroningChampionship.UI;

namespace ExtremeIroningChampionship.Scenes;

/// <summary>
/// The season at a glance: the five events on the left, the overall table on the right. After
/// the last event it crowns the champion and offers a new season.
/// </summary>
public sealed class ChampionshipScene : Scene
{
    private readonly Menu _menu;

    /// <summary>Builds the screen from the saved progress.</summary>
    /// <param name="services">Shared game services.</param>
    public ChampionshipScene(GameServices services)
        : base(services)
    {
        var progress = services.Championship;
        if (progress.Seed == 0)
        {
            progress.StartSeason(GameServices.NewSeed());
            services.SaveChampionship();
        }

        _menu = new Menu { Top = 556f, RowHeight = 54f, Width = 620f, OnBack = GoBack };
        if (progress.Next is { } discipline)
        {
            _menu.Add(new ButtonItem(
                () => Text.Format("championship.next", Text.Get($"discipline.{discipline}")),
                () => Services.Scenes.Switch(new BriefingScene(Services, discipline))));
        }
        else
        {
            _menu.Add(new ButtonItem(() => Text.Get("championship.newSeason"), NewSeason));
        }

        _menu.Add(new ButtonItem(() => Text.Get("options.back"), GoBack));
    }

    /// <inheritdoc />
    public override void Update(float deltaSeconds)
    {
        Services.Backdrop.Update(deltaSeconds);
        _menu.Update(Input, Services.Audio);
    }

    /// <inheritdoc />
    public override void Draw(Renderer renderer)
    {
        Services.Backdrop.Draw(renderer);
        ScreenDrawing.DrawTitle(renderer, Text.Get("championship.title"), 20f);

        var progress = Services.Championship;
        var standings = progress.Standings();
        var theme = renderer.Theme;
        var (message, color) = Message(progress, standings[0], theme);
        renderer.DrawWrapped(renderer.UiFont, message, 640f, 92f, 1160f, color, 0.68f);

        DrawEvents(renderer, progress);
        DrawStandings(renderer, progress, standings);
        _menu.Draw(renderer);
        ScreenDrawing.DrawFooter(renderer, Services.Hint("menu.hint"));
    }

    /// <summary>What the player should know right now.</summary>
    private (string Text, Color Color) Message(ChampionshipProgress progress, Standing leader, Theme theme)
    {
        if (!progress.IsOver)
        {
            return (Text.Get(progress.IsStarted ? "championship.ongoing" : "championship.intro"), theme.Text);
        }

        return leader.Rival is null
            ? (Text.Get("championship.won"), theme.Accent)
            : (Text.Format("championship.lost", leader.Rival.Name), theme.Rival);
    }

    /// <summary>The five events: score if done, highlighted if next, dim if locked.</summary>
    private void DrawEvents(Renderer renderer, ChampionshipProgress progress)
    {
        var theme = renderer.Theme;

        // With a finger, the tables leave the corners to the buttons of the menu.
        var touch = Input.UsingTouch;
        var rowHeight = touch ? 56f : 62f;
        ScreenDrawing.DrawPanel(renderer, touch ? new Rectangle(40, 156, 530, 344) : new Rectangle(40, 156, 570, 380));
        renderer.DrawText(renderer.UiFont, Text.Get("championship.events"), new Vector2(64f, 170f), theme.Accent, TextAlign.Left, 0.72f);

        for (var i = 0; i < ChampionshipProgress.Disciplines.Count; i++)
        {
            var discipline = ChampionshipProgress.Disciplines[i];
            var y = 214f + i * rowHeight;
            var isDone = i < progress.Events.Count;
            var isNext = i == progress.Events.Count;
            var color = isDone ? theme.Good : isNext ? theme.Accent : theme.TextDim;
            renderer.FillRect(64f, y, 5f, 48f, color);
            renderer.DrawText(renderer.UiFont, Text.Get($"discipline.{discipline}"), new Vector2(84f, y), color, TextAlign.Left, 0.78f);

            string status;
            if (isDone)
            {
                var record = progress.Events[i];
                var place = ChampionshipProgress.PlaceOfPlayer(progress.RankingOf(discipline, record.Attempt, record.Score));
                status = Text.Format("championship.eventDone", place, FormatScore(record.Score, Text.Culture));
            }
            else if (discipline == Discipline.Freestyle)
            {
                status = Text.Get("championship.final");
            }
            else
            {
                status = Text.Format("championship.needed", ChampionshipProgress.PlaceNeeded(discipline));
            }

            var scale = touch ? ScreenDrawing.FitScale(renderer, renderer.UiFont, status, 470f, 0.56f) : 0.56f;
            renderer.DrawText(renderer.UiFont, status, new Vector2(84f, y + 26f), theme.TextDim, TextAlign.Left, scale);
        }
    }

    /// <summary>The overall table, with the player's row highlighted.</summary>
    private void DrawStandings(Renderer renderer, ChampionshipProgress progress, System.Collections.Generic.IReadOnlyList<Standing> standings)
    {
        var theme = renderer.Theme;
        var panel = Input.UsingTouch ? new Rectangle(590, 156, 516, 380) : new Rectangle(640, 156, 600, 380);
        ScreenDrawing.DrawPanel(renderer, panel);
        renderer.DrawText(renderer.UiFont, Text.Get("championship.standings"), new Vector2(panel.Left + 24f, 170f), theme.Accent, TextAlign.Left, 0.72f);
        renderer.DrawText(renderer.UiFont, Text.Get("championship.points"), new Vector2(panel.Right - 24f, 170f), theme.TextDim, TextAlign.Right, 0.6f);

        for (var i = 0; i < standings.Count; i++)
        {
            var standing = standings[i];
            var y = 212f + i * 39f;
            var isPlayer = standing.Rival is null;
            if (isPlayer)
            {
                renderer.FillRect(panel.Left + 12f, y - 2f, panel.Width - 24f, 34f, theme.Accent * 0.2f);
            }

            // Before the first event everybody has zero points: a place would mean nothing.
            var place = progress.Events.Count == 0 ? "-" : (i + 1).ToString(CultureInfo.InvariantCulture);
            var color = isPlayer ? theme.Accent : theme.Text;
            renderer.DrawText(renderer.UiFont, place, new Vector2(panel.Left + 50f, y), color, TextAlign.Right, 0.7f);
            renderer.DrawText(renderer.UiFont, standing.Rival?.Name ?? Text.Get("result.you"), new Vector2(panel.Left + 72f, y), color, TextAlign.Left, 0.7f);
            renderer.DrawText(renderer.UiFont, standing.Points.ToString(CultureInfo.InvariantCulture), new Vector2(panel.Right - 24f, y), color, TextAlign.Right, 0.7f);
        }
    }

    /// <summary>One decimal place, with the separator of the language.</summary>
    /// <param name="score">The score.</param>
    /// <param name="culture">Culture of the current language.</param>
    public static string FormatScore(float score, CultureInfo culture) => MathF.Round(score, 1).ToString("0.0", culture);

    /// <summary>Starts over with new rivals' results.</summary>
    private void NewSeason()
    {
        Services.Championship.StartSeason(GameServices.NewSeed());
        Services.SaveChampionship();
        Services.Scenes.Switch(new ChampionshipScene(Services));
    }

    /// <summary>Returns to the main menu.</summary>
    private void GoBack() => Services.Scenes.Switch(new MainMenuScene(Services));
}
