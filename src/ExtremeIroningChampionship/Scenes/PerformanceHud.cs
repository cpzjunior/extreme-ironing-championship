using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using ExtremeIroningChampionship.Core;
using ExtremeIroningChampionship.Input;
using ExtremeIroningChampionship.Localization;
using ExtremeIroningChampionship.Rendering;

namespace ExtremeIroningChampionship.Scenes;

/// <summary>Everything drawn over the world during an event: clock, gauges, prompts and floating messages.</summary>
public sealed class PerformanceHud
{
    private const float MessageSeconds = 1.4f;

    /// <summary>The glow lasts a little more than one second.</summary>
    private const float GlowSpeed = 0.8f;

    private readonly GameServices _services;
    private readonly List<Message> _messages = new();
    private readonly float[] _glow = new float[TechniquesShown.Total];

    /// <summary>A text that floats up and fades out.</summary>
    private sealed record Message(string Text, Vector2 Position, Color Color)
    {
        public float Age { get; set; }
    }

    /// <summary>Creates the display.</summary>
    /// <param name="services">Shared game services.</param>
    public PerformanceHud(GameServices services)
    {
        _services = services;
    }

    private Localizer Text => _services.Localizer;

    /// <summary>Shows a floating message.</summary>
    /// <param name="text">Already translated text.</param>
    /// <param name="position">Position on the screen.</param>
    /// <param name="color">Text color.</param>
    public void Say(string text, Vector2 position, Color color)
    {
        // Messages at the same place push the older ones up instead of covering them.
        foreach (var message in _messages)
        {
            message.Age = MathF.Max(message.Age, 0.3f);
        }

        _messages.Add(new Message(text, position, color));
    }

    /// <summary>Makes an icon glow: a new technique was shown.</summary>
    /// <param name="icon">Position in the row of <see cref="TechniqueIcons"/>.</param>
    public void Celebrate(int icon) => _glow[icon] = 1f;

    /// <summary>Ages the messages and the glow of the icons.</summary>
    /// <param name="deltaSeconds">Frame duration.</param>
    public void Update(float deltaSeconds)
    {
        foreach (var message in _messages)
        {
            message.Age += deltaSeconds;
        }

        for (var i = 0; i < _glow.Length; i++)
        {
            _glow[i] = MathF.Max(0f, _glow[i] - deltaSeconds * GlowSpeed);
        }

        _messages.RemoveAll(message => message.Age >= MessageSeconds);
    }

    /// <summary>Draws the display for the current phase.</summary>
    /// <param name="renderer">Where to draw.</param>
    /// <param name="performance">The event.</param>
    /// <param name="camera">Camera, to place things next to the athlete.</param>
    /// <param name="caption">Name of the event.</param>
    /// <param name="fingers">State of the fingers, or null when the player uses another device.</param>
    /// <param name="paused">True behind the pause menu, whose buttons take the place of these.</param>
    public void Draw(Renderer renderer, Performance performance, WorldCamera camera, string caption, TouchAthlete? fingers, bool paused)
    {
        DrawTopBar(renderer, performance, caption);

        switch (performance.Phase)
        {
            case PerformancePhase.Countdown:
                DrawCountdown(renderer, performance);
                break;
            case PerformancePhase.Approach:
                DrawApproach(renderer, performance, camera, fingers is not null);
                break;
            case PerformancePhase.Setup:
                ScreenDrawing.DrawShadowedText(renderer, renderer.UiFont, Text.Get("hud.setup"), new Vector2(640f, 104f), renderer.Theme.Text, 0.85f);
                IroningView.DrawSetup(renderer, performance.Setup!);
                break;
            case PerformancePhase.Ironing:
                DrawIroning(renderer, performance);
                break;
        }

        if (fingers is not null && !paused)
        {
            TouchArt.DrawControls(renderer, Text, performance, fingers);
        }

        foreach (var message in _messages)
        {
            var opacity = Math.Clamp((MessageSeconds - message.Age) / 0.4f, 0f, 1f);
            var position = message.Position - new Vector2(0f, message.Age * 55f);
            renderer.DrawText(renderer.UiFont, message.Text, position + new Vector2(2f, 2f), Color.Black * (0.6f * opacity), TextAlign.Center, 0.85f);
            renderer.DrawText(renderer.UiFont, message.Text, position, message.Color * opacity, TextAlign.Center, 0.85f);
        }

        if (performance.Phase is PerformancePhase.Countdown or PerformancePhase.Approach || performance.Phase == PerformancePhase.Ironing)
        {
            // With a finger, the buttons themselves show what there is to do.
            if (fingers is null)
            {
                DrawControls(renderer, performance.Phase);
            }

            DrawNextTechnique(renderer, performance, fingers is not null);
        }
    }

