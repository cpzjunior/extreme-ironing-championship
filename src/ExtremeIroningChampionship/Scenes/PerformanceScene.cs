using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;
using ExtremeIroningChampionship.Audio;
using ExtremeIroningChampionship.Core;
using ExtremeIroningChampionship.Core.Controllers;
using ExtremeIroningChampionship.Core.Events;
using ExtremeIroningChampionship.Input;
using ExtremeIroningChampionship.Rendering;
using ExtremeIroningChampionship.Settings;
using ExtremeIroningChampionship.UI;

namespace ExtremeIroningChampionship.Scenes;

/// <summary>
/// Hosts one <see cref="Performance"/>: feeds it commands, listens to its events for sound and
/// messages, and draws it. The rules live in Core, not here.
/// </summary>
public sealed class PerformanceScene : Scene
{
    private const float MaxDeltaSeconds = 1f / 30f;
    private const float OverSeconds = 2f;
    private const float RunSpeedForDust = 200f;

    /// <summary>Closer than this to an edge, a still athlete starts waving the arms.</summary>
    private const float TeeterDistance = 13f;

    /// <summary>Stamina below which the heart is heard.</summary>
    private const float TiredStamina = 0.45f;

    private const float BlackoutSeconds = 0.5f;

    private readonly PerformanceSetup _setup;
    private readonly EventBus _events = new();
    private readonly Performance _performance;
    private readonly WorldCamera _camera = new();
    private readonly PerformanceHud _hud;
    private readonly Menu _pauseMenu;
    private readonly List<IDisposable> _subscriptions = new();
    private readonly List<Dust> _dust = new();
    private readonly Random _effects = new();

    private IAthleteController _player = null!;
    private CpuController? _autopilot;
    private bool _paused;
    private float _time;
    private float _shake;
    private float _steamSound;
    private float _overElapsed;
    private float _dustDelay;
    private int _lastBeep;
    private int _heartBeats;
    private float _heartDelay;
    private float _joltElapsed = Atmosphere.JoltSeconds;
    private float _blackout;
    private bool _wasLightning;

    /// <summary>A puff that grows and fades.</summary>
    private sealed class Dust
    {
        public Vector2 Position;
        public Vector2 Velocity;
        public float Age;
        public Color Color;
    }

    /// <summary>Creates the event described by the setup.</summary>
    /// <param name="services">Shared game services.</param>
    /// <param name="setup">Rules, seed and what comes afterwards.</param>
    public PerformanceScene(GameServices services, PerformanceSetup setup)
        : base(services)
    {
        _setup = setup;
        _performance = new Performance(setup.Rules, setup.Seed, _events);
        _hud = new PerformanceHud(services);
        _pauseMenu = new Menu { Top = 320f, OnBack = Resume }
            .Add(new ButtonItem(() => Text.Get("pause.resume"), Resume))
            .Add(new ButtonItem(() => Text.Get("menu.options"), () => Services.Scenes.Switch(new OptionsScene(Services, this))))
            .Add(new ButtonItem(() => Text.Get("pause.quit"), () => Services.Scenes.Switch(_setup.Quit())));
    }

    /// <inheritdoc />
    public override bool PlaysMenuMusic => _paused;

    /// <summary>Middle of the screen, where station messages appear.</summary>
    private static Vector2 StationMessage => new(330f, 250f);

    /// <summary>Where the point next to the athlete is during the ironing.</summary>
    private static Vector2 PoseMessage => new(300f, 236f);

