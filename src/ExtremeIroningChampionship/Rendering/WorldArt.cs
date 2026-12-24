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
        renderer.FillCircle(new Vector2(1010f, 130f), 48f, Color.White * 0.55f);

        for (var i = 0; i < 7; i++)
        {
            var x = Wrap(i * 250f + time * (6f + i) - origin.X * 0.05f, 1700f) - 200f;
            var y = 70f + Hash(i) % 170;
            renderer.FillEllipse(new Vector2(x, y), 74f, 18f, Color.White * 0.35f);
            renderer.FillEllipse(new Vector2(x + 34f, y - 11f), 42f, 18f, Color.White * 0.35f);
        }

        // Layers rise a little when the athlete climbs, which gives a sense of height.
        DrawLayer(renderer, scenery, palette.Far, origin.X * 0.15f, 520f - origin.Y * 0.06f, 230f, 0.75f, 11);
        DrawLayer(renderer, scenery, palette.Near, origin.X * 0.35f, 650f - origin.Y * 0.14f, 190f, 1f, 57);

        if (scenery == Scenery.Water)
        {
            var sea = Math.Clamp(560f - origin.Y * 0.14f, 330f, 1200f);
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
    /// <param name="course">The course.</param>
    /// <param name="scenery">Scenery to paint.</param>
    /// <param name="worldTime">Time of the event, which moves platforms and rocks.</param>
    public static void DrawCourse(Renderer renderer, WorldCamera camera, Course course, Scenery scenery, float worldTime)
    {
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
                DrawPlatform(renderer, camera.ToScreen(left), platform, scenery, palette, i);
            }
        }

        foreach (var climbable in course.Climbables)
        {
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
    private static void DrawLayer(Renderer renderer, Scenery scenery, Color color, float scroll, float baseline, float height, float density, int seed)
    {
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
    private static void DrawPlatform(Renderer renderer, Vector2 left, Platform platform, Scenery scenery, SceneryPalette palette, int index)
    {
        var width = platform.Width;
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