    /// <summary>Clock on the left, name in the middle, style and the creativity icons on the right.</summary>
    private void DrawTopBar(Renderer renderer, Performance performance, string caption)
    {
        var theme = renderer.Theme;
        renderer.FillRect(0f, 0f, renderer.Width, 50f, theme.Panel * 0.85f);

        // Green while every time point is still there, then yellow, then red near the limit.
        var rules = performance.Rules;
        var color = performance.Clock <= rules.ParSeconds ? theme.Good : performance.Clock < rules.LimitSeconds - 30f ? theme.Accent : theme.Bad;
        var clock = $"{ResultScene.FormatTime(performance.Clock)} / {ResultScene.FormatTime(rules.ParSeconds)}";
        renderer.DrawText(renderer.UiFont, clock, new Vector2(18f, 10f), color, TextAlign.Left, 0.8f);
        renderer.DrawText(renderer.UiFont, caption, new Vector2(640f, 10f), theme.Text, TextAlign.Center, 0.8f);

        var judge = performance.Judge;
        var style = Text.Format(
            "hud.style",
            ChampionshipScene.FormatScore(judge.Style, Text.Culture));

        // The pause button of a finger takes the corner.
        var iconsLeft = (_services.Input.UsingTouch ? 1208f : 1262f) - TechniqueIcons.RowWidth;
        if (_services.Input.UsingTouch)
        {
            TouchArt.DrawPause(renderer);
        }

        TechniqueIcons.DrawRow(renderer, judge.Techniques, new Vector2(iconsLeft + TechniqueIcons.RowWidth / 2f, 25f), glow: _glow);
        var scale = ScreenDrawing.FitScale(renderer, renderer.UiFont, style, 200f, 0.66f);
        renderer.DrawText(renderer.UiFont, style, new Vector2(iconsLeft - 18f, 14f), theme.Text, TextAlign.Right, scale);
    }

    /// <summary>3, 2, 1 and what to do.</summary>
    private void DrawCountdown(Renderer renderer, Performance performance)
    {
        var number = Math.Max(1, (int)MathF.Ceiling(performance.CountdownLeft));
        ScreenDrawing.DrawShadowedText(renderer, renderer.ScoreFont, number.ToString(Text.Culture), new Vector2(640f, 176f), renderer.Theme.Accent, 1f);
        renderer.FillRect(0f, 104f, renderer.Width, 44f, renderer.Theme.Panel * 0.75f);
        var goal = Text.Get("hud.goal");
        renderer.DrawText(renderer.UiFont, goal, new Vector2(640f, 112f), renderer.Theme.Text, TextAlign.Center, ScreenDrawing.FitScale(renderer, renderer.UiFont, goal, 1220f, 0.74f));
    }

    /// <summary>Course progress, stamina, wind and the prompt of a station.</summary>
    private void DrawApproach(Renderer renderer, Performance performance, WorldCamera camera, bool touch)
    {
        var theme = renderer.Theme;
        DrawProgress(renderer, performance);

        var athlete = performance.Athlete;
        var feet = camera.ToScreen(athlete.Position);
        DrawAltitude(renderer, performance);
        if (athlete.Stamina < 0.999f)
        {
            renderer.FillRect(feet.X - 28f, feet.Y - 86f, 56f, 7f, Color.Black * 0.6f);
            renderer.FillRect(feet.X - 27f, feet.Y - 85f, 54f * athlete.Stamina, 5f, athlete.Stamina < 0.3f ? theme.Bad : theme.Good);
        }

        if (performance.Rules.Wind > 0f)
        {
            DrawWind(renderer, Weather.WindAt(performance.WorldTime, performance.Rules.Wind) / performance.Rules.Wind * Weather.HeightFactor(athlete.Position.Y));
        }

        if (performance.StationHere is { } risk)
        {
            var points = ChampionshipScene.FormatScore(Scoring.Difficulty(performance.Rules, risk), Text.Culture);
            var station = Text.Get($"station.{risk}");
            var prompt = touch ? Text.Format("hud.station.touch", station, points) : Text.Format("hud.station", ActionName(), station, points);
            var scale = ScreenDrawing.FitScale(renderer, renderer.UiFont, prompt, 1180f, 0.82f);
            var width = renderer.MeasureWidth(renderer.UiFont, prompt, scale) + 40f;
            renderer.FillRect(640f - width / 2f, 118f, width, 46f, theme.Panel * 0.9f);
            renderer.FillRect(640f - width / 2f, 118f, width, 4f, WorldArt.RiskColor(risk));
            renderer.DrawText(renderer.UiFont, prompt, new Vector2(640f, 128f), theme.Text, TextAlign.Center, scale);
        }
    }

