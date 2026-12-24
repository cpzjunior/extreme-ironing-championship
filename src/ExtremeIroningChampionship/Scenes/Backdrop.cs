using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ExtremeIroningChampionship.Core;
using ExtremeIroningChampionship.Rendering;

namespace ExtremeIroningChampionship.Scenes;

/// <summary>
/// The mountains behind the menus, with an athlete ironing on the highest peak. It is shared by
/// every menu screen, so it never restarts when the player moves between them.
/// </summary>
public sealed class Backdrop
{
    private float _time;

    /// <summary>Creates the backdrop for a screen size.</summary>
    /// <param name="width">Virtual screen width.</param>
    /// <param name="height">Virtual screen height.</param>
    public Backdrop(int width, int height)
    {
        Width = width;
        Height = height;
    }

    /// <summary>Virtual screen width.</summary>
    public int Width { get; }

    /// <summary>Virtual screen height.</summary>
    public int Height { get; }

    /// <summary>Advances the animation.</summary>
    /// <param name="deltaSeconds">Frame duration.</param>
    public void Update(float deltaSeconds) => _time += deltaSeconds;

    /// <summary>Draws the sky, the clouds, the mountains and the athlete with the theme's colors.</summary>
    /// <param name="renderer">Where to draw.</param>
    public void Draw(Renderer renderer)
    {
        var theme = renderer.Theme;
        renderer.FillVerticalGradient(new Rectangle(0, 0, Width, Height), theme.Background, theme.BackgroundLow);

        for (var i = 0; i < 6; i++)
        {
            var x = (i * 260f + _time * (12f + i * 3f)) % (Width + 300f) - 150f;
            var y = 90f + i * 47f % 220f;
            renderer.FillEllipse(new Vector2(x, y), 70f, 20f, Color.White * 0.16f);
            renderer.FillEllipse(new Vector2(x + 40f, y - 10f), 44f, 18f, Color.White * 0.16f);
        }

        var far = Color.Lerp(theme.BackgroundLow, Color.Black, 0.22f);
        var near = Color.Lerp(theme.BackgroundLow, Color.Black, 0.42f);
        for (var i = 0; i < 8; i++)
        {
            renderer.FillTriangle(new Vector2(i * 190f - 30f, Height), 380f, 200f + WorldArt.Hash(i) % 130, far);
        }

        // The stage peak: the point is cut flat to make room for the board.
        renderer.FillTriangle(new Vector2(1110f, Height + 40f), 460f, 400f, near);
        renderer.FillRect(1050f, 412f, 120f, 9f, Color.Lerp(near, Color.White, 0.3f));
        AthleteArt.DrawStandingBoard(renderer, new Vector2(1122f, 412f), 0f, 1.2f);
        AthleteArt.Draw(renderer, new Vector2(1080f, 412f), new AthleteLook(AthletePose.Iron, Time: _time, IronPose: IdlePose()), 1.2f);
        for (var i = 0; i < 5; i++)
        {
            var age = (_time * 0.4f + i / 5f) % 1f;
            renderer.FillCircle(new Vector2(1122f + MathF.Sin(age * 6f + i) * 9f, 374f - age * 84f), 5f + age * 11f, Color.White * (0.3f * (1f - age)));
        }
    }

    /// <summary>Every few seconds the athlete strikes a pose.</summary>
    private PoseKind? IdlePose() => (_time % 9f) switch
    {
        > 7.8f => PoseKind.Flamingo,
        > 3.4f and < 4.6f => PoseKind.OneArm,
        _ => null,
    };
}

/// <summary>Drawing helpers shared by every screen.</summary>
public static class ScreenDrawing
{
    /// <summary>Darkens everything drawn so far, for overlays and pause screens.</summary>
    /// <param name="renderer">Where to draw.</param>
    /// <param name="amount">0 (no change) to 1 (black).</param>
    public static void Dim(Renderer renderer, float amount = 0.65f) =>
        renderer.FillRect(0f, 0f, renderer.Width, renderer.Height, Color.Black * amount);

    /// <summary>A translucent box, so texts stay readable over any picture.</summary>
    /// <param name="renderer">Where to draw.</param>
    /// <param name="area">Area of the box.</param>
    /// <param name="opacity">From 0 to 1.</param>
    public static void DrawPanel(Renderer renderer, Rectangle area, float opacity = 0.82f) =>
        renderer.FillRect(area, renderer.Theme.Panel * opacity);

    /// <summary>Screen title in the standard position.</summary>
    /// <param name="renderer">Where to draw.</param>
    /// <param name="title">Text of the title.</param>
    /// <param name="y">Top of the title.</param>
    public static void DrawTitle(Renderer renderer, string title, float y = 60f) =>
        DrawShadowedText(renderer, renderer.TitleFont, title, new Vector2(renderer.Width / 2f, y), renderer.Theme.Text, 0.8f);

    /// <summary>
    /// Centered text with a soft dark shadow, so big words stay readable over the bright sky
    /// of the backdrop in every theme. Texts wider than the screen shrink to fit.
    /// </summary>
    /// <param name="renderer">Where to draw.</param>
    /// <param name="font">Font to use.</param>
    /// <param name="text">Text to draw.</param>
    /// <param name="position">Top center of the text.</param>
    /// <param name="color">Text color.</param>
    /// <param name="scale">Size multiplier.</param>
    public static void DrawShadowedText(Renderer renderer, SpriteFont font, string text, Vector2 position, Color color, float scale)
    {
        scale = FitScale(renderer, font, text, renderer.Width - 60f, scale);
        renderer.DrawText(font, text, position + new Vector2(3f, 3f), Color.Black * 0.35f, TextAlign.Center, scale);
        renderer.DrawText(font, text, position, color, TextAlign.Center, scale);
    }

    /// <summary>The largest scale, up to the wanted one, at which a text fits a width.</summary>
    /// <param name="renderer">Measures the text.</param>
    /// <param name="font">Font to use.</param>
    /// <param name="text">Text to fit.</param>
    /// <param name="maxWidth">Available width.</param>
    /// <param name="scale">Wanted scale.</param>
    public static float FitScale(Renderer renderer, SpriteFont font, string text, float maxWidth, float scale)
    {
        var width = renderer.MeasureWidth(font, text, scale);
        return width <= maxWidth ? scale : scale * maxWidth / width;
    }

    /// <summary>Small dim text centered near the bottom of the screen (hints, help).</summary>
    /// <param name="renderer">Where to draw.</param>
    /// <param name="text">Text to draw.</param>
    /// <param name="y">Top of the text.</param>
    public static void DrawFooter(Renderer renderer, string text, float y = 680f)
    {
        var scale = FitScale(renderer, renderer.UiFont, text, renderer.Width - 40f, 0.62f);
        renderer.DrawText(renderer.UiFont, text, new Vector2(renderer.Width / 2f, y), renderer.Theme.TextDim, TextAlign.Center, scale);
    }
}
