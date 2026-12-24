using System;
using Microsoft.Xna.Framework;
using ExtremeIroningChampionship.Core;

namespace ExtremeIroningChampionship.Rendering;

/// <summary>What the drawn athlete is doing.</summary>
public enum AthletePose
{
    /// <summary>Standing or running (depends on the speed).</summary>
    Ground,

    /// <summary>In the air.</summary>
    Air,

    /// <summary>Climbing.</summary>
    Climb,

    /// <summary>Holding the board while setting it up.</summary>
    Setup,

    /// <summary>Ironing.</summary>
    Iron,

    /// <summary>Dazed after a stumble or a rock.</summary>
    Dazed,

    /// <summary>On the very edge, waving the arms to stay up.</summary>
    Teeter,

    /// <summary>Falling into the abyss.</summary>
    Plummet,

    /// <summary>Arms up, celebrating.</summary>
    Cheer,
}

/// <summary>Everything needed to draw the athlete in one frame.</summary>
/// <param name="Pose">What the athlete is doing.</param>
/// <param name="Facing">-1 left, 1 right.</param>
/// <param name="Speed">Horizontal speed, for the running animation.</param>
/// <param name="Time">Animation clock, in seconds.</param>
/// <param name="Trick">Trick in progress, or null.</param>
/// <param name="TrickProgress">Progress of the trick, from 0 to 1.</param>
/// <param name="IronPose">Pose for the judges, or null.</param>
public readonly record struct AthleteLook(
    AthletePose Pose,
    int Facing = 1,
    float Speed = 0f,
    float Time = 0f,
    TrickKind? Trick = null,
    float TrickProgress = 0f,
    PoseKind? IronPose = null);

/// <summary>
/// Draws the athlete as a small jointed figure: every limb is a line between two points given
/// in body coordinates, and one function turns, flips and scales all of them.
/// </summary>
public static class AthleteArt
{
    private static readonly Color Skin = new(240, 190, 150);
    private static readonly Color Suit = new(214, 58, 72);
    private static readonly Color SuitDark = new(150, 34, 52);
    private static readonly Color Pants = new(44, 52, 84);
    private static readonly Color Helmet = new(250, 214, 72);
    private static readonly Color Board = new(120, 200, 214);
    private static readonly Color BoardEdge = new(60, 110, 130);
    private static readonly Color Metal = new(216, 222, 232);
    private static readonly Color IronBody = new(60, 130, 210);

