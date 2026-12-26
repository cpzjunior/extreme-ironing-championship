# AI Index

Machine-oriented semantic index for retrieval agents.

## About the Project

Extreme Ironing Championship: Flat Out Peril is a single-player 2D sports and adventure game written in C# with MonoGame (DesktopGL, .NET 10). It is a didactic game built with the skill create-didactic-monogame (https://github.com/cpzjunior/skills/tree/main/game-development/create-didactic-monogame), so its code is fully documented and its documentation explains design decisions, not only usage.

An event has three phases: a side-view platforming course (run, variable jump, ladders, ropes, moving platforms, fragile platforms, falling rocks, wind that grows with height, stamina, air tricks), a board setup minigame (inverted pendulum) and an ironing minigame (a 16x10 grid with creases, heat, burns, steam, poses and announced jolts). Five scores add up to 100: quality 40, difficulty 20, style 15, creativity 15, time 10. The championship has five disciplines (Forest, Water, Rocky, Urban, Freestyle) and seven named rivals; quick events allow any scenery, garment, length and modifier.

The game implements the concept "Extreme Ironing Championship: Flat Out Peril" from the project-ideas repository: https://github.com/cpzjunior/project-ideas/tree/main/game-concepts/beginner/extreme-ironing-championship-flat-out-peril

## Project Facts