    /// <inheritdoc />
    public override void Enter()
    {
        // Read again on every entry: the player may have changed the controls in pause → options.
        _player = AthleteControllerFactory.Create(Services.Settings.Control, Input);

        On<EventStarted>(_ => Services.Audio.Play(SoundCue.Go));
        On<Jumped>(jump =>
        {
            Services.Audio.Play(SoundCue.Jump, pitch: 0.1f - 0.2f * _effects.NextSingle());
            Puff(jump.Position, 3);
        });
        On<Landed>(land =>
        {
            Services.Audio.Play(SoundCue.Land, volume: Math.Clamp(land.Speed / 700f, 0.2f, 1f));
            Puff(land.Position, 4);
        });
        On<Grabbed>(_ => Services.Audio.Play(SoundCue.Grab));
        On<Exhausted>(tired => Announce(SoundCue.Stumble, Text.Get("say.exhausted"), AboveAthlete(tired.Position), good: false));
        On<TrickLanded>(trick =>
        {
            var position = AboveAthlete(trick.Position);
            Announce(SoundCue.Trick, $"{Text.Get($"trick.{trick.Kind}")} {Points(trick.Points)}", position, good: true);
            if (trick.IsNew)
            {
                AnnounceCreativity(TechniqueIcons.IndexOf(trick.Kind), position);
            }
        });
        On<Stumbled>(stumble => Announce(SoundCue.Stumble, Text.Get("say.stumble"), AboveAthlete(stumble.Position), good: false));
        On<HitByRock>(rock =>
        {
            Announce(SoundCue.Rock, Text.Get("say.rock"), AboveAthlete(rock.Position), good: false);
            Shake(7f);
        });
        On<PlatformCracked>(_ => Services.Audio.Play(SoundCue.Crack, pitch: 0.2f - 0.4f * _effects.NextSingle()));
        On<PlatformBroke>(broken =>
        {
            Services.Audio.Play(SoundCue.Collapse);
            Puff(_performance.Course.Platforms[broken.Index].CenterAt(_performance.WorldTime), 9);
            Shake(4f);
        });
        On<Plummeting>(_ => Services.Audio.Play(SoundCue.Fall));
        On<Fell>(fall =>
        {
            _blackout = BlackoutSeconds;
            Announce(SoundCue.Stumble, Text.Format("say.fall", (int)fall.PenaltySeconds), new Vector2(640f, 300f), good: false);
            Shake(9f);
        });
        On<SetupStarted>(_ => Services.Audio.Play(SoundCue.MenuConfirm));
        On<BoardFell>(_ =>
        {
            Announce(SoundCue.Clang, Text.Get("say.boardFell"), StationMessage, good: false);
            Shake(5f);
        });
        On<IroningStarted>(start => Announce(SoundCue.StationReady, Text.Format("say.stationReady", (int)MathF.Round(start.Stability * 100f)), StationMessage, good: true));
        On<ClothBurned>(_ => Announce(SoundCue.Burn, Text.Get("say.burn"), IronMessage(), good: false));
        On<JoltAnnounced>(_ => Services.Audio.Play(SoundCue.Warning));
        On<Jolted>(jolt =>
        {
            _joltElapsed = 0f;
            Announce(SoundCue.Jolt, jolt.Dodged ? $"{Text.Get("say.dodged")} {Points(StyleJudge.DodgePoints)}" : Text.Get("say.slipped"), StationMessage, jolt.Dodged);
            Shake(12f);
        });
        On<PoseHeld>(pose =>
        {
            Announce(SoundCue.Pose, $"{Text.Get($"pose.{pose.Kind}")} {Points(pose.Points)}", PoseMessage, good: true);
            if (pose.IsNew)
            {
                AnnounceCreativity(TechniqueIcons.IndexOf(pose.Kind), PoseMessage);
            }
        });
        On<PerformanceOver>(_ => Services.Audio.Play(SoundCue.StationReady));
    }

    /// <inheritdoc />
    public override void Exit()
    {
        foreach (var subscription in _subscriptions)
        {
            subscription.Dispose();
        }

        _subscriptions.Clear();
        Services.Ambience.Set(null);
        Services.SetMouseVisible(true);
    }

