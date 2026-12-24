using System;
using System.Collections.Generic;
using System.Numerics;

namespace ExtremeIroningChampionship.Core;

/// <summary>How the athlete gets from one platform to the next.</summary>
public enum LinkKind
{
    /// <summary>A plain jump.</summary>
    Jump,

    /// <summary>A ladder, trunk or rock wall up to a higher platform.</summary>
    Climb,

    /// <summary>A gap too wide to jump, with a hanging rope in the middle.</summary>
    Rope,
}

/// <summary>
/// A surface to stand on. Platforms are "one way": they only stop an athlete who comes from
/// above, so jumping and climbing through them from below always works.
/// </summary>
/// <param name="Rest">Left end of the surface when the platform is at its middle position.</param>
/// <param name="Width">Length of the surface.</param>
/// <param name="Travel">Distance it moves to each side of <paramref name="Rest"/>, per axis.</param>
/// <param name="Period">Seconds of a full round trip.</param>
/// <param name="Phase">Starting point of the movement, in radians.</param>
/// <param name="Station">Risk of the ironing station on it, or null for an ordinary platform.</param>
/// <param name="IsFragile">True if it cracks under the athlete and falls shortly after.</param>
public sealed record Platform(
    Vector2 Rest,
    float Width,
    Vector2 Travel,
    float Period,
    float Phase,
    StationRisk? Station = null,
    bool IsFragile = false)
{
    /// <summary>
    /// Left end of the surface at a moment. A pure function of time: nothing to store, nothing
    /// that drifts, and anyone (the CPU, a test) can ask where it will be in half a second.
    /// </summary>
    /// <param name="time">Seconds since the event started.</param>
    public Vector2 LeftAt(float time) => Rest + Travel * MathF.Sin(MathF.Tau * time / Period + Phase);

    /// <summary>Center of the surface at a moment.</summary>
    /// <param name="time">Seconds since the event started.</param>
    public Vector2 CenterAt(float time) => LeftAt(time) + new Vector2(Width / 2f, 0f);

    /// <summary>True if the platform moves sideways or far enough up and down to matter.</summary>
    public bool IsMoving => MathF.Abs(Travel.X) > 1f || MathF.Abs(Travel.Y) > 15f;
}

/// <summary>Something to climb: a vertical strip.</summary>
/// <param name="X">Horizontal center.</param>
/// <param name="Top">Upper end (smaller Y is higher).</param>
/// <param name="Bottom">Lower end.</param>
/// <param name="IsRope">True for a hanging rope, false for a wall or ladder.</param>
/// <param name="RockPeriod">Seconds between falling rocks, or 0 for none.</param>
/// <param name="RockPhase">Shifts the rocks in time, so climbs are not synchronized.</param>
public sealed record Climbable(float X, float Top, float Bottom, bool IsRope, float RockPeriod = 0f, float RockPhase = 0f)
{
    /// <summary>Half of the width that can be grabbed.</summary>
    public const float GrabHalfWidth = 24f;

    /// <summary>Falling speed of the rocks, constant so they are easy to read.</summary>
    public const float RockSpeed = 380f;

    /// <summary>Radius of a rock.</summary>
    public const float RockRadius = 14f;

    /// <summary>Height above the climb where rocks appear.</summary>
    public const float RockLead = 260f;

    /// <summary>
    /// Vertical position of the current rock, or null if none is falling right now. Also a pure
    /// function of time.
    /// </summary>
    /// <param name="time">Seconds since the event started.</param>
    public float? RockAt(float time)
    {
        if (RockPeriod <= 0f)
        {
            return null;
        }

        var elapsed = (time + RockPhase) % RockPeriod;
        var y = Top - RockLead + elapsed * RockSpeed;
        return y <= Bottom ? y : null;
    }
}

/// <summary>
/// The path of an event: platforms in order and how each one connects to the next. The player
/// can wander, but there is a single route, which keeps both the camera and the CPU simple.
/// </summary>
/// <param name="Platforms">Every platform, from the start to the last station.</param>
/// <param name="Links">Link <c>i</c> goes from platform <c>i</c> to platform <c>i + 1</c>.</param>
/// <param name="Climbables">For each link, what to climb (null for a jump).</param>
public sealed record Course(IReadOnlyList<Platform> Platforms, IReadOnlyList<LinkKind> Links, IReadOnlyList<Climbable?> Climbables)
{
    /// <summary>Index of the platform that holds a station.</summary>
    /// <param name="risk">Which station.</param>
    public int IndexOf(StationRisk risk)
    {
        for (var i = 0; i < Platforms.Count; i++)
        {
            if (Platforms[i].Station == risk)
            {
                return i;
            }
        }

        throw new InvalidOperationException($"The course has no {risk} station.");
    }
}

/// <summary>Builds a course from the rules and a seed: the same seed always gives the same course.</summary>
public static class CourseGenerator
{
    /// <summary>Width of the platforms that hold a station.</summary>
    public const float StationWidth = 340f;

    /// <summary>Largest height difference of a jump, up or down.</summary>
    private const float MaxRise = 70f;

    /// <summary>Tallest climb. Must be possible with <see cref="EventRules.MinimumStamina"/>.</summary>
    public const float MaxClimb = 340f;

    /// <summary>Seconds a player has to start climbing after a rock passes.</summary>
    public const float RockSlack = 1f;

