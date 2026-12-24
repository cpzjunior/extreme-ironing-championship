using Microsoft.Xna.Framework;
using ExtremeIroningChampionship.Rendering;
using ExtremeIroningChampionship.UI;

namespace ExtremeIroningChampionship.Scenes;

/// <summary>Title screen: championship, quick event, options and quit.</summary>
public sealed class MainMenuScene : Scene
{
    private readonly Menu _menu;

    /// <summary>Builds the menu.</summary>
    /// <param name="services">Shared game services.</param>
    public MainMenuScene(GameServices services)
        : base(services)
    {
        _menu = new Menu { Top = 360f, RowHeight = 60f, Width = 520f }
            .Add(new ButtonItem(() => Text.Get("menu.championship"), () => Services.Scenes.Switch(new ChampionshipScene(Services))))
            .Add(new ButtonItem(() => Text.Get("menu.quick"), () => Services.Scenes.Switch(new QuickEventScene(Services))))
            .Add(new ButtonItem(() => Text.Get("menu.options"), () => Services.Scenes.Switch(new OptionsScene(Services, this))))
            .Add(new ButtonItem(() => Text.Get("menu.quit"), Services.Quit));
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
        ScreenDrawing.DrawShadowedText(renderer, renderer.TitleFont, GameInfo.Title, new Vector2(640f, 90f), renderer.Theme.Text, 1.25f);
        ScreenDrawing.DrawShadowedText(renderer, renderer.TitleFont, GameInfo.Subtitle, new Vector2(640f, 190f), renderer.Theme.Accent, 0.55f);
        ScreenDrawing.DrawShadowedText(renderer, renderer.UiFont, Text.Get("menu.tagline"), new Vector2(640f, 256f), renderer.Theme.TextDim, 0.8f);
        _menu.Draw(renderer);

        if (Services.Championship.Titles > 0)
        {
            renderer.DrawText(renderer.UiFont, Text.Format("menu.titles", Services.Championship.Titles), new Vector2(20f, 20f), renderer.Theme.Accent, TextAlign.Left, 0.65f);
        }

        ScreenDrawing.DrawFooter(renderer, Text.Get("menu.hint"));
        renderer.DrawText(renderer.UiFont, GameInfo.Version, new Vector2(1260f, 20f), renderer.Theme.TextDim * 0.8f, TextAlign.Right, 0.55f);
    }
}
