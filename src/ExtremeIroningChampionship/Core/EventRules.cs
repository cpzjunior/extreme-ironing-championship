using System;

namespace ExtremeIroningChampionship.Core;

/// <summary>
/// Every number that makes one event different from another. Disciplines, modifiers and
/// options are all expressed as values here and combined with <c>with</c>, so the simulation
/// never asks "is this the Water discipline?": it only reads the rules.
/// </summary>
public sealed record EventRules
{
    /// <summary>Discipline being contested (used for texts and records, never for physics).</summary>
    public Discipline Discipline { get; init; } = Discipline.Forest;

    /// <summary>Scenery to draw.</summary>
    public Scenery Scenery { get; init; } = Scenery.Forest;

    /// <summary>Garment to iron.</summary>
    public GarmentKind Garment { get; init; } = GarmentKind.TShirt;

    /// <summary>Number of links (jumps, climbs, swings) between the start and the last station.</summary>
    public int Links { get; init; } = 16;

    /// <summary>Hardest gap, as a fraction of the longest possible jump (0 to 1).</summary>
    public float GapFactor { get; init; } = 0.5f;

    /// <summary>Chance of a link being a climb.</summary>
    public float ClimbChance { get; init; } = 0.2f;

    /// <summary>Chance of a link being a wide gap crossed with a hanging rope.</summary>
    public float RopeChance { get; init; } = 0.2f;

    /// <summary>Chance of a platform moving.</summary>
    public float MovingChance { get; init; }

    /// <summary>How far moving platforms travel to each side, in units.</summary>
    public float MovingRange { get; init; } = 50f;

    /// <summary>True if moving platforms go up and down (elevators) instead of sideways only.</summary>
    public bool Elevators { get; init; }

    /// <summary>Chance of a platform cracking and falling after the athlete lands on it.</summary>
    public float FragileChance { get; init; }

    /// <summary>Gentle up and down floating of every platform, in units (water).</summary>
    public float Bobbing { get; init; }

    /// <summary>Seconds of climbing before the arms give up.</summary>
    public float StaminaSeconds { get; init; } = 8f;

    /// <summary>Seconds between falling rocks on each climb; 0 means no rocks.</summary>
    public float RockPeriod { get; init; }

    /// <summary>Peak sideways acceleration of the wind on an athlete in the air, in units/s².</summary>
    public float Wind { get; init; }

    /// <summary>Multiplier of gravity.</summary>
    public float GravityScale { get; init; } = 1f;

    /// <summary>How much the station shakes: drives the board balance and the drift of the iron.</summary>
    public float Wobble { get; init; } = 0.3f;

    /// <summary>Average seconds between jolts (a wave, a gust, a tremor) while ironing.</summary>
    public float JoltInterval { get; init; } = 9f;

    /// <summary>Multiplier of how fast the cloth heats up.</summary>
    public float HeatScale { get; init; } = 1f;

    /// <summary>Extra difficulty points for risks the athlete chose (Freestyle).</summary>
    public float DifficultyBonus { get; init; }

    /// <summary>Multiplier of the difficulty points of the stations (Freestyle leaves room for the bonus).</summary>
    public float StationDifficultyScale { get; init; } = 1f;

    /// <summary>Time that still earns every time point.</summary>
    public float ParSeconds { get; init; } = 95f;

    /// <summary>The event ends here, whatever the state of the garment. Time points reach zero.</summary>
    public float LimitSeconds { get; init; } = 240f;

    /// <summary>Rules after adding a modifier.</summary>
    /// <param name="modifier">Special rule to add.</param>
    public EventRules Apply(EventModifier modifier) => modifier switch
    {
        EventModifier.Gale => this with { Wind = Wind + 260f, Wobble = Wobble + 0.15f },
        EventModifier.RockStorm => this with { RockPeriod = RockPeriod > 0f ? RockPeriod * 0.7f : 3f, ClimbChance = MathF.Max(ClimbChance, 0.35f) },
        EventModifier.TiredArms => this with { StaminaSeconds = MathF.Max(MinimumStamina, StaminaSeconds * 0.5f), ClimbChance = MathF.Max(ClimbChance, 0.35f) },
        EventModifier.TurboIron => this with { HeatScale = HeatScale * 1.5f },
        EventModifier.LowGravity => this with { GravityScale = GravityScale * 0.6f },
        EventModifier.Chaos => Apply(EventModifier.Gale).Apply(EventModifier.RockStorm).Apply(EventModifier.TiredArms).Apply(EventModifier.TurboIron),
        _ => this,
    };

    /// <summary>Rules for another course length; the times grow with the course.</summary>
    /// <param name="length">Length of the course.</param>
    public EventRules WithLength(CourseLength length)
    {
        var factor = length switch
        {
            CourseLength.Short => 0.65f,
            CourseLength.Long => 1.5f,
            _ => 1f,
        };

        // Only the course part of the clock scales: ironing takes the same time everywhere.
        var extra = (factor - 1f) * Links * SecondsPerLink;
        return this with
        {
            Links = (int)MathF.Round(Links * factor),
            ParSeconds = ParSeconds + extra,
            LimitSeconds = LimitSeconds + extra * 2f,
        };
    }

