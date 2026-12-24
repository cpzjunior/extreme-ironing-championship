namespace ExtremeIroningChampionship.Core.Controllers;

/// <summary>
/// Strategy that decides what the athlete does: keyboard, mouse, gamepad or CPU. The
/// performance treats them all the same and enforces the same limits.
/// </summary>
public interface IAthleteController
{
    /// <summary>Returns the command for the next step.</summary>
    /// <param name="view">Read-only view of the event.</param>
    /// <param name="deltaSeconds">Step duration.</param>
    AthleteCommand GetCommand(IPerformanceView view, float deltaSeconds);
}