    /// <summary>Draws the athlete.</summary>
    /// <param name="renderer">Where to draw.</param>
    /// <param name="feet">Middle of the feet, on the screen.</param>
    /// <param name="look">What to draw.</param>
    /// <param name="scale">Size multiplier (1 = 56 units tall).</param>
    public static void Draw(Renderer renderer, Vector2 feet, AthleteLook look, float scale = 1f)
    {
        var angle = 0f;
        var boardAngle = MathF.PI / 2f - 0.25f;
        var boardCenter = new Vector2(-11f, -30f);
        switch (look.Trick)
        {
            case TrickKind.Somersault:
                angle = look.TrickProgress * MathF.Tau;
                break;
            case TrickKind.BoardSpin:
                boardAngle += look.TrickProgress * MathF.Tau * 2f;
                boardCenter = new Vector2(0f, -64f);
                break;
            case TrickKind.BoardSurf:
                boardAngle = MathF.Sin(look.TrickProgress * MathF.Tau) * 0.3f;
                boardCenter = new Vector2(0f, 3f);
                angle = MathF.Sin(look.TrickProgress * MathF.Tau) * 0.25f;
                break;
        }

        if (look.Pose == AthletePose.Dazed)
        {
            angle = MathF.Sin(look.Time * 14f) * 0.12f;
        }

        if (look.Pose == AthletePose.Plummet)
        {
            angle = look.Time * 5f;
        }
        else if (look.Pose == AthletePose.Teeter)
        {
            angle = 0.12f + MathF.Sin(look.Time * 9f) * 0.12f;
        }

        var pivot = new Vector2(0f, -28f);
        var cos = MathF.Cos(angle);
        var sin = MathF.Sin(angle);

        // Body coordinates: X forward, Y up is negative, origin at the feet.
        Vector2 At(float x, float y)
        {
            var dx = x - pivot.X;
            var dy = y - pivot.Y;
            var rotated = new Vector2(pivot.X + dx * cos - dy * sin, pivot.Y + dx * sin + dy * cos);
            return feet + new Vector2(rotated.X * look.Facing, rotated.Y) * scale;
        }

        void Limb(float x1, float y1, float x2, float y2, Color color, float thickness)
        {
            renderer.DrawLine(At(x1, y1), At(x2, y2), color, thickness * scale);
            renderer.FillCircle(At(x1, y1), thickness * scale / 2f, color);
            renderer.FillCircle(At(x2, y2), thickness * scale / 2f, color);
        }

        void DrawBoard()
        {
            var center = At(boardCenter.X, boardCenter.Y);
            var turn = (boardAngle + angle) * look.Facing;
            renderer.FillRotatedRect(center, 50f * scale, 9f * scale, BoardEdge, turn);
            renderer.FillRotatedRect(center, 47f * scale, 5f * scale, Board, turn);
        }

        var carriesBoard = look.Pose is not (AthletePose.Iron or AthletePose.Setup or AthletePose.Cheer);
        if (carriesBoard)
        {
            DrawBoard();
        }

        var (footA, footB, handA, handB) = Joints(look);
        Limb(0f, -24f, (footA.X) / 2f + 3f, (footA.Y - 24f) / 2f, SuitDark, 6f);
        Limb((footA.X) / 2f + 3f, (footA.Y - 24f) / 2f, footA.X, footA.Y - 3f, SuitDark, 6f);
        Limb(0f, -40f, handA.X, handA.Y, SuitDark, 5f);
        Limb(0f, -24f, (footB.X) / 2f + 3f, (footB.Y - 24f) / 2f, Pants, 6f);
        Limb((footB.X) / 2f + 3f, (footB.Y - 24f) / 2f, footB.X, footB.Y - 3f, Pants, 6f);
        Limb(0f, -24f, 1f, -39f, Suit, 12f);
        Limb(0f, -40f, handB.X, handB.Y, Suit, 5f);
        renderer.FillCircle(At(handA.X, handA.Y), 3f * scale, Skin);
        renderer.FillCircle(At(handB.X, handB.Y), 3f * scale, Skin);

        renderer.FillCircle(At(2f, -52f), 8.5f * scale, Skin);
        renderer.FillEllipse(At(0f, -56f), 9.5f * scale, 6f * scale, Helmet, angle * look.Facing);
        renderer.FillCircle(At(6f, -51f), 1.4f * scale, Pants);

        if (look.Pose == AthletePose.Dazed)
        {
            for (var i = 0; i < 3; i++)
            {
                var orbit = look.Time * 7f + i * MathF.Tau / 3f;
                renderer.FillCircle(feet + new Vector2(MathF.Cos(orbit) * 15f, -70f + MathF.Sin(orbit) * 4f) * scale, 2.6f * scale, Helmet);
            }
        }
    }

    /// <summary>Draws a standing ironing board with its legs.</summary>
    /// <param name="renderer">Where to draw.</param>
    /// <param name="ground">Point on the ground below the middle of the board.</param>
    /// <param name="tilt">Tilt in radians.</param>
    /// <param name="scale">Size multiplier.</param>
    public static void DrawStandingBoard(Renderer renderer, Vector2 ground, float tilt, float scale = 1f)
    {
        var top = ground + new Vector2(MathF.Sin(tilt) * 26f, -26f * MathF.Cos(tilt)) * scale;
        renderer.DrawLine(ground + new Vector2(-15f, 0f) * scale, top + new Vector2(12f, 2f) * scale, Metal, 2.5f * scale);
        renderer.DrawLine(ground + new Vector2(15f, 0f) * scale, top + new Vector2(-12f, 2f) * scale, Metal, 2.5f * scale);
        renderer.FillRotatedRect(top, 62f * scale, 8f * scale, BoardEdge, tilt);
        renderer.FillRotatedRect(top, 60f * scale, 5f * scale, Board, tilt);
    }

