# EI-02 Game loop and physics

Fixed 1/60 s step (`IsFixedTimeStep`), scene delta capped at 1/30 s, exponential smoothing for run speed, camera and iron so results do not depend on step size.

Movement constants in `Core/Athlete.cs`: run 270, jump 620, gravity 1600 (times `EventRules.GravityScale`), terminal 800, climb 150 units/s. A full jump rises 120 units, lasts 0.775 s and covers about 209 units. Forgiveness in `Core/Performance.cs` and `Athlete.EdgeGrace`: coyote time 0.10 s, jump buffer 0.12 s, edge grace 10 units, jump cut to 45% of the upward speed when released. Tricks take 0.42 s and must finish in the air; otherwise the athlete stumbles (0.45 s dazed, -1 style).

Platforms are one-way. Landing is a swept test: feet above the surface before the step and at or below it after, using the platform's position at both times. A standing athlete is carried by the platform's displacement. Falling 380 units below the last solid platform (`PlummetDistance`) removes control and landing; at 720 units (`FallDistance`) the athlete respawns on that platform and the clock gains 3 s. A climber on a floating platform may be slightly below the ladder's end, so climbing only lets go at the bottom when moving down.

`Platform.LeftAt(time)`, `Climbable.RockAt(time)` and `Weather.WindAt(time, strength)` are pure functions, which removes drift and allows prediction by the CPU.

`CourseGenerator` chains Jump, Climb and Rope links; gaps are `GapFactor` times `Athlete.JumpReach(rise)`, up to 25% gentler at the start. Climbs and ropes only start from still platforms; stations are 340 units wide, at 50%, 75% and 100% of the links, and never travel. `FairRockPeriod(wanted, height)` = max(wanted, (height + body + rock radius) / 380 + height / 150 + 1 s). Stamina drains 1/`StaminaSeconds` per second while climbing, half while hanging, and `MinimumStamina` 2.6 s exceeds the tallest climb (340 / 150 = 2.27 s).

`BoardSetup` is a damped inverted pendulum (fall 2.2, push 5.5, damping 1.4) shaken by two sines scaled by wobble; it ends after 3 s within ±0.25 tilt; stability = level time / total time - 0.25 per fall, from 0.2 to 1.

`Cloth` is a 16x10 grid of 40-unit cells with crease, heat, stubborn and burned values; quality = smoothness - 2.5 x burned share. `IroningStation` moves the iron (430 units/s, drift scaled by wobble x (1 - 0.6 x stability)), manages 3.5 s of steam, 0.9 s poses that require a pressed iron, and jolts announced 0.9 s ahead.

Fragile platforms crack on landing, fall after `CrumbleSeconds` 1.2 and return after `RebuildSeconds` 3.4 (both from the crack); `IPerformanceView.CrackedFor(index)` exposes the state. Generator rules: never a station, never after a climb or rope, never two in a row, and the next platform is still, solid and reached by a plain jump. `FragileChance`: Forest 0, Water 0.3, Rocky 0.4, Urban 0.35, Freestyle at least 0.25. Wind is multiplied by `Weather.HeightFactor(y)`, from 1 to 1.5 at 1200 units above the start.

Images: `docs/media/images/rocky-falling-rock.png` (a rock about to hit a climber); `docs/media/images/water-fragile-platform.png` (a fragile platform falling, with a dashed line where it will return).
