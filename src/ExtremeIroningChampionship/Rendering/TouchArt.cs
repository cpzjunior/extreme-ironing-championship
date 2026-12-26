using System;
using Microsoft.Xna.Framework;
using ExtremeIroningChampionship.Core;
using ExtremeIroningChampionship.Input;
using ExtremeIroningChampionship.Localization;

namespace ExtremeIroningChampionship.Rendering;

/// <summary>Draws the controls for fingers, where <see cref="TouchLayout"/> says they are.</summary>
public static class TouchArt
{
    /// <summary>Draws an arrow, as a stack of thin bars that get shorter towards the tip.</summary>
    /// <param name="renderer">Where to draw.</param>
    /// <param name="start">Middle of the base of the arrow.</param>
    /// <param name="direction">Where it points (one axis is 0, the other is 1 or -1).</param>
    /// <param name="length">From the base to the tip; the base is twice as wide.</param>
    /// <param name="color">Color.</param>
    public static void DrawArrow(Renderer renderer, Vector2 start, Vector2 direction, float length, Color color)
    {
        for (var i = 0f; i < length; i++)
        {
            var center = start + direction * i;
            var half = length - i;
            if (direction.X == 0f)
            {
                renderer.FillRect(center.X - half, center.Y, half * 2f, 1f, color);
            }
            else
            {
                renderer.FillRect(center.X, center.Y - half, 1f, half * 2f, color);
            }
        }
    }

    /// <summary>The pause button, for a finger, whatever the chosen control is.</summary>
    /// <param name="renderer">Where to draw.</param>
    public static void DrawPause(Renderer renderer)
    {
        var center = TouchLayout.Pause;
        renderer.FillCircle(center, TouchLayout.PauseRadius, renderer.Theme.Text * 0.25f);
        renderer.FillRect(center.X - 9f, center.Y - 9f, 6f, 18f, renderer.Theme.Text);
        renderer.FillRect(center.X + 3f, center.Y - 9f, 6f, 18f, renderer.Theme.Text);
    }

    /// <summary>Draws the controls of the current phase.</summary>
    /// <param name="renderer">Where to draw.</param>
    /// <param name="text">Translations.</param>
    /// <param name="performance">The event.</param>
    /// <param name="fingers">State of the fingers.</param>
    public static void DrawControls(Renderer renderer, Localizer text, Performance performance, TouchAthlete fingers)
    {
        switch (performance.Phase)
        {
            case PerformancePhase.Countdown:
            case PerformancePhase.Approach:
                DrawCourse(renderer, text, performance, fingers);
                break;
            case PerformancePhase.Setup:
                DrawPush(renderer, TouchLayout.PushLeft, -1f, fingers.IsHeld(TouchControl.PushLeft));
                DrawPush(renderer, TouchLayout.PushRight, 1f, fingers.IsHeld(TouchControl.PushRight));
                break;
            case PerformancePhase.Ironing:
                DrawIroning(renderer, text, performance, fingers);
                break;
        }
    }

    private static void DrawCourse(Renderer renderer, Localizer text, Performance performance, TouchAthlete fingers)
    {
        var stick = fingers.Stick;
        var center = stick.IsHeld ? stick.Center : TouchLayout.StickHome;
        DrawButton(renderer, center, TouchStick.Radius, stick.IsHeld);
        renderer.FillCircle(stick.IsHeld ? stick.Finger : center, 27f, renderer.Theme.Text * (stick.IsHeld ? 0.7f : 0.45f));

        DrawButton(renderer, TouchLayout.Jump, TouchLayout.LargeRadius, fingers.IsHeld(TouchControl.Jump));
        DrawArrow(renderer, TouchLayout.Jump + new Vector2(0f, 14f), new Vector2(0f, -1f), 34f, renderer.Theme.Text);

        // The icon is the trick that would come out now, and it is only bright in the air.
        var trick = fingers.Direction.Y < 0f ? TrickKind.Somersault : fingers.Direction.Y > 0f ? TrickKind.BoardSurf : TrickKind.BoardSpin;
        var inTheAir = !performance.Athlete.IsOnGround && performance.Athlete.Climbing is null;
        TechniqueIcons.Draw(renderer, TechniqueIcons.IndexOf(trick), inTheAir, TouchLayout.Trick, TouchLayout.MediumRadius);

        if (performance.StationHere is { } risk)
        {
            renderer.FillCircle(TouchLayout.SetUp, TouchLayout.MediumRadius + 5f, WorldArt.RiskColor(risk));
            renderer.FillCircle(TouchLayout.SetUp, TouchLayout.MediumRadius, renderer.Theme.Panel);
            DrawLabel(renderer, text.Get("touch.setup"), TouchLayout.SetUp, TouchLayout.MediumRadius * 2f - 14f, renderer.Theme.Text);
        }
    }

    private static void DrawPush(Renderer renderer, Vector2 center, float side, bool held)
    {
        DrawButton(renderer, center, TouchLayout.LargeRadius, held);
        DrawArrow(renderer, center - new Vector2(side * 16f, 0f), new Vector2(side, 0f), 38f, renderer.Theme.Text);
    }

    private static void DrawIroning(Renderer renderer, Localizer text, Performance performance, TouchAthlete fingers)
    {
        var theme = renderer.Theme;
        var station = performance.Station!;

        // The button empties like the tank.
        DrawButton(renderer, TouchLayout.Steam, TouchLayout.LargeRadius, fingers.IsHeld(TouchControl.Steam));
        renderer.FillCircle(TouchLayout.Steam, (TouchLayout.LargeRadius - 6f) * MathF.Sqrt(station.Steam), new Color(130, 200, 255) * 0.35f);
        DrawLabel(renderer, text.Get("hud.steam"), TouchLayout.Steam, TouchLayout.LargeRadius * 2f - 20f, theme.Text);

        // Around the poses that still earn creativity.
        foreach (var pose in Enum.GetValues<PoseKind>())
        {
            var center = TouchLayout.PoseButton(pose);
            if (!performance.Judge.Techniques.Has(pose))
            {
                renderer.FillCircle(center, TouchLayout.PoseRadius + 5f, theme.Accent * (station.IsPressed ? 1f : 0.4f));
            }

            TechniqueIcons.Draw(renderer, TechniqueIcons.IndexOf(pose), station.Pose == pose, center, TouchLayout.PoseRadius);
        }

        renderer.FillRect(TouchLayout.Finish, theme.Panel * 0.9f);
        renderer.DrawRectOutline(TouchLayout.Finish, theme.Good, 3);
        DrawLabel(renderer, text.Get("touch.finish"), TouchLayout.Finish.Center.ToVector2(), TouchLayout.Finish.Width - 24f, theme.Good);
    }

    /// <summary>A translucent disc with an edge: the course must stay visible under the thumbs.</summary>
    private static void DrawButton(Renderer renderer, Vector2 center, float radius, bool held)
    {
        var theme = renderer.Theme;
        renderer.FillCircle(center, radius, theme.Text * 0.55f);
        renderer.FillCircle(center, radius - 3f, held ? theme.Accent * 0.75f : theme.Panel * 0.7f);
    }

    private static void DrawLabel(Renderer renderer, string label, Vector2 center, float maxWidth, Color color)
    {
        var scale = MathF.Min(0.8f, maxWidth / renderer.MeasureWidth(renderer.UiFont, label));
        renderer.DrawTextCentered(renderer.UiFont, label, center, color, scale);
    }
}
