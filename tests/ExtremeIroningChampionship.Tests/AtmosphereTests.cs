using System;
using System.Linq;
using ExtremeIroningChampionship.Audio;
using ExtremeIroningChampionship.Core;
using ExtremeIroningChampionship.Rendering;
using Xunit;

namespace ExtremeIroningChampionship.Tests;

public class AtmosphereTests
{
    public static TheoryData<Scenery> Sceneries() => new(Enum.GetValues<Scenery>());

    [Theory]
    [MemberData(nameof(Sceneries))]
    public void Ambient_loops_are_audible_safe_and_seamless(Scenery scenery)
    {
        var samples = AmbienceSynth.Render(scenery);

        Assert.Equal((int)(AmbienceSynth.SampleRate * AmbienceSynth.LoopSeconds), samples.Length);
        Assert.InRange(samples.Max(MathF.Abs), 0.3f, 0.6f);

        // The jump from the last sample to the first is no bigger than the jumps inside the loop.
        var largest = samples.Skip(1).Zip(samples, (next, previous) => MathF.Abs(next - previous)).Max();
        Assert.True(MathF.Abs(samples[0] - samples[^1]) <= largest);
    }

    [Fact]
    public void Lightning_is_a_single_soft_flash_with_long_pauses()
    {
        const int minutes = 5;
        var flashes = 0;
        var before = 0f;
        for (var i = 0; i < minutes * 60 * 60; i++)
        {
            var light = Atmosphere.LightningAt(Scenery.Water, i / 60f);
            Assert.InRange(light, 0f, 1f);
            flashes += light > 0f && before <= 0f ? 1 : 0;
            before = light;
        }

        // Far below three flashes per second, the usual limit for photosensitive people.
        Assert.InRange(flashes / (float)minutes, 1f, 15f);
        Assert.Equal(0f, Atmosphere.LightningAt(Scenery.Rocky, 3f));
    }

    [Fact]
    public void The_mouse_points_at_the_same_place_that_is_drawn()
    {
        // The panel is scaled: if the two conversions disagree, the iron runs away from the cursor.
        foreach (var point in new[] { new System.Numerics.Vector2(0f, 0f), new System.Numerics.Vector2(Cloth.Width, Cloth.Height), new System.Numerics.Vector2(123f, 321f) })
        {
            var back = IroningView.ScreenToCloth(IroningView.ClothToScreen(point));

            Assert.Equal(point.X, back.X, 2);
            Assert.Equal(point.Y, back.Y, 2);
        }

        var corner = IroningView.ClothToScreen(new System.Numerics.Vector2(Cloth.Width, Cloth.Height));
        Assert.InRange(corner.X, 0f, GameInfo.VirtualWidth);
        Assert.InRange(corner.Y, 0f, GameInfo.VirtualHeight);
    }
}
