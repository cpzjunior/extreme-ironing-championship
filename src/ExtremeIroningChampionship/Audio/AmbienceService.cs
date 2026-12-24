using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework.Audio;
using ExtremeIroningChampionship.Core;
using ExtremeIroningChampionship.Settings;

namespace ExtremeIroningChampionship.Audio;

/// <summary>
/// Plays the sound of the place during an event: wind, water or the city, louder with the
/// danger. It follows the effects volume, because it is information as much as decoration.
/// </summary>
public sealed class AmbienceService : IDisposable
{
    /// <summary>Always below the effects: a warning must be heard over the storm.</summary>
    private const float Mix = 0.55f;

    /// <summary>Volume change per second.</summary>
    private const float FadeSpeed = 0.8f;

    private readonly Dictionary<Scenery, SoundEffect> _loops = new();
    private readonly Dictionary<Scenery, SoundEffectInstance> _instances = new();
    private Scenery? _scenery;
    private float _intensity;
    private float _volume;

    /// <summary>Synthesizes one loop per scenery. On machines without audio, the service stays silent.</summary>
    public AmbienceService()
    {
        try
        {
            foreach (var scenery in Enum.GetValues<Scenery>())
            {
                var loop = new SoundEffect(ToneGenerator.ToPcm16(AmbienceSynth.Render(scenery)), AmbienceSynth.SampleRate, AudioChannels.Mono);
                _loops[scenery] = loop;
                var instance = loop.CreateInstance();
                instance.IsLooped = true;
                instance.Volume = 0f;
                _instances[scenery] = instance;
            }
        }
        catch (Exception)
        {
            Dispose();
        }
    }

    /// <summary>Applies the effects volume chosen in the options (master volume is global).</summary>
    /// <param name="settings">Current settings.</param>
    public void ApplySettings(GameSettings settings) => _volume = settings.SfxVolume / (float)GameSettings.MaxVolume;

    /// <summary>Chooses what should be heard from now on.</summary>
    /// <param name="scenery">The place, or null for silence.</param>
    /// <param name="intensity">From 0 (calm) to 1 (terrifying).</param>
    public void Set(Scenery? scenery, float intensity = 0f)
    {
        _scenery = scenery;
        _intensity = Math.Clamp(intensity, 0f, 1f);
    }

    /// <summary>Advances the fades. Called once per frame.</summary>
    /// <param name="deltaSeconds">Frame duration.</param>
    public void Update(float deltaSeconds)
    {
        foreach (var (scenery, instance) in _instances)
        {
            var goal = scenery == _scenery ? _volume * Mix * (0.45f + 0.55f * _intensity) : 0f;
            var step = FadeSpeed * deltaSeconds;
            var volume = instance.Volume + Math.Clamp(goal - instance.Volume, -step, step);
            instance.Volume = Math.Clamp(volume, 0f, 1f);
            if (instance.Volume > 0f && instance.State != SoundState.Playing)
            {
                instance.Play();
            }
            else if (instance.Volume <= 0f && instance.State == SoundState.Playing)
            {
                instance.Stop();
            }
        }
    }

    /// <summary>Stops and releases the loops.</summary>
    public void Dispose()
    {
        foreach (var instance in _instances.Values)
        {
            instance.Dispose();
        }

        foreach (var loop in _loops.Values)
        {
            loop.Dispose();
        }

        _instances.Clear();
        _loops.Clear();
    }
}
