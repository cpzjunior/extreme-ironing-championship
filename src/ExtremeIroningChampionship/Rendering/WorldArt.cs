using System;
using Microsoft.Xna.Framework;
using ExtremeIroningChampionship.Core;

namespace ExtremeIroningChampionship.Rendering;

/// <summary>
/// Paints the four sceneries with primitive shapes: sky, distant layers that move slower than
/// the course (parallax), platforms, climbs, rocks and stations.
/// </summary>
public static class WorldArt
{
    /// <summary>
    /// Stable pseudo-random number for decoration. <see cref="Random"/> inside Draw would give
    /// a different picture every frame; a hash of the position always gives the same one.
    /// </summary>
    /// <param name="value">Any number, usually an index.</param>
    public static int Hash(int value)
    {
        unchecked
        {
            var x = (uint)value * 2654435761u;
            x ^= x >> 13;
            x *= 1274126177u;
            return (int)((x ^ (x >> 16)) & 0x7FFFFFFF);
        }
    }

    /// <summary>Draws the sky and the distant layers.</summary>
    /// <param name="renderer">Where to draw.</param>
    /// <param name="scenery">Scenery to paint.</param>
    /// <param name="origin">World position of the top left corner of the screen.</param>
    /// <param name="time">Animation clock.</param>
    public static void DrawBackground(Renderer renderer, Scenery scenery, Vector2 origin, float time)
    {
        var palette = SceneryPalette.Of(scenery);
        renderer.FillVerticalGradient(new Rectangle(0, 0, renderer.Width, renderer.Height), palette.SkyTop, palette.SkyBottom);
        if (scenery != Scenery.Water)
        {
            renderer.FillCircle(new Vector2(1010f, 130f), 48f, Color.White * (scenery == Scenery.Urban ? 0.8f : 0.5f));
        }

        for (var i = 0; i < 7; i++)
        {
            var x = Wrap(i * 250f + time * (6f + i) - origin.X * 0.05f, 1700f) - 200f;
            var y = 70f + Hash(i) % 170;
            var isStorm = scenery is Scenery.Water or Scenery.Urban;
            var cloud = isStorm ? Color.Lerp(palette.SkyTop, Color.Black, 0.25f) * 0.7f : Color.White * 0.35f;
            var size = isStorm ? 2.2f : 1f;
            renderer.FillEllipse(new Vector2(x, y), 74f * size, 18f * size, cloud);
            renderer.FillEllipse(new Vector2(x + 34f * size, y - 11f * size), 42f * size, 18f * size, cloud);
        }

        // Layers rise a little when the athlete climbs, which gives a sense of height.
        DrawLayer(renderer, scenery, palette.Far, origin.X * 0.08f, 470f - origin.Y * 0.05f, 210f, 0.6f, 23, 0.55f);
        DrawLayer(renderer, scenery, palette.Far, origin.X * 0.15f, 560f - origin.Y * 0.1f, 230f, 0.75f, 11);
        DrawMistBand(renderer, palette, 560f - origin.Y * 0.1f, 0.35f);
        DrawLayer(renderer, scenery, palette.Near, origin.X * 0.35f, 640f - origin.Y * 0.22f, 190f, 1f, 57);

        if (scenery == Scenery.Water)
        {
            var sea = Math.Clamp(600f - origin.Y * 0.22f, 330f, 1200f);
            renderer.FillRect(0f, sea, renderer.Width, MathF.Max(0f, renderer.Height - sea), palette.Near);
            for (var i = 0; i < 46; i++)
            {
                var x = Wrap(Hash(i + 900) % 1400 + time * 22f - origin.X * (0.35f + i * 0.004f), 1400f) - 60f;
                var y = sea + 8f + i * 7f;
                renderer.FillRect(x, y, 40f + i, 2.5f, Color.White * 0.22f);
            }
        }
    }

