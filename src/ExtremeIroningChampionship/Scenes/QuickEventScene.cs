using System;
using Microsoft.Xna.Framework;
using ExtremeIroningChampionship.Core;
using ExtremeIroningChampionship.Rendering;
using ExtremeIroningChampionship.UI;

namespace ExtremeIroningChampionship.Scenes;

/// <summary>
/// Lets the player build a single event. The choices are remembered for next time, and the
/// best score of each scenery is the goal to beat.
/// </summary>
public sealed class QuickEventScene : Scene
{
    private readonly Menu _menu;
    private readonly MenuItem _garmentItem;

    /// <summary>Builds the menu.</summary>
    /// <param name="services">Shared game services.</param>
    public QuickEventScene(GameServices services)
        : base(services)
    {
        var quick = services.Settings.Quick;
        _garmentItem = Choice("quick.garment", () => quick.Garment, value => quick.Garment = value, value => Text.Get($"garment.{value}"));
        _menu = new Menu { Top = 160f, RowHeight = 58f, Width = 820f, OnBack = GoBack }
            .Add(new ButtonItem(() => Text.Get("briefing.start"), Start))
            .Add(Choice("quick.scenery", () => quick.Scenery, value => quick.Scenery = value, value => Text.Get($"scenery.{value}")))
            .Add(_garmentItem)
            .Add(Choice("quick.length", () => quick.Length, value => quick.Length = value, value => Text.Get($"length.{value}")))
            .Add(Choice("quick.modifier", () => quick.Modifier, value => quick.Modifier = value, value => Text.Get($"modifier.{value}")))
            .Add(new ButtonItem(() => Text.Get("options.back"), GoBack));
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
        ScreenDrawing.DrawTitle(renderer, Text.Get("menu.quick"), 40f);
        _menu.Draw(renderer);

        var quick = Services.Settings.Quick;
        var best = Services.Records.BestOf(quick.Scenery);
        var record = best > 0f
            ? Text.Format("quick.best", ChampionshipScene.FormatScore(best, Text.Culture))
            : Text.Get("quick.noBest");
        renderer.DrawText(renderer.UiFont, record, new Vector2(640f, 530f), renderer.Theme.Accent, TextAlign.Center, 0.75f);

        var help = Text.Get(_menu.Selected == _garmentItem ? $"garment.{quick.Garment}.help" : $"modifier.{quick.Modifier}.help");
        renderer.DrawWrapped(renderer.UiFont, help, 640f, 574f, 1100f, renderer.Theme.Text, 0.68f);
        ScreenDrawing.DrawFooter(renderer, Text.Get($"control.help.{Services.Settings.Control.ToString().ToLowerInvariant()}"));
    }

    /// <summary>A choice row over a whole enum that saves after every change.</summary>
    private ChoiceItem<T> Choice<T>(string labelKey, Func<T> get, Action<T> set, Func<T, string> format)
        where T : struct, Enum =>
        new(() => Text.Get(labelKey), Enum.GetValues<T>(), get, value =>
        {
            set(value);
            Services.SaveSettings();
        }, format);

    /// <summary>Starts an event with a new course.</summary>
    private void Start() => Services.Scenes.Switch(CreateEvent());

    /// <summary>Builds the event with the current choices.</summary>
    private PerformanceScene CreateEvent()
    {
        var quick = Services.Settings.Quick;
        var scenery = quick.Scenery;
        return new PerformanceScene(Services, new PerformanceSetup(
            quick.ToRules(),
            GameServices.NewSeed(),
            Text.Get($"scenery.{scenery}"),
            result =>
            {
                var previous = Services.Records.BestOf(scenery);
                var isRecord = Services.Records.Submit(scenery, MathF.Round(result.Score.Total, 1));
                Services.SaveRecords();
                return new ResultScene(Services, result, new QuickOutcome(isRecord, previous, CreateEvent));
            },
            () => this));
    }

    /// <summary>Returns to the main menu.</summary>
    private void GoBack() => Services.Scenes.Switch(new MainMenuScene(Services));
}