    /// <summary>The longest climb always fits in this much stamina, so no course is impossible.</summary>
    public const float MinimumStamina = 2.6f;

    private const float SecondsPerLink = 2.5f;
}

/// <summary>The rules of each scenery and discipline. Tuned with the simulation in the tests.</summary>
public static class RulesCatalog
{
    /// <summary>Rules of a championship event. For Freestyle, see <see cref="Freestyle"/>.</summary>
    /// <param name="discipline">The discipline.</param>
    public static EventRules For(Discipline discipline) => discipline switch
    {
        Discipline.Water => ForScenery(Scenery.Water),
        Discipline.Rocky => ForScenery(Scenery.Rocky),
        Discipline.Urban => ForScenery(Scenery.Urban),
        Discipline.Freestyle => Freestyle(Scenery.Forest, GarmentKind.TShirt, EventModifier.None),
        _ => ForScenery(Scenery.Forest),
    };

    /// <summary>Rules of a scenery, with the garment its championship event uses.</summary>
    /// <param name="scenery">The scenery.</param>
    public static EventRules ForScenery(Scenery scenery) => scenery switch
    {
        Scenery.Water => new EventRules
        {
            Discipline = Discipline.Water, Scenery = Scenery.Water, Garment = GarmentKind.TShirt,
            Links = 21, GapFactor = 0.62f, ClimbChance = 0.1f, RopeChance = 0.12f,
            MovingChance = 0.45f, MovingRange = 45f, Bobbing = 10f, FragileChance = 0.3f,
            Wobble = 0.55f, JoltInterval = 6.5f, ParSeconds = 72f, LimitSeconds = 240f,
        },
        Scenery.Rocky => new EventRules
        {
            Discipline = Discipline.Rocky, Scenery = Scenery.Rocky, Garment = GarmentKind.DressShirt,
            Links = 18, GapFactor = 0.68f, ClimbChance = 0.42f, RopeChance = 0.1f,
            StaminaSeconds = 3.6f, RockPeriod = 4.2f, FragileChance = 0.4f,
            Wobble = 0.5f, JoltInterval = 7f, ParSeconds = 78f, LimitSeconds = 255f,
        },
        Scenery.Urban => new EventRules
        {
            Discipline = Discipline.Urban, Scenery = Scenery.Urban, Garment = GarmentKind.SilkDress,
            Links = 25, GapFactor = 0.82f, ClimbChance = 0.2f, RopeChance = 0.15f,
            MovingChance = 0.4f, MovingRange = 60f, Elevators = true, StaminaSeconds = 5f, Wind = 160f, FragileChance = 0.35f,
            Wobble = 0.65f, JoltInterval = 5.5f, ParSeconds = 80f, LimitSeconds = 255f,
        },
        _ => new EventRules
        {
            Discipline = Discipline.Forest, Scenery = Scenery.Forest, Garment = GarmentKind.TShirt,
            Links = 16, GapFactor = 0.45f, ClimbChance = 0.18f, RopeChance = 0.18f,
            Wobble = 0.25f, JoltInterval = 11f, ParSeconds = 65f, LimitSeconds = 240f,
        },
    };

    /// <summary>
    /// Rules of a Freestyle performance: the chosen scenery, longer and shakier, plus the
    /// chosen garment and modifier. The risks pay difficulty points.
    /// </summary>
    /// <param name="scenery">Chosen place.</param>
    /// <param name="garment">Chosen garment.</param>
    /// <param name="modifier">Chosen special rule.</param>
    public static EventRules Freestyle(Scenery scenery, GarmentKind garment, EventModifier modifier)
    {
        var place = ForScenery(scenery);
        return (place with
        {
            Discipline = Discipline.Freestyle,
            Garment = garment,
            Links = 24,
            GapFactor = MathF.Max(place.GapFactor, 0.78f),
            FragileChance = MathF.Max(place.FragileChance, 0.25f),
            Wobble = MathF.Max(place.Wobble, 0.6f),
            JoltInterval = MathF.Min(place.JoltInterval, 5.5f),
            StationDifficultyScale = 0.6f,
            DifficultyBonus = SceneryBonus(scenery) + GarmentBonus(garment) + ModifierBonus(modifier),
            ParSeconds = 92f,
            LimitSeconds = 260f,
        }).Apply(modifier);
    }

    /// <summary>Difficulty points for a place in Freestyle.</summary>
    /// <param name="scenery">Chosen place.</param>
    public static float SceneryBonus(Scenery scenery) => scenery switch
    {
        Scenery.Forest => 0f,
        Scenery.Water => 1f,
        _ => 2f,
    };

    /// <summary>Difficulty points for a garment in Freestyle.</summary>
    /// <param name="garment">Chosen garment.</param>
    public static float GarmentBonus(GarmentKind garment) => garment switch
    {
        GarmentKind.TShirt => 0f,
        GarmentKind.Tuxedo => 3f,
        _ => 1.5f,
    };

    /// <summary>Difficulty points for a special rule in Freestyle.</summary>
    /// <param name="modifier">Chosen rule.</param>
    public static float ModifierBonus(EventModifier modifier) => modifier switch
    {
        EventModifier.None => 0f,
        EventModifier.LowGravity => 0f, // It helps more than it hurts.
        EventModifier.Chaos => 5f,
        _ => 2f,
    };
}