    /// <summary>A line with the three stations and the athlete.</summary>
    private static void DrawProgress(Renderer renderer, Performance performance)
    {
        const float left = 390f;
        const float width = 500f;
        var platforms = performance.Course.Platforms;
        var total = platforms[^1].Rest.X + CourseGenerator.StationWidth / 2f;
        renderer.FillRect(left, 66f, width, 6f, Color.Black * 0.45f);
        foreach (var platform in platforms)
        {
            if (platform.Station is { } risk)
            {
                var x = left + width * (platform.Rest.X + platform.Width / 2f) / total;
                renderer.FillCircle(new Vector2(x, 69f), 10f, Color.Black * 0.6f);
                renderer.FillCircle(new Vector2(x, 69f), 8f, WorldArt.RiskColor(risk));
            }
        }

        var progress = Math.Clamp(performance.Athlete.Position.X / total, 0f, 1f);
        renderer.FillRect(left + width * progress - 3f, 58f, 6f, 22f, renderer.Theme.Text);
    }

    /// <summary>
    /// How high the athlete is, in meters. The start is already high: 24 units are one meter and
    /// each scenery adds its own altitude.
    /// </summary>
    private void DrawAltitude(Renderer renderer, Performance performance)
    {
        var start = performance.Rules.Scenery switch
        {
            Scenery.Water => 140f,
            Scenery.Rocky => 2400f,
            Scenery.Urban => 210f,
            _ => 35f,
        };
        var meters = (int)MathF.Max(0f, start - performance.Athlete.Position.Y / 24f);
        renderer.DrawText(renderer.UiFont, Text.Format("hud.altitude", meters), new Vector2(1262f, 58f), renderer.Theme.Text, TextAlign.Right, 0.66f);
    }

    /// <summary>An arrow whose length and side show the wind.</summary>
    private void DrawWind(Renderer renderer, float wind)
    {
        var theme = renderer.Theme;
        renderer.DrawText(renderer.UiFont, Text.Get("hud.wind"), new Vector2(120f, 58f), theme.Text, TextAlign.Center, 0.55f);
        var tip = new Vector2(120f + wind * 70f, 90f);
        renderer.DrawLine(new Vector2(120f, 90f), tip, theme.Accent, 5f);
        renderer.FillCircle(tip, 7f, theme.Accent);
    }

    /// <summary>Gauges around the cloth and the jolt warning.</summary>
    private void DrawIroning(Renderer renderer, Performance performance)
    {
        var theme = renderer.Theme;
        var station = performance.Station!;
        var cloth = station.Cloth;

        renderer.FillRect(640f, 58f, 620f, 104f, theme.Panel * 0.86f);
        DrawGauge(renderer, 660f, 68f, Text.Get("hud.smooth"), cloth.Smoothness, theme.Good, $"{(int)(cloth.Smoothness * 100f)}%");
        var heat = IroningView.HeatUnderIron(station);
        DrawGauge(renderer, 660f, 98f, Text.Get("hud.heat"), heat, Color.Lerp(theme.Accent, theme.Bad, heat), string.Empty);
        DrawGauge(renderer, 660f, 128f, Text.Get("hud.steam"), station.Steam, new Color(130, 200, 255), string.Empty);

        if (station.Pose is { } pose)
        {
            var name = Text.Get($"pose.{pose}");
            renderer.DrawText(renderer.UiFont, name, new Vector2(300f, 236f), theme.Accent, TextAlign.Center, ScreenDrawing.FitScale(renderer, renderer.UiFont, name, 420f, 0.8f));
            renderer.FillRect(230f, 268f, 140f, 7f, Color.Black * 0.5f);
            renderer.FillRect(230f, 268f, 140f * station.PoseElapsed / IroningStation.PoseSeconds, 7f, theme.Accent);
        }

        if (station.JoltCountdown is { } countdown)
        {
            var key = $"jolt.{performance.Rules.Scenery}";
            var warning = Text.Get(key);
            renderer.FillRect(0f, 172f, renderer.Width, 40f, theme.Bad * 0.9f);
            renderer.DrawText(renderer.UiFont, warning, new Vector2(640f, 178f), Color.White, TextAlign.Center, ScreenDrawing.FitScale(renderer, renderer.UiFont, warning, 1200f, 0.82f));
            renderer.FillRect(0f, 208f, renderer.Width * Math.Clamp(countdown / IroningStation.WarningSeconds, 0f, 1f), 4f, Color.White);
        }
    }

