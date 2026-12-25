# EI-03 How-to recipes

Paths are relative to `src/ExtremeIroningChampionship/`. Menus list whole enums, so new values appear automatically; tests check that enum-derived text keys exist in every language.

* Garment: `GarmentKind`, `GarmentTraits.Of`, `IroningView.GarmentColor` and optional `DrawDetails`, `RulesCatalog.GarmentBonus`, texts `garment.X` and `garment.X.help`.
* Special rule: `EventModifier`, `EventRules.Apply` (returns `this with {...}`), `RulesCatalog.ModifierBonus`, texts `modifier.X` and `modifier.X.help`. `CourseTests` runs every modifier on every scenery.
* Scenery: `Scenery`, `RulesCatalog.ForScenery` and `SceneryBonus`, `SceneryPalette.Of`, `WorldArt` (layer, support, platform), `Atmosphere` (weather, jolt), `AmbienceSynth.Render`, `PerformanceHud.DrawAltitude`, texts `scenery.X` and `jolt.X`.
* Championship event: additionally `Discipline`, `RulesCatalog.For`, `ChampionshipProgress.PlaceNeeded`, `RivalCatalog.ExpectedScore`, texts `discipline.X` and `discipline.X.text`.
* Trick: `TrickKind`, `Performance.StepTrick`, `AthleteArt.Draw`, `StyleJudge.TechniquePoints` divisor (six techniques), text `trick.X`. Poses are analogous with `PoseKind` and `IroningStation.UpdatePose`.
* Rival: `RivalCatalog.All` ordered by skill, `ChampionshipProgress.PointsByPlace` (one entry per place), texts `rival.Id.intro`, `.win` (rival ahead) and `.lose`. Fictional people only.
* Text: same key and placeholders in the five JSON files, Latin-1 only. Language: new JSON plus `LanguageCatalog`; other scripts need new `.spritefont` regions.
* Screen: subclass `Scene`, build a `Menu`, switch with `Services.Scenes.Switch`; subscribe in `Enter`, dispose in `Exit`.
* Balance: `TestTools.SimulateMany(rules, skill, count)`; after physics, rules or CPU changes, refresh `RivalCatalog.ExpectedScore` (tolerance 6 points in `BalanceTests`).
* Capture: F2 writes a PNG to Pictures/Extreme Ironing Championship; F3 toggles an MP4 in Videos/Extreme Ironing Championship through an external ffmpeg on the PATH (`winget install Gyan.FFmpeg`, then reopen terminals and the IDE). Videos are silent. Killing the process can leave a broken MP4. Implementation: `Rendering/FrameCapture.cs`.
* Debug builds: F8 autopilot (`CpuController` with skill 0.9), F9 winning score, F10 losing score, all through the normal `PerformanceOver` event.
* Release: equal `<Version>` and `GameInfo.Version`, then `scripts/publish.ps1` (PowerShell 7.4+, copied unchanged from the skill); every desktop runtime by default (Windows, Linux and macOS, x64 and ARM64); packages (Windows `.zip`, Linux and macOS `.tar.gz`) in `artifacts/release/<version>/` with SHA-256 hashes; tag `v<version>`. `-Web` and `-Android` need platform projects that do not exist yet.

Images: `docs/media/images/video-forest.png` (cover of `docs/media/videos/video-20261224-203405.mp4`, a complete Forest event recorded with F3).
