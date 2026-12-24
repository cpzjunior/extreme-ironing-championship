using System.Numerics;

namespace ExtremeIroningChampionship.Core.Events;

/// <summary>The countdown ended and the clock is running.</summary>
public readonly record struct EventStarted;

/// <summary>The athlete jumped.</summary>
/// <param name="Position">Where.</param>
public readonly record struct Jumped(Vector2 Position);

/// <summary>The athlete landed on a platform.</summary>
/// <param name="Position">Where.</param>
/// <param name="Speed">Falling speed at the moment of landing.</param>
public readonly record struct Landed(Vector2 Position, float Speed);

/// <summary>The athlete grabbed a wall, ladder or rope.</summary>
/// <param name="Position">Where.</param>
public readonly record struct Grabbed(Vector2 Position);

/// <summary>The arms gave up on a climb.</summary>
/// <param name="Position">Where.</param>
public readonly record struct Exhausted(Vector2 Position);

/// <summary>A trick began.</summary>
/// <param name="Kind">Which trick.</param>
public readonly record struct TrickStarted(TrickKind Kind);

/// <summary>A trick was completed in the air.</summary>
/// <param name="Kind">Which trick.</param>
/// <param name="Points">Style points earned.</param>
/// <param name="Position">Where.</param>
/// <param name="IsNew">True the first time in the event: it also earns creativity.</param>
public readonly record struct TrickLanded(TrickKind Kind, float Points, Vector2 Position, bool IsNew);

/// <summary>The athlete landed in the middle of a trick.</summary>
/// <param name="Position">Where.</param>
public readonly record struct Stumbled(Vector2 Position);

/// <summary>A rock hit the athlete.</summary>
/// <param name="Position">Where.</param>
public readonly record struct HitByRock(Vector2 Position);

/// <summary>A fragile platform cracked under the athlete: it will fall soon.</summary>
/// <param name="Index">Which platform.</param>
public readonly record struct PlatformCracked(int Index);

/// <summary>A fragile platform fell.</summary>
/// <param name="Index">Which platform.</param>
public readonly record struct PlatformBroke(int Index);

/// <summary>The athlete is falling into the abyss and nothing can be done anymore.</summary>
/// <param name="Position">Where.</param>
public readonly record struct Plummeting(Vector2 Position);

/// <summary>The athlete fell off the course and returned to the last platform.</summary>
/// <param name="Position">Where the fall ended.</param>
/// <param name="PenaltySeconds">Seconds added to the clock.</param>
public readonly record struct Fell(Vector2 Position, float PenaltySeconds);

/// <summary>The athlete chose a station and starts setting up the board.</summary>
/// <param name="Risk">Which station.</param>
public readonly record struct SetupStarted(StationRisk Risk);

/// <summary>The board fell while being set up.</summary>
public readonly record struct BoardFell;

/// <summary>The board is ready and the ironing begins.</summary>
/// <param name="Stability">How stable the station is, from 0 to 1.</param>
public readonly record struct IroningStarted(float Stability);

/// <summary>Part of the garment burned.</summary>
/// <param name="Cells">How many cells.</param>
public readonly record struct ClothBurned(int Cells);

/// <summary>A jolt is about to come: lift the iron.</summary>
public readonly record struct JoltAnnounced;

/// <summary>A jolt happened.</summary>
/// <param name="Dodged">True if the iron was lifted in time.</param>
public readonly record struct Jolted(bool Dodged);

/// <summary>A pose was held until the end.</summary>
/// <param name="Kind">Which pose.</param>
/// <param name="Points">Style points earned.</param>
/// <param name="IsNew">True the first time in the event: it also earns creativity.</param>
public readonly record struct PoseHeld(PoseKind Kind, float Points, bool IsNew);

/// <summary>The event is over.</summary>
/// <param name="Result">Scores and statistics.</param>
public readonly record struct PerformanceOver(PerformanceResult Result);
