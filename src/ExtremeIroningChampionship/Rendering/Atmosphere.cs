using System;
using Microsoft.Xna.Framework;
using ExtremeIroningChampionship.Core;

namespace ExtremeIroningChampionship.Rendering;

/// <summary>
/// Weather, distant life and light: everything that makes a scenery feel dangerous without
/// changing a single rule. There is no list of particles. Every drop, leaf and bird is a
/// function of its index and the time, so nothing has to be created, updated or removed.
/// </summary>
public static class Atmosphere
{
    /// <summary>Seconds a jolt stays visible in the scenery.</summary>
    public const float JoltSeconds = 0.9f;

    private const float LightningPeriod = 7.5f;
    private const float LightningSeconds = 0.4f;

    /// <summary>
    /// Brightness of the lightning at a moment, from 0 to 1. It is a single soft flash that
    /// fades: fast repeated flashes can hurt people with photosensitive epilepsy.
    /// </summary>
    /// <param name="scenery">The scenery; only storms have lightning.</param>
    /// <param name="time">Animation clock.</param>
    public static float LightningAt(Scenery scenery, float time)
    {
        if (scenery != Scenery.Water)
        {
            return 0f;
        }

        var index = (int)(time / LightningPeriod);
        var elapsed = time - index * LightningPeriod - WorldArt.Hash(index) % 300 / 100f;
        return elapsed is < 0f or > LightningSeconds ? 0f : 1f - elapsed / LightningSeconds;
    }

    /// <summary>Life and weather far away, drawn between the background and the course.</summary>
    /// <param name="renderer">Where to draw.</param>
    /// <param name="scenery">Scenery to paint.</param>
    /// <param name="origin">World position of the top left corner of the screen.</param>
    /// <param name="time">Animation clock.</param>
    public static void DrawBehind(Renderer renderer, Scenery scenery, Vector2 origin, float time)
    {
        switch (scenery)
        {
            case Scenery.Water:
                DrawLightning(renderer, time);
                for (var i = 0; i < 9; i++)
                {
                    var x = Wrap(i * 190f + time * 14f - origin.X * 0.1f, 1700f) - 200f;
                    renderer.FillRotatedRect(new Vector2(x, 330f), 90f, 620f, new Color(120, 146, 164) * 0.1f, 0.22f);
                }

                break;
            case Scenery.Rocky:
                DrawBirds(renderer, 2, 21f, time, origin, 1.7f);
                break;
            case Scenery.Urban:
                DrawTraffic(renderer, origin, time);
                break;
            default:
                for (var i = 0; i < 6; i++)
                {
                    // Sun shafts between the trees.
                    var x = Wrap(i * 260f - origin.X * 0.12f, 1560f) - 140f;
                    var glow = 0.05f + 0.03f * MathF.Sin(time * 0.4f + i);
                    renderer.FillRotatedRect(new Vector2(x, 280f), 74f, 800f, new Color(255, 250, 200) * glow, 0.5f);
                }

                DrawBirds(renderer, 6, 16f, time, origin, 1f);
                break;
        }
    }

