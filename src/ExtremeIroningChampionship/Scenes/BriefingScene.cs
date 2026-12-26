using System;
using System.Linq;
using Microsoft.Xna.Framework;
using ExtremeIroningChampionship.Core;
using ExtremeIroningChampionship.Core.Championship;
using ExtremeIroningChampionship.Rendering;
using ExtremeIroningChampionship.UI;

namespace ExtremeIroningChampionship.Scenes;

/// <summary>
/// Presents the next championship event: what is new, what must be ironed, the place needed and
/// a word from a rival. In the Freestyle final, the player also builds the performance here.
/// </summary>
public sealed class BriefingScene : Scene
{
    private static readonly EventModifier[] FreestyleModifiers = Enum.GetValues<EventModifier>();

    private readonly Discipline _discipline;
    private readonly Rival _speaker;
    private readonly Menu _menu;
    private Scenery _scenery = Scenery.Forest;
    private GarmentKind _garment = GarmentKind.TShirt;
    private EventModifier _modifier = EventModifier.None;

    /// <summary>Builds the briefing.</summary>
    /// <param name="services">Shared game services.</param>
    /// <param name="discipline">The event to present.</param>
    public BriefingScene(GameServices services, Discipline discipline)
        : base(services)
    {
        _discipline = discipline;

        // The specialist of the discipline speaks; without one, the champion does.
        _speaker = RivalCatalog.All.LastOrDefault(rival => rival.Favorite == discipline) ?? RivalCatalog.All[^1];

        var isFreestyle = discipline == Discipline.Freestyle;
        _menu = new Menu { Top = isFreestyle ? 408f : 476f, RowHeight = 50f, Width = 860f, TextScale = 0.85f, ButtonsAtBottom = true, OnBack = GoBack }
            .Add(new ButtonItem(() => Text.Get("briefing.start"), Start));

        if (isFreestyle)
        {
            _menu
                .Add(new ChoiceItem<Scenery>(() => Text.Get("quick.scenery"), Enum.GetValues<Scenery>(), () => _scenery, value => _scenery = value,
                    value => WithBonus($"scenery.{value}", RulesCatalog.SceneryBonus(value))))
                .Add(new ChoiceItem<GarmentKind>(() => Text.Get("quick.garment"), Enum.GetValues<GarmentKind>(), () => _garment, value => _garment = value,
                    value => WithBonus($"garment.{value}", RulesCatalog.GarmentBonus(value))))
                .Add(new ChoiceItem<EventModifier>(() => Text.Get("quick.modifier"), FreestyleModifiers, () => _modifier, value => _modifier = value,
                    value => WithBonus($"modifier.{value}", RulesCatalog.ModifierBonus(value))));
        }

        _menu.Add(new ButtonItem(() => Text.Get("options.back"), GoBack));
    }

    /// <summary>Rules of the event with the current choices.</summary>
    private EventRules Rules => _discipline == Discipline.Freestyle
        ? RulesCatalog.Freestyle(_scenery, _garment, _modifier)
        : RulesCatalog.For(_discipline);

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
        var theme = renderer.Theme;
        ScreenDrawing.DrawTitle(renderer, Text.Get($"discipline.{_discipline}"), 24f);

        var isFreestyle = _discipline == Discipline.Freestyle;
        ScreenDrawing.DrawPanel(renderer, new Rectangle(110, 110, 1060, isFreestyle ? 284 : 336));

        var y = 126f;
        y += renderer.DrawWrapped(renderer.UiFont, Text.Get($"discipline.{_discipline}.text"), 640f, y, 1000f, theme.Text, 0.72f) + 12f;
        if (!isFreestyle)
        {
            renderer.DrawText(renderer.UiFont, Text.Format("briefing.garment", Text.Get($"garment.{Rules.Garment}")), new Vector2(640f, y), theme.Accent, TextAlign.Center, 0.72f);
            y += 30f;
            y += renderer.DrawWrapped(renderer.UiFont, Text.Get($"garment.{Rules.Garment}.help"), 640f, y, 1000f, theme.TextDim, 0.64f) + 12f;
            renderer.DrawText(renderer.UiFont, Text.Format("championship.needed", ChampionshipProgress.PlaceNeeded(_discipline)), new Vector2(640f, y), theme.Good, TextAlign.Center, 0.72f);
            y += 40f;
        }
        else
        {
            var difficulty = Text.Format("briefing.difficulty", ChampionshipScene.FormatScore(Scoring.Difficulty(Rules, StationRisk.Insane), Text.Culture));
            renderer.DrawText(renderer.UiFont, difficulty, new Vector2(640f, y), theme.Accent, TextAlign.Center, 0.72f);
            y += 34f;
        }

        var quote = $"\"{Text.Get($"rival.{_speaker.Id}.intro")}\" - {_speaker.Name}";
        renderer.DrawWrapped(renderer.UiFont, quote, 640f, y, 980f, theme.Rival, 0.66f);

        _menu.Draw(renderer);
        if (Input.UsingTouch)
        {
            // Two lines, between the buttons.
            renderer.DrawWrapped(renderer.UiFont, ControlsHelp(), 640f, 660f, 850f, theme.TextDim, 0.6f);
            return;
        }

        ScreenDrawing.DrawFooter(renderer, ControlsHelp());
    }

    /// <summary>Name of an option followed by the difficulty points it adds.</summary>
    private string WithBonus(string key, float bonus) =>
        bonus > 0f ? $"{Text.Get(key)} +{bonus.ToString("0.#", Text.Culture)}" : Text.Get(key);

    /// <summary>Controls of the chosen device.</summary>
    private string ControlsHelp() => Text.Get($"control.help.{Services.Settings.Control.ToString().ToLowerInvariant()}");

    /// <summary>Starts the event.</summary>
    private void Start()
    {
        var setup = new PerformanceSetup(
            Rules,
            Services.Championship.CourseSeed,
            Text.Get($"discipline.{_discipline}"),
            Finish,
            () => new ChampionshipScene(Services));
        Services.Scenes.Switch(new PerformanceScene(Services, setup));
    }

    /// <summary>Registers the score, saves and shows the ranking.</summary>
    private IScene Finish(PerformanceResult result)
    {
        var (ranking, place, qualified) = Services.Championship.Submit(result.Score.Total);
        Services.SaveChampionship();
        return new ResultScene(Services, result, new ChampionshipOutcome(_discipline, ranking, place, qualified));
    }

    /// <summary>Returns to the season screen.</summary>
    private void GoBack() => Services.Scenes.Switch(new ChampionshipScene(Services));
}
