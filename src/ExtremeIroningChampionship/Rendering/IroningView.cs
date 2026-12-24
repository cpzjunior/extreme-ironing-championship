using System;
using Microsoft.Xna.Framework;
using ExtremeIroningChampionship.Core;

namespace ExtremeIroningChampionship.Rendering;

/// <summary>
/// Close-up views used at a station: the board being balanced and the garment being ironed.
/// </summary>
public static class IroningView
{
    /// <summary>Left edge of the cloth on the screen.</summary>
    public const float ClothLeft = (GameInfo.VirtualWidth - Cloth.Width) / 2f;

    /// <summary>Top edge of the cloth on the screen.</summary>
    public const float ClothTop = 236f;

    private static readonly Color BoardColor = new(96, 176, 196);
    private static readonly Color BoardShade = new(54, 104, 124);
    private static readonly Color Burn = new(74, 44, 28);

    /// <summary>Converts a screen position (the mouse) to cloth units.</summary>
    /// <param name="screen">Position on the virtual screen.</param>
    public static System.Numerics.Vector2 ScreenToCloth(Vector2 screen) => new(screen.X - ClothLeft, screen.Y - ClothTop);

    /// <summary>Color of a garment without creases.</summary>
    /// <param name="garment">The garment.</param>
    public static Color GarmentColor(GarmentKind garment) => garment switch
    {
        GarmentKind.DressShirt => new Color(226, 236, 250),
        GarmentKind.SilkDress => new Color(232, 128, 172),
        GarmentKind.Tuxedo => new Color(84, 90, 116),
        _ => new Color(250, 196, 84),
    };

    /// <summary>Draws the board and the garment with its creases, heat and burns.</summary>
    /// <param name="renderer">Where to draw.</param>
    /// <param name="station">The ironing.</param>
    /// <param name="garment">Garment being ironed.</param>
    /// <param name="offset">Shake of the station.</param>
    public static void DrawCloth(Renderer renderer, IroningStation station, GarmentKind garment, Vector2 offset)
    {
        var left = ClothLeft + offset.X;
        var top = ClothTop + offset.Y;
        renderer.FillRect(left - 46f, top - 22f, Cloth.Width + 92f, Cloth.Height + 44f, BoardShade);
        renderer.FillRect(left - 40f, top - 28f, Cloth.Width + 80f, Cloth.Height + 44f, BoardColor);

        var color = GarmentColor(garment);
        DrawSleeves(renderer, left, top, color);

        const float size = Cloth.CellSize;
        for (var row = 0; row < Cloth.Rows; row++)
        {
            for (var column = 0; column < Cloth.Columns; column++)
            {
                DrawCell(renderer, station.Cloth, color, column, row, left + column * size, top + row * size);
            }
        }

        DrawDetails(renderer, garment, left, top);
    }

    /// <summary>Draws the iron seen from above, with its shadow, steam and heat ring.</summary>
    /// <param name="renderer">Where to draw.</param>
    /// <param name="station">The ironing.</param>
    /// <param name="offset">Shake of the station.</param>
    /// <param name="time">Animation clock.</param>
    public static void DrawIron(Renderer renderer, IroningStation station, Vector2 offset, float time)
    {
        var center = new Vector2(ClothLeft + station.Iron.X, ClothTop + station.Iron.Y) + offset;

        // Lifted: the iron is drawn higher and its shadow stays on the cloth.
        var lift = station.IsPressed ? 0f : 26f;
        renderer.FillEllipse(center + new Vector2(6f, 8f), 60f, 40f, Color.Black * (station.IsPressed ? 0.3f : 0.18f));
        var body = center - new Vector2(0f, lift);

        renderer.FillEllipse(body, IroningStation.IronHalfWidth, IroningStation.IronHalfHeight, new Color(206, 212, 224));
        renderer.FillEllipse(body, 50f, 32f, new Color(52, 118, 200));
        renderer.FillEllipse(body + new Vector2(-6f, -3f), 34f, 13f, new Color(34, 78, 140));
        renderer.FillEllipse(body + new Vector2(-6f, -7f), 32f, 9f, new Color(84, 156, 232));
        renderer.FillCircle(body + new Vector2(36f, 0f), 5f, station.IsPressed ? new Color(255, 90, 70) : new Color(120, 240, 140));

        if (station.IsSteaming)
        {
            for (var i = 0; i < 9; i++)
            {
                var age = (time * 1.6f + i / 9f) % 1f;
                var angle = i * 2.4f;
                var puff = body + new Vector2(MathF.Cos(angle) * (50f + age * 40f), MathF.Sin(angle) * (30f + age * 20f) - age * 60f);
                renderer.FillCircle(puff, 10f + age * 18f, Color.White * (0.5f * (1f - age)));
            }
        }
    }

    /// <summary>Hottest cell under the iron, from 0 to 1, for the heat gauge.</summary>
    /// <param name="station">The ironing.</param>
    public static float HeatUnderIron(IroningStation station)
    {
        var hottest = 0f;
        for (var row = 0; row < Cloth.Rows; row++)
        {
            for (var column = 0; column < Cloth.Columns; column++)
            {
                if (Cloth.IsUnder(station.Iron, column, row))
                {
                    hottest = MathF.Max(hottest, station.Cloth.HeatAt(column, row));
                }
            }
        }

        return hottest;
    }

