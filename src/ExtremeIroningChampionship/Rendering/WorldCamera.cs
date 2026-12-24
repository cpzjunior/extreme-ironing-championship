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
    private const float LookAhead = 110f;

    private Vector2 _center;
    private float _look;
    private bool _placed;

    /// <summary>Extra offset of the screen shake.</summary>
    public Vector2 Shake { get; set; }

    /// <summary>World position of the top left corner of the screen.</summary>
    public Vector2 Origin => _center - new Vector2(GameInfo.VirtualWidth / 2f, GameInfo.VirtualHeight * 0.6f) + Shake;

    /// <summary>Moves the camera towards the athlete.</summary>
    /// <param name="target">Feet of the athlete, in world units.</param>
    /// <param name="facing">-1 or 1.</param>
    /// <param name="deltaSeconds">Frame duration.</param>
    public void Follow(Vector2 target, int facing, float deltaSeconds)
    {
        if (!_placed)
        {
            _placed = true;
            _look = LookAhead;
            _center = target + new Vector2(_look, 0f);
        }

        // Exponential smoothing: the same speed at any frame rate.
        _look += (facing * LookAhead - _look) * (1f - MathF.Exp(-2f * deltaSeconds));
        _center.X += (target.X + _look - _center.X) * (1f - MathF.Exp(-FollowX * deltaSeconds));
        _center.Y += (target.Y - _center.Y) * (1f - MathF.Exp(-FollowY * deltaSeconds));
    }

    /// <summary>Screen position of a world position.</summary>
    /// <param name="world">World position.</param>
    public Vector2 ToScreen(Vector2 world) => world - Origin;

    /// <summary>True if a horizontal range of the world is on the screen.</summary>
    /// <param name="left">Left end, in world units.</param>
    /// <param name="right">Right end, in world units.</param>
    public bool Sees(float left, float right) =>
        right > Origin.X - 80f && left < Origin.X + GameInfo.VirtualWidth + 80f;
}