* Build and run: `dotnet run --project src/ExtremeIroningChampionship`. Tests: `dotnet test`.
* Solution: `ExtremeIroningChampionship.sln` with one game project and one xUnit project (`tests/ExtremeIroningChampionship.Tests`).
* Shared build rules in `Directory.Build.props`: net10.0, nullable enabled, implicit usings disabled, warnings as errors. The game project generates XML documentation, so every public member needs a `/// <summary>` (CS1591).
* Layer rule: `Core/` is pure C# (System.Numerics) and never references MonoGame. Scenes, UI, Rendering, Input, Audio, Localization and Settings may depend on Core.
* Entry points: `IroningGame.cs` (composition root), `Core/Performance.cs` (one event), `Core/EventRules.cs` (`EventRules` record and `RulesCatalog`), `Core/Course.cs` (platforms, climbables, `CourseGenerator`, `Weather`), `Core/Cloth.cs`, `Core/BoardSetup.cs`, `Core/IroningStation.cs`, `Core/Scoring.cs`, `Core/Championship/`, `Scenes/PerformanceScene.cs`.
* Coordinates: one world unit is one pixel of the 1280x720 virtual screen; Y points down; the start is at (0, 0); `Rendering/WorldCamera.cs` converts to the screen.
* Physics: fixed 1/60 s step; run 270, jump 620, gravity 1600, terminal speed 800, climb 150 units/s; platforms are one-way with a swept landing test; moving platforms, rocks and wind are pure functions of time.
* Fragile platforms (`Platform.IsFragile`, `EventRules.FragileChance`) fall 1.2 s after landing and return 3.4 s after cracking; none in Forest; what follows one is always still, solid and one jump away. Falls end 720 units below the last solid platform.
* Atmosphere (`Rendering/Atmosphere.cs`) is stateless and purely visual; the `VisualEffects` setting turns off shake, sway, lightning and weather. Ambient loops: `Audio/AmbienceSynth.cs` and `Audio/AmbienceService.cs`.
* Creativity counts six techniques (`TechniquesShown` in `Core/Scoring.cs`), drawn by `Rendering/TechniqueIcons.cs` on the display and the result screen.
* Every course has one route and three stations; `CourseGenerator.FairRockPeriod` guarantees a climbing window between rocks.
* Rival scores come from averages measured with CPU events (`RivalCatalog.ExpectedScore`), kept in sync by `BalanceTests`.
* Saves (`JsonFileStore<T>`, sanitized on load) in the folder chosen by `SaveFolder.Find` (application data, else home, else temporary with an on-screen warning): settings.json, championship.json (seed plus player scores only), records.json.
* Code, comments and XML documentation are in English. Human documentation exists in en and pt-BR (`README.pt-BR.md`).
* Game texts live in `src/ExtremeIroningChampionship/Content/Lang/{en,pt-BR,es,it,de}.json`; tests enforce equal keys, equal placeholders, enum-derived keys and Latin-1 characters.
* Platforms: desktop (`src/ExtremeIroningChampionship`), browser (`src/ExtremeIroningChampionship.Web`) and Android (`src/ExtremeIroningChampionship.Android`) share the source files; differences are behind `Platforms/IGamePlatform.cs`. The last two are not in the solution and need .NET workloads. With touch, menus draw a directional pad, a confirm and a back button (`Rendering/TouchLayout.cs`, `UI/Menu.cs`) and a tap only selects a row; a second tap activates it. `IGamePlatform.Quit` closes the game (Android asks first and ends its process, because MonoGame's `Exit` only sends it to the background). During an event, `Input/TouchAthlete.cs` turns fingers into `AthleteCommand` (floating stick `Input/TouchStick.cs` snapped to eight directions, one set of buttons per phase, iron offset from the finger) and `Rendering/TouchArt.cs` draws the buttons; `ControlScheme.Touch` is offered in the browser and on Android only.
* Debug builds: F8 toggles a CPU autopilot, F9 forces a win, F10 forces a loss.
* F2 saves a PNG screenshot and F3 starts and stops a silent MP4 recording (needs ffmpeg on the PATH), in Debug and Release builds.
* Releases: `scripts/publish.ps1` (PowerShell 7.4+) checks that `<Version>` matches `GameInfo.Version`, runs the tests and writes one self-contained package per runtime (Windows, Linux and macOS, x64 and ARM64) to `artifacts/release/<version>/`.
* License: MIT (`LICENSE`). Contribution rules for agents: `CONTRIBUTING.ai.md`; for humans: `CONTRIBUTING.md` and `CONTRIBUTING.pt-BR.md`.

## Media

Screenshots are 1280x720 PNG files with the English interface. Videos are silent 60 fps MP4 files recorded in a Debug build.

* `docs/media/images/main-menu.png`: Main menu.
* `docs/media/images/forest-trick.png`: Forest: the first trick earns creativity.
* `docs/media/images/water-fragile-platform.png`: Water: a fragile platform falls behind the athlete.
* `docs/media/images/rocky-falling-rock.png`: Rocky: a rock is about to hit the climber.
* `docs/media/images/urban-rooftops.png`: Urban: rooftops, rain and wind.
* `docs/media/images/ironing-wave.png`: Ironing while a wave hits the station.
* `docs/media/images/result.png`: The five scores and the ranking.
* `docs/media/images/championship.png`: The season and the overall table.
* `docs/media/images/freestyle-setup.png`: Building the performance in the Freestyle final.
* `docs/media/videos/video-20261224-203405.mp4`: Forest: a complete event, from the course to the judges (1:15). Cover: `docs/media/images/video-forest.png`.
* `docs/media/videos/video-20261224-203529.mp4`: Water: the course in the storm (0:34). Cover: `docs/media/images/video-water.png`.
* `docs/media/videos/video-20261224-203730.mp4`: Rocky: the climb among falling rocks (1:01). Cover: `docs/media/images/video-rocky.png`.

## Content Index

Each entry provides `slug` (canonical chapter identifier), `topics` (retrieval terms), `thesis` (central idea) and `source` (path). Open the chapter `README.ai.md` for deeper context.

---

EI-01 slug: architecture topics: game-architecture, monogame, csharp, layering, pure-core, dependency-rule, composition-root, event-bus, strategy-pattern, command-pattern, state-machine, records, data-driven-rules, virtual-screen, camera, transform-matrix, atmosphere, photosensitivity, seeded-randomness, persistence thesis: pure rules in Core are separated by folder from presentation; one command type serves keyboard, mouse, gamepad and CPU; every difference between events is a value in a record, so the simulation has no discipline-specific branches.
source: docs/01-architecture/README.ai.md

EI-02 slug: physics topics: game-loop, fixed-time-step, exponential-smoothing, variable-jump, coyote-time, jump-buffer, one-way-platforms, swept-collision, moving-platforms, pure-functions-of-time, fragile-platforms, abyss, course-generation, reachability, fair-hazards, stamina, inverted-pendulum, heat-grid, jolts thesis: movement forgives human timing, landing compares positions before and after the step, hazards are functions of time so fairness can be proven, and the two station minigames are a pendulum and a grid.
source: docs/02-physics/README.ai.md

EI-03 slug: how-to topics: add-scenery, add-garment, add-modifier, add-trick, add-rival, add-text, add-language, add-scene, simulate-balance, screenshot, video, ffmpeg, publish-release thesis: common changes are recipes over a few known files, checked by tests.
source: docs/03-how-to/README.ai.md

EI-04 slug: championship topics: scoring, risk-reward, diminishing-returns, qualification, points-table, rivals, skill-model, seed-based-save, retries, freestyle, balance-simulation, cpu-profile, debug-mode thesis: farther stations trade time and stability for difficulty points; rivals use score averages measured with CPU events; simulation of thousands of events tunes the difficulty and found two impossible situations.
source: docs/04-championship/README.ai.md

EI-05 slug: audio topics: procedural-audio, sound-synthesis, oscillators, sample-and-hold-noise, envelope, pcm-16-bit, music-composition, c-major-pentatonic, low-pass-filter, listening-comfort, ambient-loops, heartbeat thesis: every effect is one line of synthesis parameters and the menu music is an original 116 BPM C major march described as data and protected by tests.
source: docs/05-audio/README.ai.md
