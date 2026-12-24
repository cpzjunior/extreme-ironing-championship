using System;
using ExtremeIroningChampionship.Core;

namespace ExtremeIroningChampionship.Audio;

/// <summary>
/// Synthesizes the ambient loops. Wind, water and distant traffic are all the same thing, noise
/// through a low-pass filter; what changes is how open the filter is and how it moves.
/// Pure C#, so tests can check the result.
/// </summary>
public static class AmbienceSynth
{
    /// <summary>Samples per second. Ambient sound has no high notes, so half of the usual rate is enough.</summary>
    public const int SampleRate = 22050;

    /// <summary>Length of a loop: long enough for the ear not to notice the repetition.</summary>
    public const float LoopSeconds = 8f;

    /// <summary>The end of the loop overlaps its beginning for this long, which hides the seam.</summary>
    private const float SeamSeconds = 1f;

    /// <summary>Highest sample of every loop, so no place is louder than another.</summary>
    private const float Peak = 0.5f;

    /// <summary>Renders the loop of a scenery as samples from -1 to 1.</summary>
    /// <param name="scenery">The place.</param>
    public static float[] Render(Scenery scenery)
    {
        // Filter openings between 0 (closed) and 1, and the share of a low engine-like hum.
        var (closed, open, hum) = scenery switch
        {
            Scenery.Water => (0.1f, 0.3f, 0f),
            Scenery.Rocky => (0.015f, 0.1f, 0f),
            Scenery.Urban => (0.02f, 0.06f, 0.12f),
            _ => (0.02f, 0.07f, 0f),
        };

        var length = (int)(SampleRate * LoopSeconds);
        var seam = (int)(SampleRate * SeamSeconds);
        var raw = new float[length + seam];
        var noise = new Random(2024 + (int)scenery);
        var first = 0f;
        var second = 0f;
        for (var i = 0; i < raw.Length; i++)
        {
            // Whole numbers of cycles per loop: the gusts also repeat without a jump.
            var turn = i / (double)length * Math.Tau;
            var gust = 0.5f + 0.3f * (float)Math.Sin(turn * 2) + 0.2f * (float)Math.Sin(turn * 5 + 1);
            var opening = closed + (open - closed) * gust;

            // Two filters in a row sound rounder than one.
            first += (float)(noise.NextDouble() * 2 - 1 - first) * opening;
            second += (first - second) * opening;
            raw[i] = second * (0.5f + 0.5f * gust);
        }

        var samples = new float[length];
        var peak = 0f;
        for (var i = 0; i < length; i++)
        {
            samples[i] = raw[i];
            if (i < seam)
            {
                var fade = i / (float)seam;
                samples[i] = raw[i] * fade + raw[length + i] * (1f - fade);
            }

            peak = MathF.Max(peak, MathF.Abs(samples[i]));
        }

        for (var i = 0; i < length; i++)
        {
            // 55 Hz times 8 s is a whole number of cycles, so the hum also loops.
            var engine = hum * ToneGenerator.Oscillator(Waveform.Triangle, i * 55.0 / SampleRate % 1.0);
            samples[i] = samples[i] / peak * (Peak - hum) + engine;
        }

        return samples;
    }
}