    /// <inheritdoc />
    public override void Update(float deltaSeconds)
    {
        var dt = MathF.Min(deltaSeconds, MaxDeltaSeconds);
        var mouseIrons = _performance.Phase == PerformancePhase.Ironing && Services.Settings.Control == ControlScheme.Mouse;
        Services.SetMouseVisible(_paused || mouseIrons);
        if (_paused)
        {
            Services.Ambience.Set(null);
            _pauseMenu.Update(Input, Services.Audio);
            return;
        }

        if (Input.Pause || Input.Touches.Any(touch => touch.Started && TouchLayout.IsOnPause(touch.Position)))
        {
            Pause();
            if (_paused)
            {
                return;
            }
        }

        if (GameInfo.IsDebugBuild)
        {
            UpdateDebugKeys();
        }

        _time += dt;
        BeepCountdown();

        IAthleteController controller = _autopilot is null ? _player : _autopilot;
        _performance.Step(controller.GetCommand(_performance, dt), dt);

        var athlete = _performance.Athlete;
        var atStation = _performance.Phase is PerformancePhase.Setup or PerformancePhase.Ironing
            || (_performance.Phase == PerformancePhase.Over && _performance.Station is not null);
        _camera.Follow(athlete.Position, athlete.Facing, atStation, _performance.IsPlummeting, dt);
        _camera.Roll = Services.Settings.VisualEffects && atStation ? StationSway() : 0f;
        _joltElapsed += dt;
        _blackout = MathF.Max(0f, _blackout - dt);
        UpdateDangerSounds(dt);
        _shake *= MathF.Exp(-6f * dt);
        _camera.Shake = Services.Settings.VisualEffects ? new Vector2(MathF.Sin(_time * 61f), MathF.Cos(_time * 47f)) * _shake : Vector2.Zero;
        _hud.Update(dt);
        UpdateDust(dt);
        UpdateSteamSound(dt);

        if (_performance.Phase == PerformancePhase.Over)
        {
            _overElapsed += dt;
            if (_overElapsed >= OverSeconds)
            {
                Services.Scenes.Switch(_setup.Next(_performance.Result!));
                _overElapsed = float.MinValue; // The switch happens on the next frame: never ask twice.
            }
        }
    }

    /// <inheritdoc />
    public override void Draw(Renderer renderer)
    {
        var scenery = _setup.Rules.Scenery;
        var effects = Services.Settings.VisualEffects;
        var center = new Vector3(renderer.Width / 2f, renderer.Height / 2f, 0f);

        // The horizon tilts half as much as the station. The extra 8% hides the empty corners.
        renderer.PushTransform(
            Matrix.CreateTranslation(-center) * Matrix.CreateRotationZ(_camera.Roll * 0.5f)
            * Matrix.CreateScale(1.08f, 1.08f, 1f) * Matrix.CreateTranslation(center));
        WorldArt.DrawBackground(renderer, scenery, _camera.Origin, _time);
        if (effects)
        {
            Atmosphere.DrawBehind(renderer, scenery, _camera.Origin, _time);
        }

        renderer.PopTransform();

        renderer.PushTransform(_camera.Transform);
        WorldArt.DrawCourse(renderer, _camera, scenery, _performance);
        foreach (var dust in _dust)
        {
            renderer.FillCircle(_camera.ToScreen(dust.Position), 4f + dust.Age * 16f, dust.Color * (0.5f * (1f - dust.Age / DustSeconds)));
        }

        DrawAthlete(renderer);
        renderer.PopTransform();

        if (effects)
        {
            var wind = Weather.WindAt(_performance.WorldTime, 1f) * Weather.HeightFactor(_performance.Athlete.Position.Y);
            Atmosphere.DrawFront(renderer, scenery, _camera.Origin, _time, _setup.Rules.Wind > 0f ? wind : 0.3f);
            Atmosphere.DrawJolt(renderer, scenery, _joltElapsed);
        }

        Atmosphere.DrawVignette(renderer, Danger());

        if (_performance.Station is { } station)
        {
            renderer.PushTransform(IroningView.Transform(_camera.Shake, _camera.Roll));
            IroningView.DrawCloth(renderer, station, _setup.Rules.Garment);
            if (_performance.Phase == PerformancePhase.Ironing)
            {
                IroningView.DrawIron(renderer, station, _time);
            }

            renderer.PopTransform();
        }

        DrawDarkness(renderer);

        var fingers = Input.UsingTouch ? (_player as TouchAthleteController)?.Fingers : null;
        _hud.Draw(renderer, _performance, _camera, _setup.Caption, fingers, _paused);

        if (_performance.Phase == PerformancePhase.Over)
        {
            renderer.FillRect(0f, 296f, renderer.Width, 96f, renderer.Theme.Panel * 0.9f);
            ScreenDrawing.DrawShadowedText(renderer, renderer.TitleFont, Text.Get(_performance.Result!.Station is null ? "hud.timeUp" : "hud.done"), new Vector2(640f, 308f), renderer.Theme.Accent, 0.9f);
        }

        if (GameInfo.IsDebugBuild)
        {
            renderer.DrawText(renderer.UiFont, Text.Get("debug.hint"), new Vector2(10f, 634f), renderer.Theme.TextDim, TextAlign.Left, 0.42f);
        }

        if (_paused)
        {
            ScreenDrawing.Dim(renderer);
            ScreenDrawing.DrawTitle(renderer, Text.Get("pause.title"), 200f);
            _pauseMenu.Draw(renderer);
        }
    }