    /// <summary>Rain, snow and leaves in front of the course, thin enough to see every platform through them.</summary>
    /// <param name="renderer">Where to draw.</param>
    /// <param name="scenery">Scenery to paint.</param>
    /// <param name="origin">World position of the top left corner of the screen.</param>
    /// <param name="time">Animation clock.</param>
    /// <param name="wind">Wind from -1 to 1 (stronger when higher).</param>
    public static void DrawFront(Renderer renderer, Scenery scenery, Vector2 origin, float time, float wind)
    {
        switch (scenery)
        {
            case Scenery.Water:
                DrawRain(renderer, 90, origin, time, 0.25f + wind * 0.2f, new Color(200, 220, 235) * 0.32f);
                break;
            case Scenery.Urban:
                DrawRain(renderer, 60, origin, time, wind * 0.4f, new Color(190, 190, 230) * 0.26f);
                break;
            case Scenery.Rocky:
                for (var i = 0; i < 75; i++)
                {
                    var hash = WorldArt.Hash(i + 400);
                    var speed = 60f + hash % 70;
                    var x = Wrap(hash % 1400 + time * (90f + hash % 60) + 24f * MathF.Sin(time * 1.3f + i) - origin.X * 0.9f, 1400f) - 60f;
                    var y = Wrap(hash / 1400 % 800 + time * speed - origin.Y * 0.9f, 800f) - 40f;
                    renderer.FillCircle(new Vector2(x, y), 1.6f + hash % 3, Color.White * 0.6f);
                }

                break;
            default:
                for (var i = 0; i < 26; i++)
                {
                    var hash = WorldArt.Hash(i + 700);
                    var x = Wrap(hash % 1400 + time * (45f + hash % 50) + 40f * MathF.Sin(time + i) - origin.X * 0.9f, 1400f) - 60f;
                    var y = Wrap(hash / 1400 % 800 + time * (38f + hash % 40) - origin.Y * 0.9f, 800f) - 40f;
                    var color = i % 3 == 0 ? new Color(214, 150, 60) : new Color(110, 160, 70);
                    renderer.FillRotatedRect(new Vector2(x, y), 9f, 4f, color * 0.75f, time * (1f + hash % 3) + i);
                }

                break;
        }
    }

    /// <summary>
    /// Darkens the top and the bottom of the screen. The more danger, the tighter the view:
    /// tired arms and cracking floors are felt before they are read.
    /// </summary>
    /// <param name="renderer">Where to draw.</param>
    /// <param name="danger">From 0 to 1.</param>
    public static void DrawVignette(Renderer renderer, float danger)
    {
        var shade = Color.Black * (0.22f + 0.4f * danger);
        var height = 150 + (int)(90f * danger);
        renderer.FillVerticalGradient(new Rectangle(0, 0, renderer.Width, height), shade, Color.Transparent);
        renderer.FillVerticalGradient(new Rectangle(0, renderer.Height - height, renderer.Width, height), Color.Transparent, shade);
    }

    /// <summary>What shakes the station: a wave, a tremor or a gust that crosses the screen.</summary>
    /// <param name="renderer">Where to draw.</param>
    /// <param name="scenery">Scenery to paint.</param>
    /// <param name="elapsed">Seconds since the jolt.</param>
    public static void DrawJolt(Renderer renderer, Scenery scenery, float elapsed)
    {
        var progress = elapsed / JoltSeconds;
        if (progress is < 0f or >= 1f)
        {
            return;
        }

        switch (scenery)
        {
            case Scenery.Water:
            {
                // The wave rises and falls while it runs to the right.
                var crest = 690f - 330f * MathF.Sin(progress * MathF.PI);
                var x = -500f + progress * 2200f;
                renderer.FillEllipse(new Vector2(x, crest + 440f), 560f, 440f, new Color(36, 104, 138) * 0.8f);
                renderer.FillEllipse(new Vector2(x + 40f, crest + 460f), 500f, 420f, new Color(70, 146, 178) * 0.6f);
                for (var i = 0; i < 40; i++)
                {
                    var hash = WorldArt.Hash(i + 90);
                    var spray = new Vector2(x - 330f + hash % 660, crest + 60f - hash / 660 % 170 * MathF.Sin(progress * MathF.PI));
                    renderer.FillCircle(spray, 3f + hash % 7, Color.White * (0.75f * (1f - progress)));
                }

                break;
            }

            case Scenery.Rocky:
                for (var i = 0; i < 34; i++)
                {
                    var hash = WorldArt.Hash(i + 210);
                    var y = -60f + (progress * 1.5f - hash % 50 / 100f) * 900f;
                    var stone = new Vector2(hash / 50 % 1280, y);
                    renderer.FillCircle(stone, 3f + hash % 8, new Color(150, 128, 116) * 0.9f);
                }

                renderer.FillRect(0f, 0f, renderer.Width, renderer.Height, new Color(190, 170, 150) * (0.22f * (1f - progress)));
                break;
            default:
                for (var i = 0; i < 26; i++)
                {
                    var hash = WorldArt.Hash(i + 330);
                    var x = -500f + (progress * 1.6f - hash % 40 / 100f) * 2100f;
                    var y = 60f + hash / 40 % 600;
                    renderer.FillRect(x, y, 170f + hash % 160, 3f, Color.White * (0.4f * (1f - progress)));
                    if (scenery == Scenery.Forest)
                    {
                        renderer.FillRotatedRect(new Vector2(x + 60f, y + 20f), 13f, 6f, new Color(110, 160, 70), elapsed * 14f + i);
                    }
                }

                break;
        }
    }

