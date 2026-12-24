using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework.Audio;
using ExtremeIroningChampionship.Settings;

namespace ExtremeIroningChampionship.Audio;

/// <summary>Every sound effect of the game.</summary>
public enum SoundCue
{
    /// <summary>A jump.</summary>
    Jump,

    /// <summary>Feet on a platform.</summary>
    Land,

    /// <summary>Hands on a wall or rope.</summary>
    Grab,

    /// <summary>A trick is completed.</summary>
    Trick,

    /// <summary>A trick ends on the floor, or the arms give up.</summary>
    Stumble,

    /// <summary>A rock hits the athlete.</summary>
    Rock,

    /// <summary>A fragile platform cracks.</summary>
    Crack,

    /// <summary>A fragile platform falls.</summary>
    Collapse,

    /// <summary>One beat of a tired heart.</summary>
    Heartbeat,

    /// <summary>Distant thunder.</summary>
    Thunder,

    /// <summary>A fall off the course.</summary>
    Fall,

    /// <summary>The board falls while being set up.</summary>
    Clang,

    /// <summary>The board is ready.</summary>
    StationReady,

    /// <summary>A puff of steam.</summary>
    Steam,

    /// <summary>Cloth burns.</summary>
    Burn,

    /// <summary>A jolt is coming.</summary>
    Warning,

    /// <summary>The station is shaken.</summary>
    Jolt,

    /// <summary>A pose is completed.</summary>
    Pose,

    /// <summary>A countdown beep (3, 2, 1).</summary>
    Countdown,

    /// <summary>The start signal.</summary>
    Go,

    /// <summary>A judge shows a score.</summary>
    ScoreCard,

    /// <summary>Qualified, a new record or a title.</summary>
    Victory,

    /// <summary>Not qualified.</summary>
    Defeat,

    /// <summary>Menu selection moved or value changed.</summary>
    MenuMove,

    /// <summary>Menu item activated.</summary>
    MenuConfirm,

    /// <summary>Going back, or a disabled item.</summary>
    MenuBack,
}

/// <summary>
/// Plays the synthesized sound effects. Master volume goes to MonoGame's global
/// <c>SoundEffect.MasterVolume</c> (shared with the music); the effects volume is applied per sound.
/// </summary>
public sealed class AudioService : IDisposable
{
    private readonly Dictionary<SoundCue, SoundEffect> _effects = new();
    private float _sfxVolume = 1f;