    /// <summary>Draws the balancing board and the level gauge.</summary>
    /// <param name="renderer">Where to draw.</param>
    /// <param name="setup">The board.</param>
    public static void DrawSetup(Renderer renderer, BoardSetup setup)
    {
        var theme = renderer.Theme;
        var isLevel = MathF.Abs(setup.Tilt) <= BoardSetup.LevelTilt;
        renderer.FillRect(330f, 150f, 620f, 330f, theme.Panel * 0.88f);

        AthleteArt.DrawStandingBoard(renderer, new Vector2(640f, 400f), setup.Tilt * 0.6f, 5f);

        const float gaugeWidth = 480f;
        const float left = 640f - gaugeWidth / 2f;
        renderer.FillRect(left, 432f, gaugeWidth, 14f, theme.Bad * 0.6f);
        renderer.FillRect(640f - gaugeWidth / 2f * BoardSetup.LevelTilt, 432f, gaugeWidth * BoardSetup.LevelTilt, 14f, theme.Good);
        renderer.FillRect(640f + setup.Tilt * gaugeWidth / 2f - 4f, 424f, 8f, 30f, theme.Text);

        var progress = Math.Clamp(setup.LevelSeconds / BoardSetup.LevelSecondsNeeded, 0f, 1f);
        renderer.FillRect(left, 460f, gaugeWidth, 8f, Color.Black * 0.4f);
        renderer.FillRect(left, 460f, gaugeWidth * progress, 8f, isLevel ? theme.Good : theme.Accent);
    }

    /// <summary>One cell: folds get more lines and darker shadows the more creased they are.</summary>
    private static void DrawCell(Renderer renderer, Cloth cloth, Color color, int column, int row, float x, float y)
    {
        const float size = Cloth.CellSize;
        if (cloth.IsBurned(column, row))
        {
            renderer.FillRect(x, y, size, size, Color.Lerp(color, Burn, 0.55f));
            renderer.FillEllipse(new Vector2(x + size / 2f, y + size / 2f), 19f, 17f, Burn);
            return;
        }

        var wrinkle = cloth.WrinkleAt(column, row);
        var heat = cloth.HeatAt(column, row);
        var shade = Color.Lerp(color, Color.Black, wrinkle * 0.2f);
        renderer.FillRect(x, y, size, size, Color.Lerp(shade, new Color(255, 90, 40), heat * heat * 0.6f));
        if (wrinkle <= 0.05f)
        {
            return;
        }

        var hash = WorldArt.Hash(row * Cloth.Columns + column);
        var angle = (hash % 100) / 100f * MathF.PI;
        var center = new Vector2(x + size / 2f, y + size / 2f);
        var dark = Color.Black * (0.4f * wrinkle);
        renderer.FillRotatedRect(center, 34f, 2.5f + 2.5f * wrinkle, dark, angle);
        renderer.FillRotatedRect(center + new Vector2(2f, -4f), 26f, 2f, Color.White * (0.35f * wrinkle), angle + 0.2f);

        if (cloth.NeedsSteam(column, row))
        {
            // A cross marks what only steam can fix.
            renderer.FillRotatedRect(center, 26f, 4f, new Color(40, 90, 200) * 0.75f, angle + MathF.PI / 2f);
            renderer.FillRotatedRect(center, 26f, 4f, new Color(40, 90, 200) * 0.75f, angle);
        }
    }

    /// <summary>Sleeves (or the skirt's edge) outside the ironed area, so it looks like clothing.</summary>
    private static void DrawSleeves(Renderer renderer, float left, float top, Color color)
    {
        var dark = Color.Lerp(color, Color.Black, 0.25f);
        renderer.FillRotatedRect(new Vector2(left - 12f, top + 74f), 70f, 118f, dark, 0.35f);
        renderer.FillRotatedRect(new Vector2(left + Cloth.Width + 12f, top + 74f), 70f, 118f, dark, -0.35f);
    }

    /// <summary>Collars, buttons and bows, drawn over the cells without hiding them.</summary>
    private static void DrawDetails(Renderer renderer, GarmentKind garment, float left, float top)
    {
        var middle = left + Cloth.Width / 2f;
        switch (garment)
        {
            case GarmentKind.DressShirt:
                for (var i = 0; i < 6; i++)
                {
                    renderer.FillCircle(new Vector2(middle, top + 50f + i * 62f), 6f, new Color(70, 100, 160));
                }

                renderer.FillRotatedRect(new Vector2(middle - 44f, top + 4f), 84f, 16f, new Color(150, 180, 220), 0.3f);
                renderer.FillRotatedRect(new Vector2(middle + 44f, top + 4f), 84f, 16f, new Color(150, 180, 220), -0.3f);
                break;
            case GarmentKind.SilkDress:
                renderer.FillRect(left, top + 150f, Cloth.Width, 8f, new Color(150, 50, 100) * 0.7f);
                renderer.FillCircle(new Vector2(middle, top + 154f), 13f, new Color(150, 50, 100));
                break;
            case GarmentKind.Tuxedo:
                renderer.FillEllipse(new Vector2(middle - 26f, top + 12f), 26f, 13f, new Color(214, 58, 72));
                renderer.FillEllipse(new Vector2(middle + 26f, top + 12f), 26f, 13f, new Color(214, 58, 72));
                renderer.FillCircle(new Vector2(middle, top + 12f), 9f, new Color(150, 34, 52));
                break;
            default:
                renderer.FillDome(new Vector2(middle, top - 2f), 70f, 16f, new Color(196, 130, 40));
                break;
        }
    }
}
