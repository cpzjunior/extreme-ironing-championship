using System;
using Microsoft.Xna.Framework;
using ExtremeIroningChampionship.Core;

namespace ExtremeIroningChampionship.Rendering;

/// <summary>
/// The six techniques that earn creativity as small icons: three tricks, then three poses. A
/// technique already shown is a filled disc and a missing one is only a ring, so the
/// difference does not depend on seeing colors.
/// </summary>
public static class TechniqueIcons
{
    /// <summary>Number of tricks; poses come after them in the row.</summary>
    public const int TrickCount = 3;

    /// <summary>Radius of an icon at scale 1.</summary>
    private const float Radius = 15f;

    private const float Spacing = 34f;
    private const float GroupGap = 10f;

    /// <summary>Width of the whole row at scale 1.</summary>
    public const float RowWidth = Spacing * (TechniquesShown.Total - 1) + GroupGap + Radius * 2f;

    /// <summary>Position of a trick in the row.</summary>
    /// <param name="kind">The trick.</param>
    public static int IndexOf(TrickKind kind) => (int)kind;

    /// <summary>Position of a pose in the row.</summary>
    /// <param name="kind">The pose.</param>
    public static int IndexOf(PoseKind kind) => TrickCount + (int)kind;

    /// <summary>Draws the six icons.</summary>
    /// <param name="renderer">Where to draw.</param>
    /// <param name="shown">Techniques already shown.</param>
    /// <param name="center">Center of the row.</param>
    /// <param name="scale">Size multiplier.</param>
    /// <param name="glow">Glow of each icon from 0 to 1, or null for none.</param>
    public static void DrawRow(Renderer renderer, TechniquesShown shown, Vector2 center, float scale = 1f, float[]? glow = null)
    {
        for (var i = 0; i < TechniquesShown.Total; i++)
        {
            var isTrick = i < TrickCount;
            var x = -RowWidth / 2f + Radius + i * Spacing + (isTrick ? 0f : GroupGap);
            var position = center + new Vector2(x * scale, 0f);
            var done = isTrick ? shown.Has((TrickKind)i) : shown.Has((PoseKind)(i - TrickCount));
            DrawIcon(renderer, i, done, position, scale, glow?[i] ?? 0f);
        }
    }

    /// <summary>Draws one icon as large as a button.</summary>
    /// <param name="renderer">Where to draw.</param>
    /// <param name="index">Position in the row (see <c>IndexOf</c>).</param>
    /// <param name="bright">True for a filled disc, false for a ring.</param>
    /// <param name="center">Center.</param>
    /// <param name="radius">Radius.</param>
    public static void Draw(Renderer renderer, int index, bool bright, Vector2 center, float radius) =>
        DrawIcon(renderer, index, bright, center, radius / Radius, glow: 0f);

    /// <summary>One icon: background, then the figure.</summary>
    private static void DrawIcon(Renderer renderer, int index, bool done, Vector2 center, float scale, float glow)
    {
        var theme = renderer.Theme;
        if (glow > 0f)
        {
            renderer.FillCircle(center, (Radius + 12f * glow) * scale, theme.Accent * (0.6f * glow));
        }

        renderer.FillCircle(center, Radius * scale, done ? theme.Accent : theme.TextDim * 0.7f);
        if (!done)
        {
            renderer.FillCircle(center, (Radius - 2f) * scale, theme.Panel);
        }

        var ink = done ? theme.Panel : theme.TextDim;
        void Line(float x1, float y1, float x2, float y2, float thickness = 2.4f) =>
            renderer.DrawLine(center + new Vector2(x1, y1) * scale, center + new Vector2(x2, y2) * scale, ink, thickness * scale);
        void Dot(float x, float y, float radius) =>
            renderer.FillCircle(center + new Vector2(x, y) * scale, radius * scale, ink);

        switch (index)
        {
            case 0: // Board spin: a board turning around its middle.
                Line(-7f, 7f, 7f, -7f, 4f);
                Line(-9f, -3f, -5f, -8f);
                Line(9f, 3f, 5f, 8f);
                break;
            case 1: // Somersault: an athlete upside down.
                Dot(0f, 7f, 3f);
                Line(0f, 4f, 0f, -3f);
                Line(0f, -3f, -5f, -9f);
                Line(0f, -3f, 5f, -9f);
                Line(-6f, 3f, 6f, 3f);
                break;
            case 2: // Board surf: standing on the board.
                Dot(0f, -8f, 3f);
                Line(0f, -5f, 0f, 1f);
                Line(0f, 1f, -4f, 6f);
                Line(0f, 1f, 4f, 6f);
                Line(-10f, 8f, 10f, 8f, 3.4f);
                break;
            case 3: // Arm to the sky.
                Dot(-2f, -5f, 3f);
                Line(-2f, -2f, -2f, 4f);
                Line(-2f, 4f, -5f, 10f);
                Line(-2f, 4f, 1f, 10f);
                Line(-2f, -1f, 6f, -10f);
                break;
            case 4: // Flamingo: one straight leg and one bent.
                Dot(0f, -8f, 3f);
                Line(0f, -5f, 0f, 2f);
                Line(0f, 2f, 0f, 11f);
                Line(0f, 2f, 6f, 5f);
                Line(6f, 5f, 1f, 7f);
                break;
            default: // Bow: the back is horizontal.
                Dot(-9f, 0f, 3f);
                Line(-6f, -2f, 4f, -3f);
                Line(4f, -3f, 4f, 10f);
                Line(-4f, -2f, -4f, 5f);
                break;
        }
    }
}