    /// <summary>Draws the part of the course that is on the screen.</summary>
    /// <param name="renderer">Where to draw.</param>
    /// <param name="camera">Camera.</param>
    /// <param name="scenery">Scenery to paint.</param>
    /// <param name="view">The event, which moves platforms and rocks.</param>
    public static void DrawCourse(Renderer renderer, WorldCamera camera, Scenery scenery, IPerformanceView view)
    {
        var course = view.Course;
        var worldTime = view.WorldTime;
        var palette = SceneryPalette.Of(scenery);
        for (var i = 0; i < course.Platforms.Count; i++)
        {
            var platform = course.Platforms[i];
            var left = platform.LeftAt(worldTime);
            if (camera.Sees(left.X, left.X + platform.Width))
            {
                DrawSupport(renderer, camera.ToScreen(left), platform, scenery, palette, i);
            }
        }

        // Between the supports and the platforms: trunks and walls disappear into the abyss,
        // but nothing the player stands on is ever hidden.
        DrawAbyss(renderer, palette, worldTime);

        foreach (var climbable in course.Climbables)
        {
            if (climbable is not null && camera.Sees(climbable.X - 60f, climbable.X + 60f))
            {
                DrawClimbable(renderer, camera, climbable, scenery, palette);
            }
        }

        for (var i = 0; i < course.Platforms.Count; i++)
        {
            var platform = course.Platforms[i];
            var left = platform.LeftAt(worldTime);
            if (camera.Sees(left.X, left.X + platform.Width))
            {
                DrawPlatform(renderer, camera.ToScreen(left), platform, scenery, palette, i, view.CrackedFor(i));
            }
        }

        foreach (var climbable in course.Climbables)
        {
            if (climbable is { RockPeriod: > 0f } && camera.Sees(climbable.X - 20f, climbable.X + 20f))
            {
                DrawPebbles(renderer, camera, climbable, worldTime);
            }

            if (climbable?.RockAt(worldTime) is { } rockY && camera.Sees(climbable.X - 20f, climbable.X + 20f))
            {
                var rock = camera.ToScreen(new Vector2(climbable.X, rockY));
                renderer.FillCircle(rock, Climbable.RockRadius + 2f, new Color(52, 40, 40));
                renderer.FillCircle(rock, Climbable.RockRadius, new Color(150, 128, 116));
                renderer.FillCircle(rock + new Vector2(-4f, -4f), 4f, new Color(196, 176, 160));

                // Above the screen, an arrow warns about what is coming.
                if (rock.Y < 0f)
                {
                    renderer.FillTriangle(new Vector2(rock.X, 92f), 22f, 18f, new Color(255, 110, 100));
                }
            }
        }
    }

    /// <summary>One row of distant shapes: hills, islands, peaks or buildings.</summary>
    private static void DrawLayer(Renderer renderer, Scenery scenery, Color color, float scroll, float baseline, float height, float density, int seed, float opacity = 1f)
    {
        color *= opacity;
        var spacing = 150f / density;
        var first = (int)MathF.Floor(scroll / spacing) - 2;
        var count = (int)(renderer.Width / spacing) + 5;
        for (var i = first; i < first + count; i++)
        {
            var hash = Hash(i + seed * 1000);
            var x = i * spacing - scroll;
            var h = height * (0.55f + (hash % 100) / 220f);
            switch (scenery)
            {
                case Scenery.Water:
                    renderer.FillDome(new Vector2(x, baseline), spacing * 0.9f, h * 0.35f, color);
                    break;
                case Scenery.Rocky:
                    renderer.FillTriangle(new Vector2(x, baseline + 60f), spacing * 2.3f, h * 1.6f, Color.Lerp(color, Color.Black, (hash % 7) * 0.02f));
                    break;
                case Scenery.Urban:
                    renderer.FillRect(x, baseline - h * 1.3f, spacing * 0.86f, h * 1.3f + 400f, color);
                    for (var window = 0; window < 15; window++)
                    {
                        if (Hash(hash + window) % 3 == 0)
                        {
                            renderer.FillRect(x + 14f + window % 3 * 34f, baseline - h * 1.3f + 18f + window / 3 * 32f, 14f, 16f, new Color(255, 220, 130) * 0.55f);
                        }
                    }

                    break;
                default:
                    renderer.FillRect(x - 7f, baseline - h * 0.5f, 14f, h, Color.Lerp(color, Color.Black, 0.2f));
                    renderer.FillTriangle(new Vector2(x, baseline - h * 0.2f), 130f, h * 0.9f, color);
                    renderer.FillTriangle(new Vector2(x, baseline - h * 0.6f), 100f, h * 0.8f, color);
                    break;
            }
        }

        renderer.FillRect(0f, baseline, renderer.Width, MathF.Max(0f, renderer.Height - baseline), color);
    }