    /// <summary>
    /// How close to disaster the athlete is, from 0 to 1: tired arms, a floor about to fall, or
    /// the abyss itself. It drives the vignette and the ambient sound.
    /// </summary>
    private float Danger()
    {
        var athlete = _performance.Athlete;
        if (_performance.IsPlummeting)
        {
            return 1f;
        }

        var tired = athlete.Climbing is null ? 0f : 1f - MathF.Min(1f, athlete.Stamina / TiredStamina);
        var cracking = athlete.StandingOn is { } index && _performance.CrackedFor(index) is { } elapsed
            ? 0.3f + 0.6f * elapsed / Performance.CrumbleSeconds
            : 0f;
        return Math.Clamp(MathF.Max(tired, cracking), 0f, 1f);
    }

    /// <summary>
    /// Sway of the station: the same shaking that moves the iron, made visible. Slow and small,
    /// at most about two degrees, so it unsettles without making anybody sick.
    /// </summary>
    private float StationSway()
    {
        var risk = 0.6f + 0.2f * (int)(_performance.StationHere ?? StationRisk.Safe);
        var kick = _joltElapsed < Atmosphere.JoltSeconds
            ? 0.02f * MathF.Sin(_joltElapsed * 16f) * (1f - _joltElapsed / Atmosphere.JoltSeconds)
            : 0f;
        return MathF.Min(0.02f, 0.022f * _setup.Rules.Wobble * risk) * MathF.Sin(_time * 1.3f) + kick;
    }

    /// <summary>Ambient sound, thunder and the heart of a tired climber.</summary>
    private void UpdateDangerSounds(float dt)
    {
        var athlete = _performance.Athlete;
        var height = Weather.HeightFactor(athlete.Position.Y) * 2f - 2f;
        Services.Ambience.Set(_setup.Rules.Scenery, 0.25f + 0.35f * height + 0.4f * Danger());

        var isLightning = Atmosphere.LightningAt(_setup.Rules.Scenery, _time) > 0f;
        if (isLightning && !_wasLightning)
        {
            Services.Audio.Play(SoundCue.Thunder, volume: 0.8f);
        }

        _wasLightning = isLightning;

        _heartDelay -= dt;
        if (athlete.Climbing is null || athlete.Stamina > TiredStamina || _heartDelay > 0f)
        {
            return;
        }

        // "Lub-dub": a short pause after the first beat, a long one after the second, and
        // everything gets faster as the arms give up.
        _heartBeats++;
        var rush = 0.5f + 0.5f * athlete.Stamina / TiredStamina;
        _heartDelay = _heartBeats % 2 == 1 ? 0.16f : 0.5f * rush;
        Services.Audio.Play(SoundCue.Heartbeat, pitch: _heartBeats % 2 == 1 ? 0f : -0.2f);
    }

