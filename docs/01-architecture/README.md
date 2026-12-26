| 🇺🇸 [en](README.md) | 🇧🇷 [pt-BR](README.pt-BR.md) | 🤖 [ai](README.ai.md) |
|---|---|---|

# 1. Architecture

## The one rule

`Core/` contains the game and does not know that MonoGame exists. Everything else may depend on
Core; Core depends on nothing but .NET.

```
Scenes  UI  Rendering  Input  Audio  Localization  Settings
   \     \      |        |      |         |          /
    `-----`-----+--------+------+---------+---------'
                         v
                       Core          rules, physics, CPU, championship, events
```

It is the same idea as keeping business rules out of the web framework. The benefit shows up
quickly: a test plays a whole event in a few milliseconds, without a window, and the balance
tests play hundreds of them on every run.

## One event, from the button to the sound

1. `PerformanceScene.Update` asks an `IAthleteController` for an `AthleteCommand`.
2. `Performance.Step(command, dt)` applies the rules and moves everything.
3. When something happens, it publishes an event, such as `TrickLanded`.
4. The scene, which subscribed in `Enter`, plays a sound and shows a message.

```csharp
On<TrickLanded>(trick => Announce(SoundCue.Trick,
    $"{Text.Get($"trick.{trick.Kind}")} {Points(trick.Points)}", AboveAthlete(trick.Position), good: true));
```

`Performance` does not know that sounds exist. Subscriptions are disposed in `Exit`, otherwise a
finished scene would keep reacting.

## One command for everybody

The keyboard, the mouse, the gamepad, the fingers and the CPU return the same small record:

```csharp
public readonly record struct AthleteCommand(
    Vector2 Move, bool JumpPressed, bool JumpHeld, bool TrickPressed,
    bool ActionPressed, bool ActionHeld, bool FinishPressed);
```

A command is an intention, never a result. The mouse says "towards there", not "the iron is
there", so it obeys the same top speed as the arrow keys. The same button also means different
things in each phase (jump on the course, steam at the board), and only the rules decide which.

## Differences are data

The disciplines differ in wind, stamina, rocks, moving platforms and more. All of it lives in the
record `EventRules`:

```csharp
Scenery.Rocky => new EventRules
{
    Links = 18, GapFactor = 0.68f, ClimbChance = 0.42f, StaminaSeconds = 3.6f, RockPeriod = 4.2f, ...
},
```

Special rules are transformations with `with`, and they combine. Chaos is just four of them in a
row. The simulation never asks "is this Rocky?": it only reads numbers. A new variant is a new
entry, not a new branch in five places.

## Randomness has a seed

The course, the garment and the jolts come from one seed. The same seed and the same commands
always give the same result, which makes bugs repeatable and saves tiny: a season is a seed and up
to five scores. The rivals' results are calculated again when needed.

`string.GetHashCode` and `System.HashCode` change every time a program starts, so
`ChampionshipProgress` mixes its own seeds. Decoration has a similar trap: a `Random` inside `Draw`
would give a different picture every frame, so `WorldArt.Hash` turns an index into a stable number.

## Composition root and scenes

`IroningGame.LoadContent` creates every service once and hands them over in `GameServices`. There is
no container and there are no global variables: with a dozen objects, reading the constructor calls
is the simplest documentation.

`SceneManager` is a state machine with a deferred switch. A scene may ask for another one in the
middle of its own `Update`; the change happens at the start of the next frame.

## One game, several platforms

`Platforms/IGamePlatform.cs` lists everything that changes between systems: where the saves go,
whether the game can quit and which controls exist. Scenes ask it questions
("can I quit?") and never check which system they run on.

| Project | Platform class | Saves | Left out |
|---|---|---|---|
| `src/ExtremeIroningChampionship` | `DesktopPlatform` | Files | — |
| `src/ExtremeIroningChampionship.Web` | `WebPlatform` | The browser's `localStorage` | Captures, "Quit" |
| `src/ExtremeIroningChampionship.Android` | `AndroidPlatform` | Files of the app | Captures, window options |

The web and Android projects include the source files of the desktop project, instead of
referencing a library, because each one compiles against a different MonoGame package.

Touch is one more controller. `TouchAthlete` receives fingers and returns the same `AthleteCommand` as
the keyboard, so it can be tested without a phone: one test plays whole events with fingers only.
`TouchLayout` says where each button is, for both the drawing and the input. Three decisions matter:

- **Each phase has its own buttons**, because a screen has room for few of them.
- **A finger keeps the control it landed on**, and does not count in the next phase. Otherwise, the finger
  that balanced the board would burn the garment.
- **The stick has eight directions**, like the arrow keys. The jumps are measured for full speed, and a half
  pushed stick would fall short.

## Virtual screen

Everything is drawn at 1280x720 into a render target and then scaled with black bars. Scenes never
see the size of the window. Captures read this target, so they always have the same size.

The world is also drawn with a **matrix** (`WorldCamera.Transform`). At a station, the camera comes closer
and the picture sways, but no drawing code knows about it: everything is drawn straight, and the matrix
changes the result. The garment uses the same trick. `IroningView` works in cloth units, and one matrix
puts it on the screen. The mouse needs the opposite conversion, which a test compares with the first one.

![The station leans while a wave passes; the garment stays aligned with its own matrix](../media/images/ironing-wave.png)

## Atmosphere without a particle list

`Atmosphere` draws rain, snow, leaves, birds, traffic and lightning. None of them is stored anywhere. Each
drop calculates its place from its index and the time, and wraps around when it leaves the screen:

```csharp
var y = Wrap(hash / 1400 % 860 + time * speed - origin.Y, 860f) - 70f;
```

Nothing is created, updated or removed, and the camera moving is just another subtraction. It is all in
`Rendering/` because it changes no rule: turning it off never changes a score.

Two limits protect people. The lightning is a single flash that fades, at least four seconds apart, because
fast flashes can hurt people with photosensitive epilepsy. And one option turns off flashes, shake, sway and
weather for anybody who gets sick with motion.

## Saves

`JsonFileStore<T>` writes readable JSON to the application data folder. Loading always ends in
`Sanitize`, because a file can be edited, damaged or come from another version. A broken file gives
fresh values, never a crash. If the application data folder is missing or read-only, `SaveFolder` tries
the home folder and then a temporary one, and in that last case the game shows a warning.
