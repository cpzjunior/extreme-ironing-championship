namespace ExtremeIroningChampionship.Core.Controllers;

/// <summary>How good a CPU athlete is. All values come from a single skill number.</summary>
/// <param name="Target">Station it aims for.</param>
/// <param name="JumpError">How far from the ideal point it may jump, in units.</param>
/// <param name="ReactionSeconds">Delay before reacting to rocks, tilts and jolts.</param>
/// <param name="TrickChance">Chance of trying a trick on each jump.</param>
/// <param name="DodgeChance">Chance of lifting the iron when a jolt is announced.</param>
/// <param name="IronPace">Speed of the ironing strokes, from 0 to 1.</param>
/// <param name="TargetSmoothness">Smoothness at which it calls the judges.</param>
/// <param name="StopChance">Chance of stopping for a moment between strokes with the iron down (scorches).</param>
public sealed record CpuProfile(
    StationRisk Target,
    float JumpError,
    float ReactionSeconds,
    float TrickChance,
    float DodgeChance,
    float IronPace,
    float TargetSmoothness,
    float StopChance)
{
    /// <summary>Builds a profile from a skill between 0 (first day) and 1 (world class).</summary>
    /// <param name="skill">The skill.</param>
    /// <param name="target">Station to aim for; by default the skill decides.</param>
    public static CpuProfile FromSkill(float skill, StationRisk? target = null) => new(
        target ?? (skill < 0.35f ? StationRisk.Safe : skill < 0.7f ? StationRisk.Risky : StationRisk.Insane),
        JumpError: 150f - 135f * skill,
        ReactionSeconds: 0.45f - 0.35f * skill,
        TrickChance: 0.12f + 0.7f * skill,
        DodgeChance: 0.25f + 0.7f * skill,
        IronPace: 0.4f + 0.35f * skill,
        TargetSmoothness: 0.55f + 0.4f * skill,
        StopChance: 0.3f * (1f - skill));
}