    /// <summary>True if the athlete stands still with the toes over the edge.</summary>
    private bool IsTeetering()
    {
        var athlete = _performance.Athlete;
        if (athlete.StandingOn is not { } index || MathF.Abs(athlete.Velocity.X) > 25f)
        {
            return false;
        }

        var platform = _performance.Course.Platforms[index];
        var left = platform.LeftAt(_performance.WorldTime).X;
        return MathF.Min(athlete.Position.X - left, left + platform.Width - athlete.Position.X) < TeeterDistance;
    }

    private const float DustSeconds = 0.45f;

    /// <summary>Subscribes and remembers the subscription, to undo it on exit.</summary>
    private void On<TEvent>(Action<TEvent> handler) => _subscriptions.Add(_events.Subscribe(handler));

    /// <summary>Plays a sound and shows a message, green or red.</summary>
    private void Announce(SoundCue cue, string text, Vector2 position, bool good)
    {
        Services.Audio.Play(cue);
        var theme = Services.Renderer.Theme;
        _hud.Say(text, position, good ? theme.Good : theme.Bad);
    }

    /// <summary>A second line, in another color, the first time a technique is shown.</summary>
    private void AnnounceCreativity(int icon, Vector2 position)
    {
        _hud.Celebrate(icon);
        _hud.Say(
            Text.Format("say.creativity", Points(StyleJudge.TechniquePoints)),
            position + new Vector2(0f, 32f),
            Services.Renderer.Theme.Accent);
    }

    /// <summary>Points with a plus sign.</summary>
    private string Points(float points) => $"+{ChampionshipScene.FormatScore(points, Text.Culture)}";

    /// <summary>Screen position above a point of the world, kept inside the screen.</summary>
    private Vector2 AboveAthlete(Vector2 world)
    {
        var screen = (Vector2)_camera.ToFinalScreen(world) - new Vector2(0f, 110f);
        return new Vector2(Math.Clamp(screen.X, 160f, 1120f), Math.Clamp(screen.Y, 150f, 600f));
    }

    /// <summary>Screen position above the iron.</summary>
    private Vector2 IronMessage()
    {
        var iron = IroningView.ClothToScreen(_performance.Station!.Iron);
        return new Vector2(Math.Clamp(iron.X, 160f, 1120f), iron.Y - 60f);
    }

    /// <summary>Starts or strengthens the screen shake.</summary>
    private void Shake(float strength) => _shake = MathF.Max(_shake, strength);

    /// <summary>Adds dust at the feet.</summary>
    private void Puff(Vector2 position, int count)
    {
        for (var i = 0; i < count; i++)
        {
            _dust.Add(new Dust
            {
                Position = position,
                Velocity = new Vector2((_effects.NextSingle() - 0.5f) * 120f, -30f * _effects.NextSingle()),
                Color = Color.White,
            });
        }
    }

    /// <summary>Moves the dust; running leaves a small trail.</summary>
    private void UpdateDust(float dt)
    {
        var athlete = _performance.Athlete;
        _dustDelay -= dt;
        if (_dustDelay <= 0f && athlete.IsOnGround && MathF.Abs(athlete.Velocity.X) > RunSpeedForDust && _performance.Phase == PerformancePhase.Approach)
        {
            _dustDelay = 0.14f;
            Puff(athlete.Position, 1);
        }

        foreach (var dust in _dust)
        {
            dust.Age += dt;
            dust.Position += dust.Velocity * dt;
        }

        _dust.RemoveAll(dust => dust.Age >= DustSeconds);
    }

    /// <summary>Steam hisses in short puffs while it comes out.</summary>
    private void UpdateSteamSound(float dt)
    {
        _steamSound -= dt;
        if (_performance.Station is { IsSteaming: true } && _performance.Phase == PerformancePhase.Ironing && _steamSound <= 0f)
        {
            _steamSound = 0.18f;
            Services.Audio.Play(SoundCue.Steam);
        }
    }