    /// <summary>What holds the platform up, drawn behind everything.</summary>
    private static void DrawSupport(Renderer renderer, Vector2 left, Platform platform, Scenery scenery, SceneryPalette palette, int index)
    {
        var middle = left.X + platform.Width / 2f;
        switch (scenery)
        {
            case Scenery.Water:
                // Every raft floats on top of its own waterfall: the river comes down in steps,
                // which explains rafts at different heights.
                renderer.FillRect(left.X - 14f, left.Y + 20f, platform.Width + 28f, 900f, Color.Lerp(palette.Near, palette.SkyBottom, 0.25f));
                for (var i = 0; i < 7; i++)
                {
                    var x = left.X + 4f + (Hash(index * 61 + i) % 100) / 100f * (platform.Width - 8f);
                    renderer.FillRect(x, left.Y + 40f + Hash(index * 17 + i) % 60, 4f, 860f, Color.White * 0.28f);
                }

                renderer.FillEllipse(new Vector2(middle, left.Y + 24f), platform.Width * 0.6f, 9f, Color.White * 0.75f);
                break;
            case Scenery.Rocky:
                renderer.FillRect(left.X + 8f, left.Y + 6f, platform.Width - 16f, 900f, palette.Support);
                for (var i = 0; i < 12; i++)
                {
                    var hash = Hash(index * 40 + i);
                    renderer.FillEllipse(new Vector2(left.X + 24f + hash % (int)MathF.Max(1f, platform.Width - 48f), left.Y + 50f + i * 64f), 18f, 7f, palette.Body * 0.7f);
                }

                break;
            case Scenery.Urban when platform.IsMoving:
                renderer.DrawLine(new Vector2(middle, left.Y), new Vector2(middle, -40f), palette.Climb * 0.8f, 3f);
                break;
            case Scenery.Urban:
                renderer.FillRect(left.X + 6f, left.Y + 6f, platform.Width - 12f, 900f, palette.Support);
                for (var i = 0; i < 40; i++)
                {
                    var x = left.X + 22f + i % 4 * 46f;
                    if (x + 18f < left.X + platform.Width - 14f)
                    {
                        var lit = Hash(index * 97 + i) % 3 == 0;
                        renderer.FillRect(x, left.Y + 34f + i / 4 * 46f, 18f, 24f, lit ? new Color(255, 214, 120) : palette.SkyTop * 0.7f);
                    }
                }

                break;
            default:
                renderer.FillRect(middle - 13f, left.Y, 26f, 900f, palette.Support);
                renderer.FillRect(middle - 13f, left.Y, 7f, 900f, palette.Body);
                break;
        }
    }