    /// <summary>A labeled bar.</summary>
    private static void DrawGauge(Renderer renderer, float x, float y, string label, float value, Color color, string number)
    {
        const float labelWidth = 170f;
        const float barWidth = 340f;
        var scale = ScreenDrawing.FitScale(renderer, renderer.UiFont, label, labelWidth - 10f, 0.62f);
        renderer.DrawText(renderer.UiFont, label, new Vector2(x, y), renderer.Theme.Text, TextAlign.Left, scale);
        renderer.FillRect(x + labelWidth, y + 5f, barWidth, 14f, Color.Black * 0.45f);
        renderer.FillRect(x + labelWidth, y + 5f, barWidth * Math.Clamp(value, 0f, 1f), 14f, color);
        renderer.DrawText(renderer.UiFont, number, new Vector2(x + labelWidth + barWidth + 66f, y), renderer.Theme.Text, TextAlign.Right, 0.62f);
    }

    /// <summary>Controls of the current phase at the bottom.</summary>
    private void DrawControls(Renderer renderer, PerformancePhase phase)
    {

        // Without a finger on the screen, the touch controls listen to the keyboard.
        var control = _services.Settings.Control == Settings.ControlScheme.Touch ? Settings.ControlScheme.Keyboard : _services.Settings.Control;
        var scheme = control.ToString().ToLowerInvariant();
        var help = Text.Get(phase == PerformancePhase.Ironing ? $"control.iron.{scheme}" : $"control.course.{scheme}");
        renderer.FillRect(0f, 684f, renderer.Width, 36f, renderer.Theme.Panel * 0.8f);
        var scale = ScreenDrawing.FitScale(renderer, renderer.UiFont, help, 1240f, 0.62f);
        renderer.DrawText(renderer.UiFont, help, new Vector2(640f, 690f), renderer.Theme.Text, TextAlign.Center, scale);
    }

    /// <summary>
    /// How to do the first technique that is still missing in this phase. It disappears when
    /// there is nothing left to teach.
    /// </summary>
    private void DrawNextTechnique(Renderer renderer, Performance performance, bool touch)
    {
        var shown = performance.Judge.Techniques;
        string? hint = null;
        if (performance.Phase == PerformancePhase.Ironing)
        {
            foreach (var pose in Enum.GetValues<PoseKind>())
            {
                if (!shown.Has(pose))
                {
                    hint = TechniqueHint("hud.nextPose", (int)pose, $"pose.{pose}", isIroning: true, touch);
                    break;
                }
            }
        }
        else
        {
            foreach (var trick in Enum.GetValues<TrickKind>())
            {
                if (!shown.Has(trick))
                {
                    hint = TechniqueHint("hud.nextTrick", (int)trick, $"trick.{trick}", isIroning: false, touch);
                    break;
                }
            }
        }

        if (hint is null)
        {
            return;
        }

        // With a finger: at the edge of the screen, between the buttons or below the cloth.
        var center = !touch ? new Vector2(640f, 650f) : new Vector2(performance.Phase == PerformancePhase.Ironing ? 900f : 565f, 688f);
        var scale = ScreenDrawing.FitScale(renderer, renderer.UiFont, hint, touch ? 690f : 1000f, 0.6f);
        var width = renderer.MeasureWidth(renderer.UiFont, hint, scale) + 32f;
        renderer.FillRect(center.X - width / 2f, center.Y, width, 30f, renderer.Theme.Panel * 0.8f);
        renderer.DrawText(renderer.UiFont, hint, center + new Vector2(0f, 4f), renderer.Theme.Accent, TextAlign.Center, scale);
    }

    /// <summary>
    /// Command, name and value of a technique. Tricks and poses share the same three commands,
    /// in the same order: no direction, up and down.
    /// </summary>
    private string TechniqueHint(string key, int direction, string nameKey, bool isIroning, bool touch)
    {
        var points = ChampionshipScene.FormatScore(StyleJudge.TechniquePoints, Text.Culture);
        if (touch && isIroning)
        {
            // Every pose has its button.
            return Text.Format("hud.nextPose.touch", Text.Get(nameKey), points);
        }

        var button = touch ? Text.Get("touch.trick") : "X";

        // With the mouse on the iron, the direction comes from the keys W and S.
        var usesLetters = isIroning && _services.Settings.Control == Settings.ControlScheme.Mouse;
        var command = direction switch
        {
            1 => usesLetters ? "W + X" : Text.Format("command.up", button),
            2 => usesLetters ? "S + X" : Text.Format("command.down", button),
            _ => button,
        };
        return Text.Format(key, command, Text.Get(nameKey), points);
    }

    /// <summary>Name of the action button on the chosen device.</summary>
    private string ActionName() => _services.Settings.Control == Settings.ControlScheme.Gamepad ? "B" : "E";
}
