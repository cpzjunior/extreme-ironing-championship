# EI-04 Championship design

Scoring (`Core/Scoring.cs`): quality 40 x `Cloth.Quality`; difficulty by station (Safe 8, Risky 14, Insane 20, times `StationDifficultyScale` plus `DifficultyBonus`, capped at 20); style up to 15; creativity 2.5 per different technique (three tricks, three poses); time 10 until `ParSeconds`, then linear to 0 at `LimitSeconds`. Difficulty and time are multiplied by min(1, 2 x smoothness), so setting up and leaving is not a strategy. Tricks start at 2.5 points and poses at 2, halved at every repetition; a dodged jolt gives 0.5; a stumble costs 1. Without a station only style and creativity count.

Stations at 50%, 75% and 100% of the links are a push-your-luck choice: wobble x 0.7, 1, 1.35 and jolt interval divided by 0.8, 1, 1.2.

Season (`Core/Championship/`): eight athletes, points 10-8-6-5-4-3-2-1, places needed 6, 6, 5, 5 and any for Freestyle. Failing repeats the event with a new course seed and new rival scores (`Attempt` is part of both seeds). Ties favor the player. The champion is first in `Standings()` (points, then score sum). `TitleCounted` prevents double titles. Quitting from the pause menu does not count as an attempt.

Rivals are records (id, name, skill 0-1, favorite discipline worth +0.1 skill, consistency). `RivalCatalog.ScoreOf` interpolates measured CPU averages and adds a triangular random spread of 9 - 6 x consistency points. `BalanceTests` keeps table and simulation within 6 points.

Measured averages of 60 CPU events, skills 0, 0.25, 0.5, 0.75, 1: Forest 42, 54, 76, 93, 98; Water 43, 56, 78, 92, 98; Rocky 41, 52, 75, 91, 98; Urban 36, 54, 75, 90, 97; Freestyle (Rocky, SilkDress, Gale) 38, 54, 74, 88, 95. `CpuProfile.FromSkill` picks Safe below 0.35, Risky below 0.7, Insane otherwise.

A completion simulation of 12,600 events (4 sceneries x 7 modifiers x 3 skills x 150 seeds, target Insane) first left 27% unfinished and exposed two real defects: rock periods shorter than a climb (fixed by `FairRockPeriod`) and ladders released immediately on bobbing platforms (fixed in `Performance.StepClimb`). After the fixes all 12,600 finished, and again after fragile platforms were added. Human difficulty and fun were not measured by simulation.

Creativity feedback: `StyleJudge.Techniques` is a `TechniquesShown` bit set (tricks first, then poses), copied into `PerformanceResult.Techniques`. `TrickLanded.IsNew` and `PoseHeld.IsNew` mark the first time. The display shows six icons (filled when done, ring when missing) and the command of the first technique missing in the phase, adapted to the control scheme; the result card shows the same icons. Commands: X, Up + X, Down + X give Board spin, Somersault, Board surf in the air and Arm to the sky, Flamingo, Bow at the board.

Images: `docs/media/images/result.png` (the five scores, total and ranking); `docs/media/images/championship.png` (season screen with events and overall table); `docs/media/images/freestyle-setup.png` (Freestyle choices with their difficulty bonus).