    /// <summary>The surface to stand on. The top edge is always bright: it is what players look for.</summary>
    private static void DrawPlatform(Renderer renderer, Vector2 left, Platform platform, Scenery scenery, SceneryPalette palette, int index, float? cracked)
    {
        var width = platform.Width;
        if (cracked is { } elapsed)
        {
            if (elapsed >= Performance.CrumbleSeconds)
            {
                DrawFallingPieces(renderer, left, platform, palette, elapsed - Performance.CrumbleSeconds);
                return;
            }

            // The trembling grows until the fall.
            var strength = 1f + 3f * elapsed / Performance.CrumbleSeconds;
            left += new Vector2(MathF.Sin(elapsed * 70f), MathF.Cos(elapsed * 57f)) * strength;
        }

        switch (scenery)
        {
            case Scenery.Water:
                renderer.FillRect(left.X, left.Y, width, 22f, palette.Body);
                renderer.FillEllipse(new Vector2(left.X + 4f, left.Y + 11f), 13f, 11f, palette.Body);
                renderer.FillEllipse(new Vector2(left.X + width - 4f, left.Y + 11f), 13f, 11f, palette.Body);
                renderer.FillRect(left.X, left.Y + 12f, width, 4f, Color.White * 0.7f);
                break;
            case Scenery.Urban:
                renderer.FillRect(left.X, left.Y, width, 16f, palette.Body);
                break;
            case Scenery.Rocky:
                renderer.FillRect(left.X, left.Y, width, 18f, palette.Body);
                break;
            default:
                renderer.FillRect(left.X, left.Y, width, 14f, palette.Body);
                for (var x = 14f; x < width - 6f; x += 26f)
                {
                    renderer.FillEllipse(new Vector2(left.X + x, left.Y + 12f), 18f, 9f + Hash(index * 31 + (int)x) % 5, palette.Climb);
                }

                break;
        }

        renderer.FillRect(left.X, left.Y, width, 5f, palette.Surface);

        if (platform.IsFragile)
        {
            DrawCracks(renderer, left, width, index, cracked ?? 0f);
        }

        if (platform.IsMoving)
        {
            // Chevrons tell a moving platform apart before it moves.
            renderer.FillRect(left.X + width / 2f - 16f, left.Y + 8f, 32f, 4f, new Color(255, 230, 120));
        }

        if (platform.Station is { } risk)
        {
            DrawStationSign(renderer, new Vector2(left.X + width - 34f, left.Y), risk);
        }
    }

    /// <summary>
    /// Fragile platforms are recognizable before the first step: a warm warning edge with gaps
    /// and dark cracks, which grow once somebody is on them.
    /// </summary>
    private static void DrawCracks(Renderer renderer, Vector2 left, float width, int index, float elapsed)
    {
        var growth = 0.45f + 0.55f * Math.Clamp(elapsed / Performance.CrumbleSeconds, 0f, 1f);
        for (var x = 0f; x < width - 6f; x += 22f)
        {
            renderer.FillRect(left.X + x, left.Y, MathF.Min(13f, width - x), 5f, new Color(255, 150, 70));
        }

        for (var i = 0; i < 5; i++)
        {
            var x = left.X + width * (i + 0.5f) / 5f;
            var lean = (Hash(index * 13 + i) % 20 - 10) * growth;
            var middle = new Vector2(x + lean, left.Y + 9f * growth);
            renderer.DrawLine(new Vector2(x, left.Y), middle, new Color(30, 20, 20), 3f);
            renderer.DrawLine(middle, new Vector2(x - lean * 0.5f, left.Y + 20f * growth), new Color(30, 20, 20), 2.5f);
        }
    }

    /// <summary>Four pieces that spin down and fade; a faint outline marks where the platform will return.</summary>
    private static void DrawFallingPieces(Renderer renderer, Vector2 left, Platform platform, SceneryPalette palette, float elapsed)
    {
        const int pieces = 4;
        var pieceWidth = platform.Width / pieces;
        var opacity = Math.Clamp(1f - elapsed / 0.9f, 0f, 1f);
        for (var i = 0; i < pieces; i++)
        {
            var center = left + new Vector2((i + 0.5f) * pieceWidth + (i - 1.5f) * 30f * elapsed, 8f + 700f * elapsed * elapsed + i % 2 * 40f * elapsed);
            renderer.FillRotatedRect(center, pieceWidth - 4f, 15f, palette.Body * opacity, (i % 2 == 0 ? 2.4f : -1.9f) * elapsed);
        }

        for (var x = 0f; x < platform.Width; x += 26f)
        {
            renderer.FillRect(left.X + x, left.Y, 12f, 2f, new Color(255, 150, 70) * 0.5f);
        }
    }

    /// <summary>Pebbles run a little ahead of each rock: a warning that belongs to the mountain, not to the display.</summary>
    private static void DrawPebbles(Renderer renderer, WorldCamera camera, Climbable climbable, float worldTime)
    {
        for (var i = 0; i < 5; i++)
        {
            if (climbable.RockAt(worldTime + 0.14f + i * 0.09f) is { } y)
            {
                var side = Hash(i + (int)climbable.X) % 34 - 17;
                renderer.FillCircle(camera.ToScreen(new Vector2(climbable.X + side, y)), 2.5f + i % 3, new Color(214, 190, 164));
            }
        }
    }

