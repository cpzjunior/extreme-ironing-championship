# EI-01 Architecture

Core is pure C# with System.Numerics and no MonoGame reference; Scenes, UI, Rendering, Input, Audio, Localization and Settings depend on Core and never the reverse. The separation is by folder inside one project, enforced by review and by the fact that tests run Core without a graphics device.

Flow of one step: `PerformanceScene.Update` gets an `AthleteCommand` from an `IAthleteController` (`KeyboardAthleteController`, `MouseAthleteController`, `GamePadAthleteController` or `CpuController`), calls `Performance.Step(command, dt)`, and `Performance` publishes record-struct events (`Core/Events/PerformanceEvents.cs`) on an `IEventBus`. The scene subscribes in `Enter`, disposes in `Exit`, and turns events into sounds, floating messages and shake. Commands are intentions; Core enforces speeds, so the mouse has no advantage. Button meaning depends on the phase (`PerformancePhase`: Countdown, Approach, Setup, Ironing, Over).

`EventRules` is an immutable record with every number that differs between events. `RulesCatalog` builds it per scenery and for Freestyle; `Apply(EventModifier)` and `WithLength(CourseLength)` return modified copies. The simulation contains no branch on `Discipline`.

One seed determines the course (`CourseGenerator.Generate`), and a derived stream (`seed ^ 0x5EED`) determines the garment, the first tilt and the jolts. Same seed plus same commands gives an equal `PerformanceResult`. `ChampionshipProgress` stores the season seed and the player's `EventRecord`s; rival scores are recomputed with its own stable hash because `System.HashCode` is randomized per process. `WorldArt.Hash` gives stable decoration without storing state.

`IroningGame` is the hand-written composition root; `GameServices` carries the services; `SceneManager` applies scene switches at the start of the next update. `Renderer` draws on a 1280x720 render target scaled with letterboxing; `WorldCamera` converts world to screen. `JsonFileStore<T>` persists settings, championship and records, always calling a sanitizer after loading and never throwing on broken files; `SaveFolder.Find` picks the first writable folder (application data, home, temporary with the `saves.temporary` warning).

The world is drawn through `WorldCamera.Transform` (zoom 1.45 and roll at a station) with `Renderer.PushTransform` and `PopTransform`; the garment is drawn in cloth units through `IroningView.Transform` (scale 0.78), and `ScreenToCloth` and `ClothToScreen` are inverse conversions checked by a test. `Rendering/Atmosphere.cs` draws rain, snow, leaves, birds, traffic, lightning, jolts and the vignette as functions of index and time, with no particle storage and no effect on rules. Lightning is one fading flash with pauses of at least four seconds; the `VisualEffects` setting disables lightning, weather, shake and sway.

Images: `docs/media/images/ironing-wave.png` (the station and the world lean while a wave passes and the garment follows its own matrix).