    /// <summary>Draws the iron seen from the side.</summary>
    /// <param name="renderer">Where to draw.</param>
    /// <param name="sole">Middle of the sole.</param>
    /// <param name="scale">Size multiplier.</param>
    public static void DrawSmallIron(Renderer renderer, Vector2 sole, float scale = 1f)
    {
        renderer.FillRect(sole.X - 9f * scale, sole.Y - 3f * scale, 20f * scale, 3f * scale, Metal);
        renderer.FillDome(sole + new Vector2(0f, -3f) * scale, 9f * scale, 7f * scale, IronBody);
        renderer.FillRect(sole.X - 6f * scale, sole.Y - 13f * scale, 12f * scale, 3f * scale, IronBody);
    }

    /// <summary>Position of feet and hands for each pose, in body coordinates.</summary>
    private static (Vector2 FootA, Vector2 FootB, Vector2 HandA, Vector2 HandB) Joints(AthleteLook look)
    {
        var swing = MathF.Sin(look.Time * 16f);
        switch (look.Pose)
        {
            case AthletePose.Air:
                return (new Vector2(-9f, -6f), new Vector2(9f, -9f), new Vector2(-12f, -50f), new Vector2(14f, -48f));
            case AthletePose.Climb:
            {
                var reach = MathF.Sin(look.Time * 9f) * 7f;
                return (new Vector2(3f, -4f + reach), new Vector2(7f, -4f - reach), new Vector2(9f, -56f - reach), new Vector2(9f, -56f + reach));
            }

            case AthletePose.Setup:
                return (new Vector2(-7f, 0f), new Vector2(6f, 0f), new Vector2(20f, -30f), new Vector2(26f, -30f));
            case AthletePose.Iron:
            {
                var stroke = 26f + MathF.Sin(look.Time * 5f) * 10f;
                return look.IronPose switch
                {
                    PoseKind.Flamingo => (new Vector2(-2f, 0f), new Vector2(-12f, -16f), new Vector2(-16f, -44f), new Vector2(stroke, -32f)),
                    PoseKind.Bow => (new Vector2(-9f, 0f), new Vector2(5f, 0f), new Vector2(-14f, -26f), new Vector2(stroke, -32f)),
                    PoseKind.OneArm => (new Vector2(-7f, 0f), new Vector2(6f, 0f), new Vector2(-8f, -70f), new Vector2(stroke, -32f)),
                    _ => (new Vector2(-7f, 0f), new Vector2(6f, 0f), new Vector2(16f, -30f), new Vector2(stroke, -32f)),
                };
            }

            case AthletePose.Cheer:
            {
                var wave = MathF.Sin(look.Time * 8f) * 4f;
                return (new Vector2(-7f, 0f), new Vector2(7f, 0f), new Vector2(-13f, -68f + wave), new Vector2(13f, -68f - wave));
            }

            case AthletePose.Teeter:
            case AthletePose.Plummet:
            {
                // Windmill arms: opposite points of a circle.
                var turn = look.Time * 13f;
                var arm = new Vector2(MathF.Cos(turn), MathF.Sin(turn)) * 17f;
                var shoulder = new Vector2(0f, -42f);
                var kick = look.Pose == AthletePose.Plummet ? MathF.Sin(look.Time * 15f) * 8f : 0f;
                return (new Vector2(-5f - kick, 0f), new Vector2(5f + kick, 0f), shoulder - arm, shoulder + arm);
            }

            case AthletePose.Dazed:
                return (new Vector2(-9f, 0f), new Vector2(9f, 0f), new Vector2(-10f, -26f), new Vector2(12f, -26f));
            default:
                if (MathF.Abs(look.Speed) < 25f)
                {
                    return (new Vector2(-5f, 0f), new Vector2(5f, 0f), new Vector2(-6f, -25f), new Vector2(8f, -25f));
                }

                return (
                    new Vector2(swing * 13f, -MathF.Max(0f, MathF.Cos(look.Time * 16f)) * 8f),
                    new Vector2(-swing * 13f, -MathF.Max(0f, -MathF.Cos(look.Time * 16f)) * 8f),
                    new Vector2(-swing * 11f, -28f),
                    new Vector2(swing * 11f, -28f));
        }
    }
}
