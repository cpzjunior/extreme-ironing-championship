using System;
using System.Collections.Generic;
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
    private static Vector2 StationMessage => new(640f, 330f);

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
        On<TrickLanded>(trick => Announce(SoundCue.Trick, $"{Text.Get($"trick.{trick.Kind}")} {Points(trick.Points)}", AboveAthlete(trick.Position), good: true));
        On<Stumbled>(stumble => Announce(SoundCue.Stumble, Text.Get("say.stumble"), AboveAthlete(stumble.Position), good: false));
        On<HitByRock>(rock =>
        {
            Announce(SoundCue.Rock, Text.Get("say.rock"), AboveAthlete(rock.Position), good: false);
            Shake(7f);
        });
        On<Fell>(fall => Announce(SoundCue.Fall, Text.Format("say.fall", (int)fall.PenaltySeconds), new Vector2(640f, 300f), good: false));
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
            Announce(SoundCue.Jolt, jolt.Dodged ? $"{Text.Get("say.dodged")} {Points(StyleJudge.DodgePoints)}" : Text.Get("say.slipped"), StationMessage, jolt.Dodged);
            Shake(12f);
        });
        On<PoseHeld>(pose => Announce(SoundCue.Pose, $"{Text.Get($"pose.{pose.Kind}")} {Points(pose.Points)}", new Vector2(1130f, 230f), good: true));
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
            _pauseMenu.Update(Input, Services.Audio);
            return;
        }

        if (Input.Pause && _performance.Phase != PerformancePhase.Over)
        {
            _paused = true;
            _pauseMenu.Select(0);
            return;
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
        _camera.Follow(athlete.Position, athlete.Facing, dt);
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
        WorldArt.DrawBackground(renderer, scenery, _camera.Origin, _time);
        WorldArt.DrawCourse(renderer, _camera, _performance.Course, scenery, _performance.WorldTime);
        foreach (var dust in _dust)
        {
            renderer.FillCircle(_camera.ToScreen(dust.Position), 4f + dust.Age * 16f, dust.Color * (0.5f * (1f - dust.Age / DustSeconds)));
        }

        DrawAthlete(renderer);

        if (_performance.Station is { } station)
        {
            var offset = _camera.Shake;
            ScreenDrawing.Dim(renderer, 0.25f);
            IroningView.DrawCloth(renderer, station, _setup.Rules.Garment, offset);
            if (_performance.Phase == PerformancePhase.Ironing)
            {
                IroningView.DrawIron(renderer, station, offset, _time);
                DrawPortrait(renderer, station);
            }
        }

        _hud.Draw(renderer, _performance, _camera, _setup.Caption);

        if (_performance.Phase == PerformancePhase.Over)
        {
            renderer.FillRect(0f, 296f, renderer.Width, 96f, renderer.Theme.Panel * 0.9f);
            ScreenDrawing.DrawShadowedText(renderer, renderer.TitleFont, Text.Get(_performance.Result!.Station is null ? "hud.timeUp" : "hud.done"), new Vector2(640f, 308f), renderer.Theme.Accent, 0.9f);
        }

        if (GameInfo.IsDebugBuild)
        {
            renderer.DrawText(renderer.UiFont, Text.Get("debug.hint"), new Vector2(10f, 662f), renderer.Theme.TextDim, TextAlign.Left, 0.42f);
        }

        if (_paused)
        {
            ScreenDrawing.Dim(renderer);
            ScreenDrawing.DrawTitle(renderer, Text.Get("pause.title"), 200f);
            _pauseMenu.Draw(renderer);
        }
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

    /// <summary>Points with a plus sign.</summary>
    private string Points(float points) => $"+{ChampionshipScene.FormatScore(points, Text.Culture)}";

    /// <summary>Screen position above a point of the world, kept inside the screen.</summary>
    private Vector2 AboveAthlete(Vector2 world)
    {
        var screen = _camera.ToScreen(world) - new Vector2(0f, 110f);
        return new Vector2(Math.Clamp(screen.X, 160f, 1120f), Math.Clamp(screen.Y, 150f, 600f));
    }

    /// <summary>Screen position above the iron.</summary>
    private Vector2 IronMessage()
    {
        var iron = _performance.Station!.Iron;
        return new Vector2(Math.Clamp(IroningView.ClothLeft + iron.X, 160f, 1120f), IroningView.ClothTop + iron.Y - 60f);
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
            _ => athlete.Dazed > 0f ? AthletePose.Dazed
                : athlete.Climbing is not null ? AthletePose.Climb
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
    }

    /// <summary>A small stage in the corner: the cloth covers the athlete, and poses deserve an audience.</summary>
    private void DrawPortrait(Renderer renderer, IroningStation station)
    {
        ScreenDrawing.DrawPanel(renderer, new Rectangle(1026, 282, 208, 190), 0.9f);
        var ground = new Vector2(1150f, 456f);
        AthleteArt.DrawStandingBoard(renderer, ground + new Vector2(16f, 0f), 0f, 2f);
        AthleteArt.Draw(renderer, ground - new Vector2(56f, 0f), new AthleteLook(AthletePose.Iron, Time: _time, IronPose: station.Pose), 2f);
        AthleteArt.DrawSmallIron(renderer, ground + new Vector2(4f + MathF.Sin(_time * 5f) * 20f, station.IsPressed ? -56f : -70f), 1.4f);
    }

    /// <summary>Closes the pause menu.</summary>
    private void Resume() => _paused = false;
}
