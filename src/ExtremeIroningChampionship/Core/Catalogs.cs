namespace ExtremeIroningChampionship.Core;

/// <summary>The five disciplines of the championship, in the order they are contested.</summary>
public enum Discipline
{
    /// <summary>Branches and vines; the easy first event.</summary>
    Forest,

    /// <summary>Everything floats, and waves shake the board.</summary>
    Water,

    /// <summary>Long climbs with limited stamina and falling rocks.</summary>
    Rocky,

    /// <summary>Elevators, cranes and wind between the rooftops.</summary>
    Urban,

    /// <summary>The athlete chooses the place, the garment and the risks.</summary>
    Freestyle,
}

/// <summary>Where an event takes place. Freestyle borrows one of these.</summary>
public enum Scenery
{
    /// <summary>Tall trees.</summary>
    Forest,

    /// <summary>Boats, buoys and rafts.</summary>
    Water,

    /// <summary>A mountain face.</summary>
    Rocky,

    /// <summary>Rooftops of a big city.</summary>
    Urban,
}

/// <summary>How daring an ironing station is. Riskier stations are farther along the course.</summary>
public enum StationRisk
{
    /// <summary>First station: calm, but worth few difficulty points.</summary>
    Safe,

    /// <summary>Second station.</summary>
    Risky,

    /// <summary>Last station, at the end of the course: full difficulty points.</summary>
    Insane,
}

/// <summary>What has to be ironed.</summary>
public enum GarmentKind
{
    /// <summary>Small and forgiving.</summary>
    TShirt,

    /// <summary>Has stubborn creases that need steam.</summary>
    DressShirt,

    /// <summary>Delicate: heats up quickly.</summary>
    SilkDress,

    /// <summary>Stubborn and delicate at the same time.</summary>
    Tuxedo,
}

/// <summary>Special rules that can be added to an event.</summary>
public enum EventModifier
{
    /// <summary>No special rule.</summary>
    None,

    /// <summary>Strong wind on every jump.</summary>
    Gale,

    /// <summary>Rocks fall along every climb.</summary>
    RockStorm,

    /// <summary>Half of the climbing stamina.</summary>
    TiredArms,

    /// <summary>The iron heats the cloth much faster.</summary>
    TurboIron,

    /// <summary>Moon-like jumps: high, long and slow.</summary>
    LowGravity,

    /// <summary>Gale, rocks, tired arms and turbo iron together.</summary>
    Chaos,
}

/// <summary>Maneuvers that can be done in the air.</summary>
public enum TrickKind
{
    /// <summary>Spin with the board (no direction held).</summary>
    BoardSpin,

    /// <summary>Somersault (up held).</summary>
    Somersault,

    /// <summary>Surfing on the board (down held).</summary>
    BoardSurf,
}

/// <summary>Poses that can be struck while the iron is on the cloth.</summary>
public enum PoseKind
{
    /// <summary>One arm to the sky (no direction held).</summary>
    OneArm,

    /// <summary>Standing on one leg (up held).</summary>
    Flamingo,

    /// <summary>A deep bow to the judges (down held).</summary>
    Bow,
}

/// <summary>Length of the course.</summary>
public enum CourseLength
{
    /// <summary>About two thirds of a championship course.</summary>
    Short,

    /// <summary>Same as in the championship.</summary>
    Normal,

    /// <summary>For patient athletes.</summary>
    Long,
}
