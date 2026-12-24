using System;
using Microsoft.Xna.Framework;

namespace ExtremeIroningChampionship.Rendering;

/// <summary>
/// Converts world positions to the virtual screen. It follows the athlete smoothly and looks a
/// little ahead, because what matters is where the athlete is going.
/// </summary>
public sealed class WorldCamera
{
    private const float FollowX = 5f;
    private const float FollowY = 4f;
    private const float DiveY = 9f;
    private const float LookAhead = 110f;

    /// <summary>At a station, the athlete stays this far to the left of the center, next to the cloth.</summary>
    private const float StationShift = 330f;

    private const float StationZoom = 1.45f;

    private Vector2 _center;
    private float _look;
    private bool _placed;
    private float _zoom = 1f;

    /// <summary>Extra offset of the screen shake.</summary>
    public Vector2 Shake { get; set; }

    /// <summary>Rotation of the world in radians: a station that sways.</summary>
    public float Roll { get; set; }

    /// <summary>
    /// Zoom and roll around the point where the athlete usually is. The world is drawn as if
    /// neither existed and this matrix changes the finished picture, so no drawing code needs
    /// to know about them.
    /// </summary>
    public Matrix Transform
    {
        get
        {
            var pivot = new Vector3(GameInfo.VirtualWidth / 2f, GameInfo.VirtualHeight * 0.6f, 0f);
            return Matrix.CreateTranslation(-pivot)
                * Matrix.CreateRotationZ(Roll)
                * Matrix.CreateScale(_zoom, _zoom, 1f)
                * Matrix.CreateTranslation(pivot);
        }
    }

    /// <summary>World position of the top left corner of the screen.</summary>
    public Vector2 Origin => _center - new Vector2(GameInfo.VirtualWidth / 2f, GameInfo.VirtualHeight * 0.6f) + Shake;

    /// <summary>Moves the camera towards the athlete.</summary>
    /// <param name="target">Feet of the athlete, in world units.</param>
    /// <param name="facing">-1 or 1.</param>
    /// <param name="atStation">True while setting up or ironing: closer, with the athlete on the left.</param>
    /// <param name="falling">True in the abyss: the camera dives after the athlete.</param>
    /// <param name="deltaSeconds">Frame duration.</param>
    public void Follow(Vector2 target, int facing, bool atStation, bool falling, float deltaSeconds)
    {
        if (!_placed)
        {
            _placed = true;
            _look = LookAhead;
            _center = target + new Vector2(_look, 0f);
        }

        // Exponential smoothing: the same speed at any frame rate.
        var look = atStation ? StationShift / StationZoom : facing * LookAhead;
        _zoom += ((atStation ? StationZoom : 1f) - _zoom) * (1f - MathF.Exp(-3f * deltaSeconds));
        _look += (look - _look) * (1f - MathF.Exp(-2f * deltaSeconds));
        _center.X += (target.X + _look - _center.X) * (1f - MathF.Exp(-FollowX * deltaSeconds));
        _center.Y += (target.Y - _center.Y) * (1f - MathF.Exp(-(falling ? DiveY : FollowY) * deltaSeconds));
    }

    /// <summary>Screen position of a world position.</summary>
    /// <param name="world">World position.</param>
    public Vector2 ToScreen(Vector2 world) => world - Origin;

    /// <summary>Final position on the screen, zoom and roll included, for texts next to the athlete.</summary>
    /// <param name="world">World position.</param>
    public Vector2 ToFinalScreen(Vector2 world) => Vector2.Transform(ToScreen(world), Transform);

    /// <summary>True if a horizontal range of the world is on the screen.</summary>
    /// <param name="left">Left end, in world units.</param>
    /// <param name="right">Right end, in world units.</param>
    public bool Sees(float left, float right) =>
        right > Origin.X - 80f && left < Origin.X + GameInfo.VirtualWidth + 80f;
}