    /// <summary>Synthesizes every effect. On machines without audio, the service stays silent.</summary>
    public AudioService()
    {
        try
        {
            // A short rising sweep: up in pitch, up in the air.
            Add(SoundCue.Jump, ToneGenerator.Generate(380f, 620f, 0.09f, Waveform.Triangle, 0.28f));
            Add(SoundCue.Land, ToneGenerator.Generate(260f, 90f, 0.07f, Waveform.Noise, 0.22f));
            Add(SoundCue.Grab, ToneGenerator.Generate(900f, 500f, 0.05f, Waveform.Noise, 0.18f));
            Add(SoundCue.Trick, ToneGenerator.Generate(660f, 1320f, 0.16f, Waveform.Triangle, 0.3f));
            Add(SoundCue.Stumble, ToneGenerator.Generate(300f, 110f, 0.28f, Waveform.Square, 0.14f));
            Add(SoundCue.Rock, ToneGenerator.Generate(500f, 80f, 0.25f, Waveform.Noise, 0.42f));
            // The whistle of a cartoon fall.
            Add(SoundCue.Fall, ToneGenerator.Generate(1100f, 160f, 0.95f, Waveform.Triangle, 0.32f));
            Add(SoundCue.Crack, ToneGenerator.Generate(3200f, 500f, 0.13f, Waveform.Noise, 0.34f));
            Add(SoundCue.Collapse, ToneGenerator.Generate(420f, 60f, 0.55f, Waveform.Noise, 0.4f));
            // Low and very short: more a push on the chest than a note.
            Add(SoundCue.Heartbeat, ToneGenerator.Generate(75f, 42f, 0.13f, Waveform.Triangle, 0.75f));
            Add(SoundCue.Thunder, ToneGenerator.Generate(160f, 30f, 1.8f, Waveform.Noise, 0.3f));
            Add(SoundCue.Clang, ToneGenerator.Generate(1200f, 260f, 0.22f, Waveform.Square, 0.12f));
            Add(SoundCue.StationReady, ToneGenerator.Generate(523f, 1046f, 0.3f, Waveform.Triangle, 0.32f));
            // High noise rates hiss, exactly like steam.
            Add(SoundCue.Steam, ToneGenerator.Generate(9000f, 6000f, 0.22f, Waveform.Noise, 0.1f));
            Add(SoundCue.Burn, ToneGenerator.Generate(2600f, 700f, 0.3f, Waveform.Noise, 0.28f));
            Add(SoundCue.Warning, ToneGenerator.Generate(740f, 740f, 0.16f, Waveform.Square, 0.13f));
            Add(SoundCue.Jolt, ToneGenerator.Generate(220f, 50f, 0.4f, Waveform.Noise, 0.42f));
            Add(SoundCue.Pose, ToneGenerator.Generate(784f, 1175f, 0.2f, Waveform.Triangle, 0.3f));
            Add(SoundCue.Countdown, ToneGenerator.Generate(523f, 523f, 0.12f, Waveform.Triangle, 0.3f));
            Add(SoundCue.Go, ToneGenerator.Generate(784f, 784f, 0.3f, Waveform.Triangle, 0.35f));
            Add(SoundCue.ScoreCard, ToneGenerator.Generate(440f, 587f, 0.1f, Waveform.Triangle, 0.33f));
            Add(SoundCue.Victory, ToneGenerator.Generate(392f, 1175f, 0.6f));
            Add(SoundCue.Defeat, ToneGenerator.Generate(392f, 196f, 0.5f, Waveform.Triangle, 0.32f));
            Add(SoundCue.MenuMove, ToneGenerator.Generate(520f, 520f, 0.03f, Waveform.Triangle, 0.35f));
            Add(SoundCue.MenuConfirm, ToneGenerator.Generate(660f, 990f, 0.09f, Waveform.Triangle, 0.35f));
            Add(SoundCue.MenuBack, ToneGenerator.Generate(440f, 300f, 0.08f, Waveform.Triangle, 0.35f));
        }
        catch (Exception)
        {
            // No audio device (e.g. OpenAL missing): run silently instead of crashing.
            Dispose();
        }
    }

    /// <summary>Applies the volumes chosen in the options.</summary>
    /// <param name="settings">Current settings.</param>
    public void ApplySettings(GameSettings settings)
    {
        if (_effects.Count == 0)
        {
            return;
        }

        SoundEffect.MasterVolume = settings.MasterVolume / (float)GameSettings.MaxVolume;
        _sfxVolume = settings.SfxVolume / (float)GameSettings.MaxVolume;
    }

    /// <summary>Plays an effect.</summary>
    /// <param name="cue">Which effect.</param>
    /// <param name="pitch">-1 (one octave down) to 1 (one octave up).</param>
    /// <param name="pan">-1 (left speaker) to 1 (right speaker).</param>
    /// <param name="volume">Extra volume factor (0 to 1).</param>
    public void Play(SoundCue cue, float pitch = 0f, float pan = 0f, float volume = 1f)
    {
        if (_sfxVolume <= 0f || !_effects.TryGetValue(cue, out var effect))
        {
            return;
        }

        effect.Play(_sfxVolume * Math.Clamp(volume, 0f, 1f), Math.Clamp(pitch, -1f, 1f), Math.Clamp(pan, -1f, 1f));
    }

    /// <summary>Releases the sound buffers.</summary>
    public void Dispose()
    {
        foreach (var effect in _effects.Values)
        {
            effect.Dispose();
        }

        _effects.Clear();
    }

    /// <summary>Wraps PCM bytes into a MonoGame sound.</summary>
    private void Add(SoundCue cue, byte[] pcm) =>
        _effects[cue] = new SoundEffect(pcm, ToneGenerator.SampleRate, AudioChannels.Mono);
}