    /// <summary>Generates the course.</summary>
    /// <param name="rules">Rules of the event.</param>
    /// <param name="seed">Seed of the course.</param>
    public static Course Generate(EventRules rules, int seed)
    {
        var random = new Random(seed);
        var platforms = new List<Platform>();
        var links = new List<LinkKind>();
        var climbables = new List<Climbable?>();

        var safe = (int)MathF.Round(rules.Links * 0.5f);
        var risky = (int)MathF.Round(rules.Links * 0.75f);
        platforms.Add(new Platform(new Vector2(-160f, 0f), 360f, Vector2.Zero, 4f, 0f));

        for (var i = 1; i <= rules.Links; i++)
        {
            StationRisk? station = i == rules.Links ? StationRisk.Insane : i == risky ? StationRisk.Risky : i == safe ? StationRisk.Safe : null;
            var previous = platforms[^1];
            var progress = i / (float)rules.Links;
            var kind = PickLink(rules, random, previous, i);
            var width = station is null ? Range(random, 130f, 220f) : StationWidth;
            var right = previous.Rest.X + previous.Width;
            var top = previous.Rest.Y;

            Climbable? climbable = null;
            Vector2 position;
            switch (kind)
            {
                case LinkKind.Climb:
                {
                    var height = Range(random, 190f, MaxClimb);
                    var x = right - 45f;
                    position = new Vector2(x - 25f, top - height);
                    climbable = new Climbable(x, position.Y, top, IsRope: false, FairRockPeriod(rules.RockPeriod, height), Range(random, 0f, 5f));
                    break;
                }

                case LinkKind.Rope:
                {
                    // Two jumps with a rope in the middle: each half must be reachable.
                    var half = Range(random, 95f, 125f);
                    position = new Vector2(right + half * 2f, top + Range(random, -30f, 40f));
                    climbable = new Climbable(right + half, top - 230f, top + 10f, IsRope: true);
                    break;
                }

                default:
                {
                    var rise = Range(random, -MaxRise, MaxRise);
                    var reach = Athlete.JumpReach(rise, 1f);

                    // Early gaps are gentler than the last ones, so every course warms up.
                    var hardest = rules.GapFactor * (0.75f + 0.25f * progress);
                    var gap = reach * Range(random, hardest * 0.6f, hardest);
                    position = new Vector2(right + gap, top - rise);
                    break;
                }
            }

            platforms.Add(CreatePlatform(rules, random, previous, position, width, kind, station));
            links.Add(kind);
            climbables.Add(climbable);
        }

        return new Course(platforms, links, climbables);
    }

    /// <summary>Chooses the next link. Climbs and ropes need a still, solid platform to start from.</summary>
    private static LinkKind PickLink(EventRules rules, Random random, Platform previous, int index)
    {
        // Always drawn, so a rule change does not shift the rest of the random sequence.
        var roll = random.NextSingle();
        if (index == 1 || previous.IsMoving || previous.IsFragile)
        {
            return LinkKind.Jump;
        }

        return roll < rules.ClimbChance ? LinkKind.Climb
            : roll < rules.ClimbChance + rules.RopeChance ? LinkKind.Rope
            : LinkKind.Jump;
    }

    /// <summary>
    /// Seconds between rocks on a climb, never so few that nobody could get up. After a rock
    /// passes the climber's feet, there must be time to climb to the top, plus
    /// <see cref="RockSlack"/> to notice it and start.
    /// </summary>
    /// <param name="wanted">Period of the rules (0 = no rocks).</param>
    /// <param name="height">Height of the climb.</param>
    public static float FairRockPeriod(float wanted, float height)
    {
        if (wanted <= 0f)
        {
            return 0f;
        }

        var rockSeconds = (height + Athlete.BodyHeight + Climbable.RockRadius) / Climbable.RockSpeed;
        var climbSeconds = height / Athlete.ClimbSpeed;
        return MathF.Max(wanted, rockSeconds + climbSeconds + RockSlack);
    }

    /// <summary>
    /// Adds the movement and the fragility of a platform. Stations and the ends of climbs never
    /// travel or break. What follows a fragile platform is always still and solid: with 1.2 s
    /// under the feet, there is no time to wait for a raft or to climb a wall.
    /// </summary>
    private static Platform CreatePlatform(EventRules rules, Random random, Platform previous, Vector2 position, float width, LinkKind kind, StationRisk? station)
    {
        var moves = random.NextSingle() < rules.MovingChance;
        var vertical = random.NextSingle() < 0.5f;
        var period = Range(random, 3.6f, 5f);
        var phase = Range(random, 0f, MathF.Tau);
        var breaks = random.NextSingle() < rules.FragileChance;
        var travel = Vector2.Zero;
        var fragile = false;

        if (kind == LinkKind.Jump)
        {
            travel.Y = rules.Bobbing;
            var isFree = station is null && !previous.IsFragile;
            fragile = isFree && breaks;
            if (isFree && moves && !fragile)
            {
                if (rules.Elevators && vertical)
                {
                    travel.Y = rules.MovingRange;
                }
                else
                {
                    travel.X = rules.MovingRange;
                }
            }
        }

        return new Platform(position, width, travel, period, phase, station, fragile);
    }

    /// <summary>A random number between two limits.</summary>
    private static float Range(Random random, float min, float max) => min + (max - min) * random.NextSingle();
}

/// <summary>Wind as a pure function of time.</summary>
public static class Weather
{
    /// <summary>Sideways acceleration of the wind (positive = to the right).</summary>
    /// <param name="time">Seconds since the event started.</param>
    /// <param name="strength">Peak strength, from the rules.</param>
    public static float WindAt(float time, float strength) =>
        strength * (0.7f * MathF.Sin(time * 0.8f) + 0.3f * MathF.Sin(time * 2.1f + 1f));

    /// <summary>How much stronger the wind is at a height: up to 50% more, 1200 units above the start.</summary>
    /// <param name="y">Vertical position (smaller is higher).</param>
    public static float HeightFactor(float y) => 1f + 0.5f * Math.Clamp(-y / 1200f, 0f, 1f);
}
