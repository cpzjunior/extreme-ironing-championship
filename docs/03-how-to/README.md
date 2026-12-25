| 🇺🇸 [en](README.md) | 🇧🇷 [pt-BR](README.pt-BR.md) | 🤖 [ai](README.ai.md) |
|---|---|---|

# 3. How-to recipes

Paths are relative to `src/ExtremeIroningChampionship/`.

## Add a garment

1. Add a value to `GarmentKind` in `Core/Catalogs.cs`.
2. Describe it in `GarmentTraits.Of` (`Core/Cloth.cs`): stubborn share, heat rate and smooth rate.
3. Give it a color in `IroningView.GarmentColor` and, if you want, details in `DrawDetails`.
4. Set its Freestyle bonus in `RulesCatalog.GarmentBonus`.
5. Add `garment.<Name>` and `garment.<Name>.help` to the five language files.

The menus list the whole enum, so the garment appears by itself.

## Add a special rule

1. Add a value to `EventModifier`.
2. Say what changes in `EventRules.Apply`:

```csharp
EventModifier.Gale => this with { Wind = Wind + 260f, Wobble = Wobble + 0.15f },
```

3. Add `modifier.<Name>` and `modifier.<Name>.help`.

The course tests run every modifier on every scenery, so they already check that your rule leaves the
courses possible.

## Add a place

1. Add a value to `Scenery` and its rules to `RulesCatalog.ForScenery`.
2. Add its colors to `SceneryPalette.Of`.
3. Draw it in `WorldArt`: distant layer, support and platform. Give it weather and a jolt in `Atmosphere`, a
   sound in `AmbienceSynth.Render` and an altitude in `PerformanceHud.DrawAltitude`.
4. Add `scenery.<Name>` and `jolt.<Name>` (the warning of its jolts).

For a new championship event, add also a value to `Discipline`, a line to `RulesCatalog.For`, the place
needed in `ChampionshipProgress.PlaceNeeded`, the averages in `RivalCatalog.ExpectedScore` and the
texts `discipline.<Name>` and `discipline.<Name>.text`.

## Add a trick

1. Add a value to `TrickKind`.
2. Choose the command for it in `Performance.StepTrick`.
3. Animate it in `AthleteArt.Draw`.
4. Add `trick.<Name>` to the languages.

`StyleJudge.TechniquePoints` divides the 15 creativity points by six techniques: with a seventh, change
the divisor.

## Add a rival

Add a line to `RivalCatalog.All`, in order of skill, and the lines `rival.<Id>.intro`, `.win` (the rival
finished ahead) and `.lose`. `ChampionshipProgress.PointsByPlace` needs one more number, because there is
one more place. Use invented people only.

## Add a text or a language

A text needs the same key in `en`, `pt-BR`, `es`, `it` and `de`. The tests fail if a key or a `{0}` is
missing, or if a character is not in the fonts.

For a language, create `Content/Lang/<code>.json` and register it in `LanguageCatalog`. Characters outside
Latin-1 also need new regions in the `.spritefont` files.

## Add a screen

Inherit from `Scene`, build a `Menu` in the constructor and switch with `Services.Scenes.Switch(...)`.
`MainMenuScene` is the shortest example. If it subscribes to events, do it in `Enter` and dispose in
`Exit`.

## Simulate the balance

`TestTools.SimulateMany` plays as many events as you want:

```csharp
var results = TestTools.SimulateMany(RulesCatalog.For(Discipline.Urban), skill: 0.5f, count: 100);
var average = results.Average(r => r.Score.Total);
```

After changing the physics, the rules or the CPU, compare the averages with
`RivalCatalog.ExpectedScore`. A test fails when they are more than 6 points apart.

## Screenshots and videos

- **F2** saves a 1280x720 PNG to `Pictures/Extreme Ironing Championship/`.
- **F3** starts and stops an MP4 in `Videos/Extreme Ironing Championship/`. A red dot blinks while
  recording; it does not appear in the video.

This is what a recording looks like (click to open the video):

[![Cover of the Forest video](../media/images/video-forest.png)](../media/videos/video-20261224-203405.mp4)

Videos need ffmpeg on the `PATH`. On Windows: `winget install Gyan.FFmpeg`, then reopen the terminal and
the IDE, because they keep the old `PATH`. Stop with F3 or by closing the window. Killing the process
with the debugger's Stop button can leave a broken file.

The videos are silent: MonoGame does not expose the mixed audio. For a trailer with sound, use a
program such as OBS Studio.

## Debug keys

Debug builds (the default of `dotnet run`) have three keys during an event:

| Key | What it does |
|---|---|
| F8 | Autopilot: the CPU plays; press again to take over |
| F9 | Ends the event with a winning score |
| F10 | Ends the event with a losing score |

## Publish a release

`scripts/publish.ps1` builds the packages players download. It runs on PowerShell 7.4+
(Windows, Linux or macOS):

1. Change the version in **two** places: `<Version>` in `ExtremeIroningChampionship.csproj` and
   `GameInfo.Version` (shown on the menu). The script stops if they disagree.
2. Run `./scripts/publish.ps1` from the repository root. It runs the tests, publishes a
   self-contained Release build per system (players do not need .NET) and packs each one into
   `artifacts/release/<version>/`.
3. Create the `v<version>` tag (for example `v1.1.0`) on GitHub and attach the packages to the release.

The default is every desktop system MonoGame supports: Windows, Linux and macOS, each for x64
and ARM64. Choose fewer with `-Runtimes win-x64, linux-x64`. Release builds do not include the
debug keys (F9/F10). Windows packages are `.zip`; Linux and macOS ones are `.tar.gz`, which
keeps the permission to run the game. The macOS build is not notarized by Apple, so on the
first launch the player has to allow it in the system's privacy and security settings.

The script comes from the skill and finds the project, the name and the version by itself. Its
`-Web` and `-Android` switches need a project for that platform, which this game does not have
yet.