    /// <summary>Layers of mist that get thicker towards the bottom of the screen: there is no visible ground.</summary>
    private static void DrawAbyss(Renderer renderer, SceneryPalette palette, float time)
    {
        for (var layer = 0; layer < 5; layer++)
        {
            var y = 560f + layer * 42f;
            var color = palette.Mist * (0.16f + layer * 0.06f);
            for (var i = 0; i < 6; i++)
            {
                var x = Wrap(i * 270f + layer * 97f + time * (9f + layer * 7f) * (layer % 2 == 0 ? 1f : -1f), 1620f) - 170f;
                renderer.FillEllipse(new Vector2(x, y), 210f, 46f, color);
            }

            renderer.FillRect(-200f, y + 24f, renderer.Width + 400f, 400f, color * 0.6f);
        }
    }

    /// <summary>A soft band between two distant layers, which separates them and adds depth.</summary>
    private static void DrawMistBand(Renderer renderer, SceneryPalette palette, float y, float opacity)
    {
        for (var i = 0; i < 4; i++)
        {
            renderer.FillRect(-40f, y - 60f + i * 28f, renderer.Width + 80f, 500f, palette.Mist * (opacity * 0.3f));
        }
    }

    /// <summary>A flag with one, two or three irons: the risk is readable without words or colors.</summary>
    private static void DrawStationSign(Renderer renderer, Vector2 foot, StationRisk risk)
    {
        var color = RiskColor(risk);
        renderer.FillRect(foot.X - 2f, foot.Y - 104f, 4f, 104f, new Color(230, 230, 236));
        renderer.FillRect(foot.X - 88f, foot.Y - 104f, 88f, 32f, color);
        var count = (int)risk + 1;
        for (var i = 0; i < count; i++)
        {
            AthleteArt.DrawSmallIron(renderer, new Vector2(foot.X - 44f + (i - (count - 1) / 2f) * 26f, foot.Y - 80f));
        }
    }

    /// <summary>Color of a risk level.</summary>
    /// <param name="risk">The risk.</param>
    public static Color RiskColor(StationRisk risk) => risk switch
    {
        StationRisk.Safe => new Color(92, 186, 110),
        StationRisk.Risky => new Color(244, 176, 60),
        _ => new Color(226, 74, 74),
    };

    /// <summary>A rope, a ladder or a wall with holds.</summary>
    private static void DrawClimbable(Renderer renderer, WorldCamera camera, Climbable climbable, Scenery scenery, SceneryPalette palette)
    {
        var top = camera.ToScreen(new Vector2(climbable.X, climbable.Top));
        var bottom = camera.ToScreen(new Vector2(climbable.X, climbable.Bottom));

        if (climbable.IsRope)
        {
            renderer.DrawLine(top + new Vector2(0f, -700f), bottom, palette.Climb, 5f);
            for (var y = top.Y; y < bottom.Y; y += 36f)
            {
                renderer.FillCircle(new Vector2(top.X, y), 6f, Color.Lerp(palette.Climb, Color.White, 0.25f));
            }

            return;
        }

        if (scenery == Scenery.Rocky)
        {
            renderer.FillRect(top.X - 26f, top.Y, 52f, bottom.Y - top.Y, Color.Lerp(palette.Body, Color.Black, 0.15f));
            for (var y = top.Y + 14f; y < bottom.Y - 6f; y += 30f)
            {
                var side = Hash((int)(climbable.X + y - top.Y)) % 2 == 0 ? -11f : 11f;
                renderer.FillEllipse(new Vector2(top.X + side, y), 9f, 6f, palette.Climb);
            }

            return;
        }

        renderer.FillRect(top.X - 17f, top.Y, 5f, bottom.Y - top.Y, palette.Climb);
        renderer.FillRect(top.X + 12f, top.Y, 5f, bottom.Y - top.Y, palette.Climb);
        for (var y = top.Y + 12f; y < bottom.Y; y += 22f)
        {
            renderer.FillRect(top.X - 15f, y, 30f, 4f, palette.Climb);
        }
    }

    /// <summary>Positive remainder: keeps scrolling shapes inside a range.</summary>
    private static float Wrap(float value, float size) => ((value % size) + size) % size;
}
