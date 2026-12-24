using System;
using ExtremeIroningChampionship.Core;

namespace ExtremeIroningChampionship.Scenes;

/// <summary>Everything <see cref="PerformanceScene"/> needs to run an event and leave it.</summary>
/// <param name="Rules">Rules of the event.</param>
/// <param name="Seed">Seed of the course.</param>
/// <param name="Caption">Name shown at the start (already translated).</param>
/// <param name="Next">Builds the scene to show after the event.</param>
/// <param name="Quit">Builds the scene to show when the player leaves from the pause menu.</param>
public sealed record PerformanceSetup(
    EventRules Rules,
    int Seed,
    string Caption,
    Func<PerformanceResult, IScene> Next,
    Func<IScene> Quit);
