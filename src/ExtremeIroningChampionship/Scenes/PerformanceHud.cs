using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using ExtremeIroningChampionship.Core;
using ExtremeIroningChampionship.Localization;
using ExtremeIroningChampionship.Rendering;

namespace ExtremeIroningChampionship.Scenes;

/// <summary>Everything drawn over the world during an event: clock, gauges, prompts and floating messages.</summary>
public sealed class PerformanceHud
{
    private const float MessageSeconds = 1.4f;

    private readonly GameServices _services;
    private readonly List<Message> _messages = new();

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

    /// <summary>Ages the messages.</summary>
    /// <param name="deltaSeconds">Frame duration.</param>
    public void Update(float deltaSeconds)
    {
        foreach (var message in _messages)
        {
            message.Age += deltaSeconds;
        }

        _messages.RemoveAll(message => message.Age >= MessageSeconds);
    }

    /// <summary>Draws the display for the current phase.</summary>
    /// <param name="renderer">Where to draw.</param>
    /// <param name="performance">The event.</param>
    /// <param name="camera">Camera, to place things next to the athlete.</param>
    /// <param name="caption">Name of the event.</param>
    public void Draw(Renderer renderer, Performance performance, WorldCamera camera, string caption)
    {
        DrawTopBar(renderer, performance, caption);

        switch (performance.Phase)
        {
            case PerformancePhase.Countdown:
                DrawCountdown(renderer, performance);
                break;
            case PerformancePhase.Approach:
                DrawApproach(renderer, performance, camera);
                break;
            case PerformancePhase.Setup:
                ScreenDrawing.DrawShadowedText(renderer, renderer.UiFont, Text.Get("hud.setup"), new Vector2(640f, 104f), renderer.Theme.Text, 0.85f);
                IroningView.DrawSetup(renderer, performance.Setup!);
                break;
            case PerformancePhase.Ironing:
                DrawIroning(renderer, performance);
                break;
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
            DrawControls(renderer, performance.Phase);
        }
    }

    /// <summary>Clock on the left, name in the middle, style and creativity on the right.</summary>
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
            ChampionshipScene.FormatScore(judge.Style, Text.Culture),
            ChampionshipScene.FormatScore(judge.Creativity, Text.Culture));
        var scale = ScreenDrawing.FitScale(renderer, renderer.UiFont, style, 420f, 0.66f);
        renderer.DrawText(renderer.UiFont, style, new Vector2(1262f, 14f), theme.Text, TextAlign.Right, scale);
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
    private void DrawApproach(Renderer renderer, Performance performance, WorldCamera camera)
    {
        var theme = renderer.Theme;
        DrawProgress(renderer, performance);

        var athlete = performance.Athlete;
        var feet = camera.ToScreen(athlete.Position);
        if (athlete.Stamina < 0.999f)
        {
            renderer.FillRect(feet.X - 28f, feet.Y - 86f, 56f, 7f, Color.Black * 0.6f);
            renderer.FillRect(feet.X - 27f, feet.Y - 85f, 54f * athlete.Stamina, 5f, athlete.Stamina < 0.3f ? theme.Bad : theme.Good);
        }

        if (performance.Rules.Wind > 0f)
        {
            DrawWind(renderer, Weather.WindAt(performance.WorldTime, performance.Rules.Wind) / performance.Rules.Wind);
        }

        if (performance.StationHere is { } risk)
        {
            var points = ChampionshipScene.FormatScore(Scoring.Difficulty(performance.Rules, risk), Text.Culture);
            var prompt = Text.Format("hud.station", ActionName(), Text.Get($"station.{risk}"), points);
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

        renderer.FillRect(300f, 58f, 680f, 104f, theme.Panel * 0.86f);
        DrawGauge(renderer, 330f, 68f, Text.Get("hud.smooth"), cloth.Smoothness, theme.Good, $"{(int)(cloth.Smoothness * 100f)}%");
        var heat = IroningView.HeatUnderIron(station);
        DrawGauge(renderer, 330f, 98f, Text.Get("hud.heat"), heat, Color.Lerp(theme.Accent, theme.Bad, heat), string.Empty);
        DrawGauge(renderer, 330f, 128f, Text.Get("hud.steam"), station.Steam, new Color(130, 200, 255), string.Empty);

        if (station.Pose is { } pose)
        {
            var name = Text.Get($"pose.{pose}");
            renderer.DrawText(renderer.UiFont, name, new Vector2(1130f, 230f), theme.Accent, TextAlign.Center, ScreenDrawing.FitScale(renderer, renderer.UiFont, name, 210f, 0.7f));
            renderer.FillRect(1060f, 262f, 140f, 7f, Color.Black * 0.5f);
            renderer.FillRect(1060f, 262f, 140f * station.PoseElapsed / IroningStation.PoseSeconds, 7f, theme.Accent);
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
        const float labelWidth = 190f;
        const float barWidth = 360f;
        var scale = ScreenDrawing.FitScale(renderer, renderer.UiFont, label, labelWidth - 10f, 0.62f);
        renderer.DrawText(renderer.UiFont, label, new Vector2(x, y), renderer.Theme.Text, TextAlign.Left, scale);
        renderer.FillRect(x + labelWidth, y + 5f, barWidth, 14f, Color.Black * 0.45f);
        renderer.FillRect(x + labelWidth, y + 5f, barWidth * Math.Clamp(value, 0f, 1f), 14f, color);
        renderer.DrawText(renderer.UiFont, number, new Vector2(x + labelWidth + barWidth + 66f, y), renderer.Theme.Text, TextAlign.Right, 0.62f);
    }

    /// <summary>Controls of the current phase at the bottom.</summary>
    private void DrawControls(Renderer renderer, PerformancePhase phase)
    {
        var scheme = _services.Settings.Control.ToString().ToLowerInvariant();
        var help = Text.Get(phase == PerformancePhase.Ironing ? $"control.iron.{scheme}" : $"control.course.{scheme}");
        renderer.FillRect(0f, 684f, renderer.Width, 36f, renderer.Theme.Panel * 0.8f);
        var scale = ScreenDrawing.FitScale(renderer, renderer.UiFont, help, 1240f, 0.62f);
        renderer.DrawText(renderer.UiFont, help, new Vector2(640f, 690f), renderer.Theme.Text, TextAlign.Center, scale);
    }

    /// <summary>Name of the action button on the chosen device.</summary>
    private string ActionName() => _services.Settings.Control == Settings.ControlScheme.Gamepad ? "B" : "E";
}
