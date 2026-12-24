using System;
using ExtremeIroningChampionship.Core;

namespace ExtremeIroningChampionship.Settings;

/// <summary>Last choices made on the quick event screen, saved with the settings.</summary>
public sealed class QuickEventSettings
{
    /// <summary>Where the event takes place.</summary>
    public Scenery Scenery { get; set; } = Scenery.Forest;

    /// <summary>What to iron.</summary>
    public GarmentKind Garment { get; set; } = GarmentKind.TShirt;

    /// <summary>Length of the course.</summary>
    public CourseLength Length { get; set; } = CourseLength.Normal;

    /// <summary>Special rule.</summary>
    public EventModifier Modifier { get; set; } = EventModifier.None;

    /// <summary>Turns the choices into rules.</summary>
    public EventRules ToRules() =>
        (RulesCatalog.ForScenery(Scenery) with { Garment = Garment }).WithLength(Length).Apply(Modifier);

    /// <summary>Replaces unknown values, for example from a newer version of the game.</summary>
    public void Sanitize()
    {
        Scenery = Enum.IsDefined(Scenery) ? Scenery : Scenery.Forest;
        Garment = Enum.IsDefined(Garment) ? Garment : GarmentKind.TShirt;
        Length = Enum.IsDefined(Length) ? Length : CourseLength.Normal;
        Modifier = Enum.IsDefined(Modifier) ? Modifier : EventModifier.None;
    }
}