    /// <summary>One beep per number of the countdown.</summary>
    private void BeepCountdown()
    {
        var number = (int)MathF.Ceiling(_performance.CountdownLeft);
        if (_performance.Phase == PerformancePhase.Countdown && number != _lastBeep)
        {
            _lastBeep = number;
            Services.Audio.Play(SoundCue.Countdown);
        }
    }

    /// <summary>F8 autopilot, F9 win, F10 lose.</summary>
    private void UpdateDebugKeys()
    {
        if (Input.DebugAutopilot)
        {
            _autopilot = _autopilot is null ? new CpuController(CpuProfile.FromSkill(0.9f), new Random()) : null;
        }

        if (Input.DebugForceWin || Input.DebugForceLoss)
        {
            _performance.ForceResult(Input.DebugForceWin);
        }
    }

    /// <summary>The light goes away at the bottom of the abyss and comes back on the last platform.</summary>
    private void DrawDarkness(Renderer renderer)
    {
        var amount = _blackout / BlackoutSeconds;
        if (_performance.IsPlummeting)
        {
            const float range = Performance.FallDistance - Performance.PlummetDistance;
            var last = _performance.Course.Platforms[_performance.LastSafePlatform].LeftAt(_performance.WorldTime).Y;
            var depth = (_performance.Athlete.Position.Y - last - Performance.PlummetDistance) / range;
            amount = MathF.Max(amount, depth * depth);
        }

        if (amount > 0f)
        {
            ScreenDrawing.Dim(renderer, Math.Clamp(amount, 0f, 1f));
        }
    }

    /// <summary>The athlete in the world.</summary>
    private void DrawAthlete(Renderer renderer)
    {
        var athlete = _performance.Athlete;
        var feet = _camera.ToScreen(athlete.Position);
        var pose = _performance.Phase switch
        {
            PerformancePhase.Setup => AthletePose.Setup,
            PerformancePhase.Ironing => AthletePose.Iron,
            PerformancePhase.Over when _performance.Station is not null => AthletePose.Cheer,
            _ => _performance.IsPlummeting ? AthletePose.Plummet
                : athlete.Dazed > 0f ? AthletePose.Dazed
                : athlete.Climbing is not null ? AthletePose.Climb
                : IsTeetering() ? AthletePose.Teeter
                : athlete.IsOnGround ? AthletePose.Ground
                : AthletePose.Air,
        };

        if (pose is AthletePose.Iron or AthletePose.Setup or AthletePose.Cheer)
        {
            AthleteArt.DrawStandingBoard(renderer, feet + new Vector2(34f, 0f), (_performance.Phase == PerformancePhase.Setup ? _performance.Setup!.Tilt : 0f) * 0.6f);
        }

        // A climber who waits should not wave the arms.
        var climbTime = athlete.Climbing is null ? _time : -athlete.Position.Y / 16f;
        var look = new AthleteLook(
            pose,
            athlete.Facing,
            athlete.Velocity.X,
            climbTime,
            athlete.Trick,
            athlete.TrickElapsed / Performance.TrickSeconds,
            _performance.Station?.Pose);
        AthleteArt.Draw(renderer, feet, look);
        if (_performance.Phase == PerformancePhase.Ironing && _performance.Station is { } station)
        {
            var sole = new Vector2(26f + MathF.Sin(_time * 5f) * 10f, station.IsPressed ? -30f : -40f);
            AthleteArt.DrawSmallIron(renderer, feet + sole, 0.8f);
        }
    }

    /// <summary>Opens the pause menu, unless the event is over or already paused.</summary>
    public void Pause()
    {
        if (_paused || _performance.Phase == PerformancePhase.Over)
        {
            return;
        }

        _paused = true;
        _pauseMenu.Select(0);
    }

    /// <summary>Closes the pause menu.</summary>
    private void Resume() => _paused = false;
}
