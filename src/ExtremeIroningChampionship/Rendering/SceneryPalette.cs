using Microsoft.Xna.Framework;
using ExtremeIroningChampionship.Core;

namespace ExtremeIroningChampionship.Rendering;

/// <summary>Colors of a scenery.</summary>
/// <param name="SkyTop">Top of the sky.</param>
/// <param name="SkyBottom">Horizon.</param>
/// <param name="Far">Distant shapes.</param>
/// <param name="Near">Closer shapes.</param>
/// <param name="Surface">Top edge of the platforms.</param>
/// <param name="Body">Body of the platforms.</param>
/// <param name="Support">Trunks, poles and walls behind the platforms.</param>
/// <param name="Climb">Ladders, holds and ropes.</param>
public sealed record SceneryPalette(
    Color SkyTop,
    Color SkyBottom,
    Color Far,
    Color Near,
    Color Surface,
    Color Body,
    Color Support,
    Color Climb)
{
    /// <summary>Palette of a scenery.</summary>
    /// <param name="scenery">The scenery.</param>
    public static SceneryPalette Of(Scenery scenery) => scenery switch
    {
        Scenery.Water => new SceneryPalette(
            new Color(92, 176, 226), new Color(214, 240, 246), new Color(132, 192, 214), new Color(38, 124, 168),
            new Color(238, 206, 150), new Color(168, 92, 58), new Color(120, 70, 48), new Color(226, 200, 140)),
        Scenery.Rocky => new SceneryPalette(
            new Color(112, 150, 196), new Color(250, 214, 176), new Color(156, 150, 172), new Color(118, 104, 118),
            new Color(214, 196, 174), new Color(134, 112, 100), new Color(102, 88, 86), new Color(240, 176, 70)),
        Scenery.Urban => new SceneryPalette(
            new Color(52, 48, 98), new Color(240, 140, 110), new Color(96, 76, 124), new Color(58, 50, 92),
            new Color(196, 204, 220), new Color(92, 98, 122), new Color(62, 64, 90), new Color(250, 204, 80)),
        _ => new SceneryPalette(
            new Color(128, 200, 226), new Color(230, 246, 214), new Color(150, 200, 160), new Color(84, 150, 100),
            new Color(120, 190, 84), new Color(126, 84, 54), new Color(98, 66, 46), new Color(70, 150, 70)),
    };
}