    /// <summary>A flash over the sky and a bolt with a few corners.</summary>
    private static void DrawLightning(Renderer renderer, float time)
    {
        var light = LightningAt(Scenery.Water, time);
        if (light <= 0f)
        {
            return;
        }

        renderer.FillRect(0f, 0f, renderer.Width, renderer.Height, Color.White * (0.28f * light));
        var seed = (int)(time / LightningPeriod) + 50;
        var from = new Vector2(200f + WorldArt.Hash(seed) % 900, 40f);
        for (var i = 0; i < 7; i++)
        {
            var to = from + new Vector2(WorldArt.Hash(seed * 10 + i) % 90 - 45f, 46f);
            renderer.DrawLine(from, to, new Color(240, 246, 255) * light, 4f - i * 0.4f);
            from = to;
        }
    }

    /// <summary>A flock that crosses the sky every now and then.</summary>
    private static void DrawBirds(Renderer renderer, int count, float period, float time, Vector2 origin, float scale)
    {
        var flight = time % period / period;
        var row = 130f + WorldArt.Hash((int)(time / period)) % 170;
        for (var i = 0; i < count; i++)
        {
            var side = (i % 2 == 0 ? 1f : -1f) * (i + 1) / 2f;
            var body = new Vector2(-150f + flight * 1650f - MathF.Abs(side) * 34f * scale, row + side * 20f - origin.Y * 0.03f);
            var wing = MathF.Sin(time * (6f / scale) + i) * 7f * scale;
            var color = new Color(40, 44, 60) * 0.75f;
            renderer.DrawLine(body, body + new Vector2(-10f * scale, -wing), color, 2.5f * scale);
            renderer.DrawLine(body, body + new Vector2(10f * scale, -wing), color, 2.5f * scale);
        }
    }

    /// <summary>Headlights on the streets far below and red lights on the towers.</summary>
    private static void DrawTraffic(Renderer renderer, Vector2 origin, float time)
    {
        for (var i = 0; i < 44; i++)
        {
            var hash = WorldArt.Hash(i + 150);
            var forward = i % 2 == 0;
            var x = Wrap(hash % 1500 + time * (forward ? 70f : -55f) - origin.X * 0.3f, 1500f) - 100f;
            var y = 500f - origin.Y * 0.2f + (forward ? 0f : 12f) + i % 3 * 26f;
            renderer.FillEllipse(new Vector2(x, y), 5f, 2f, (forward ? new Color(255, 240, 190) : new Color(255, 80, 70)) * 0.85f);
        }

        for (var i = 0; i < 6; i++)
        {
            var blink = MathF.Max(0f, MathF.Sin(time * 2.2f + i * 1.7f));
            renderer.FillCircle(new Vector2(Wrap(i * 250f - origin.X * 0.15f, 1500f) - 100f, 250f + i % 3 * 26f - origin.Y * 0.1f), 5f, new Color(255, 60, 60) * blink);
        }
    }

    /// <summary>Slanted lines that repeat over the screen.</summary>
    private static void DrawRain(Renderer renderer, int count, Vector2 origin, float time, float slant, Color color)
    {
        for (var i = 0; i < count; i++)
        {
            var hash = WorldArt.Hash(i + 1200);
            var speed = 820f + hash % 300;
            var y = Wrap(hash / 1400 % 860 + time * speed - origin.Y, 860f) - 70f;
            var x = Wrap(hash % 1500 + y * slant - origin.X, 1500f) - 110f;
            renderer.DrawLine(new Vector2(x, y), new Vector2(x + 26f * slant, y + 26f), color, 1.8f);
        }
    }

    /// <summary>Positive remainder: keeps scrolling shapes inside a range.</summary>
    private static float Wrap(float value, float size) => ((value % size) + size) % size;
}
