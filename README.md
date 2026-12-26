| 🇺🇸 [en](README.md) | 🇧🇷 [pt-BR](README.pt-BR.md) | 🤖 [ai](README.ai.md) |
|---|---|---|

# Extreme Ironing Championship: Flat Out Peril

A sports and adventure game built with MonoGame (C#/.NET). Run, jump and climb to an absurd
place with a board on your back, set it up, and iron a garment while waves, tremors and gusts
do their best to ruin it. Five judges score the result, and seven rivals want your title.

This is a **didactic game**, built with the skill
[create-didactic-monogame](https://github.com/cpzjunior/skills/tree/main/game-development/create-didactic-monogame):
the code is fully documented, and the [documentation](#learn-from-the-code) explains how and why
it is built this way.

## Features

- **Three phases per event:** an athletic course, a balancing act to set up the board, and the
  ironing itself.
- **Choose your risk:** every course has three stations (Safe, Risky, Insane). The farther one
  is worth more, but it shakes more and costs time.
- **Tricks and poses:** three maneuvers in the air and three poses at the board. Variety pays:
  each repetition is worth half, and six icons show which techniques are still missing.
- **Ironing with consequences:** the cloth heats up and burns, blue crosses need steam, and an
  iron that is not lifted before a jolt slips.
- **A sense of danger:** an abyss with an altimeter, storms, snow and rain, platforms that crack
  and fall, a board that sways, wind and heartbeats. Everything visual can be calmed down in the
  options.
- **World championship:** Forest, Water, Rocky, Urban and a Freestyle final where you choose the
  place, the garment and the risk. Reach the place needed to go on; the sum of the points
  decides the title.
- **Quick event:** any place, garment, course length and special rule (gale, rock storm, tired
  arms, turbo iron, low gravity, chaos), with a record for each place.
- **Options:** 5 languages (English, Português, Español, Italiano, Deutsch); master, music and
  effects volumes; keyboard, keyboard + mouse, gamepad or touch; fullscreen; 4 color themes; a switch
  for shake, sway, flashes and weather; and a progress reset.
- **No art or sound files:** everything is drawn with shapes and synthesized in code.

## Screenshots

<table>
<tr>
<td align="center"><img src="docs/media/images/main-menu.png" alt="Main menu"><br><sub>Main menu</sub></td>
<td align="center"><img src="docs/media/images/forest-trick.png" alt="Forest: the first trick earns creativity"><br><sub>Forest: the first trick earns creativity</sub></td>
<td align="center"><img src="docs/media/images/water-fragile-platform.png" alt="Water: a fragile platform falls behind the athlete"><br><sub>Water: a fragile platform falls behind the athlete</sub></td>
</tr>
<tr>
<td align="center"><img src="docs/media/images/rocky-falling-rock.png" alt="Rocky: a rock is about to hit the climber"><br><sub>Rocky: a rock is about to hit the climber</sub></td>
<td align="center"><img src="docs/media/images/urban-rooftops.png" alt="Urban: rooftops, rain and wind"><br><sub>Urban: rooftops, rain and wind</sub></td>
<td align="center"><img src="docs/media/images/ironing-wave.png" alt="Ironing while a wave hits the station"><br><sub>Ironing while a wave hits the station</sub></td>
</tr>
<tr>
<td align="center"><img src="docs/media/images/result.png" alt="The five scores and the ranking"><br><sub>The five scores and the ranking</sub></td>
<td align="center"><img src="docs/media/images/championship.png" alt="The season and the overall table"><br><sub>The season and the overall table</sub></td>
<td align="center"><img src="docs/media/images/freestyle-setup.png" alt="Building the performance in the Freestyle final"><br><sub>Building the performance in the Freestyle final</sub></td>
</tr>
</table>

## Videos

<table>
<tr>
<td align="center"><a href="docs/media/videos/video-20261224-203405.mp4"><img src="docs/media/images/video-forest.png" alt="Forest: a complete event, from the course to the judges (1:15)"></a><br><sub>▶ Forest: a complete event, from the course to the judges (1:15)</sub></td>
<td align="center"><a href="docs/media/videos/video-20261224-203529.mp4"><img src="docs/media/images/video-water.png" alt="Water: the course in the storm (0:34)"></a><br><sub>▶ Water: the course in the storm (0:34)</sub></td>
<td align="center"><a href="docs/media/videos/video-20261224-203730.mp4"><img src="docs/media/images/video-rocky.png" alt="Rocky: the climb among falling rocks (1:01)"></a><br><sub>▶ Rocky: the climb among falling rocks (1:01)</sub></td>
</tr>
</table>

Click a picture to open the video. The videos have no sound; they were recorded with F3 in a Debug build.

## Requirements

The desktop game only needs the [.NET 10 SDK](https://dotnet.microsoft.com/download). The other
versions are optional:

| Version | Project | MonoGame | Install besides .NET |
|---|---|---|---|
| Desktop (Windows, Linux, macOS) | `src/ExtremeIroningChampionship` | DesktopGL 3.8.6.1 | Nothing |
| Browser | `src/ExtremeIroningChampionship.Web` | WebGL2 3.8.7-preview.1 (a preview) | `wasm-tools` workload |
| Android 9 or newer | `src/ExtremeIroningChampionship.Android` | Android 3.8.6.1 | `android` workload, Android SDK and a JDK |

The commands are in [Build the browser and Android versions](docs/03-how-to/README.md#build-the-browser-and-android-versions).

## Run

```bash
dotnet run --project src/ExtremeIroningChampionship
dotnet test
```

The first build restores the MonoGame content tools (`.config/dotnet-tools.json`) and builds
the fonts.

## How to play

| | Keyboard | Keyboard + mouse | Gamepad | Touch |
|---|---|---|---|---|
| Move and climb | Arrows or WASD | Arrows or WASD | Left stick or D-pad | Left thumb, anywhere on the left half |
| Jump (hold to go higher) | Space | Space | A | Large button at the right |
| Trick in the air (+ up or down for others) | X or K | X or K | X | Smaller button beside it |
| Set up the station | E or J | E or J | B | Button that appears at a station |
| Keep the board level | Left and right | Left and right | Left stick | Hold the left or the right half |
| Move the iron | Arrows or WASD | Mouse | Left stick | Drag on the garment |
| Press the iron | Hold E or J | Hold left button | Hold RT or B | Keep the finger on the garment |
| Steam | Hold Space | Hold right button | Hold LT or A | Hold the large button at the left |
| Pose (+ up or down for others) | X or K | Middle button or X | X | One button for each pose |
| Hand over the garment | Enter | Enter | Y | Button at the top left |
| Pause | Esc | Esc | Start | Button in the top right corner |

With a finger, the iron stays a little above it, so the hand does not hide the cloth, and the menus have
a directional pad, an **OK** and an **X** (back) on the screen. The controls are chosen in the options.

Fullscreen is F11 or Alt+Enter. **F2** saves a screenshot and **F3** starts and stops a video
(it needs ffmpeg, see [how to](docs/03-how-to/README.md#screenshots-and-videos)).

Tips:

- Hold up near a trunk, ladder, wall or rope to grab it. Arms get tired: watch the green bar.
- Start a trick early in the jump. Landing in the middle of it is a stumble.
- Orange edges are fragile: you have 1.2 s to leave. They come back later.
- Keep the iron moving. When the red banner appears, lift it.
- You decide when it is good enough: hand over the garment before time eats the points.

In Debug builds, **F8** turns on the autopilot, **F9** wins and **F10** loses the event.

## Learn from the code

| Chapter | What you will learn |
|---|---|
| [1. Architecture](docs/01-architecture/README.md) | Layers, the "Core doesn't know MonoGame" rule, events, rules as data |
| [2. Game loop and physics](docs/02-physics/README.md) | Fixed step, forgiving jumps, swept landing, functions of time, an inverted pendulum, heat on a grid |
| [3. How-to recipes](docs/03-how-to/README.md) | Add a place, a garment, a rule, a trick, a rival, a language; capture and release |
| [4. Championship design](docs/04-championship/README.md) | Scoring, risk and reward, rivals without simulation, balance by simulation |
| [5. Audio](docs/05-audio/README.md) | How sounds and music are synthesized without files |

Rules enforced by the build: warnings are errors, no implicit usings, nullable reference types
and **mandatory XML documentation** for every public member.

## Release

`scripts/publish.ps1` runs the tests and builds a self-contained package per system in
`artifacts/release/<version>/` ([details](docs/03-how-to/README.md#publish-a-release)).

## Contributing and license

Contributions are welcome: see [CONTRIBUTING](CONTRIBUTING.md). The code is under the
[MIT License](LICENSE).

## Credits

Original concept: [Extreme Ironing Championship: Flat Out Peril](https://github.com/cpzjunior/project-ideas/tree/main/game-concepts/beginner/extreme-ironing-championship-flat-out-peril),
from the [project-ideas](https://github.com/cpzjunior/project-ideas) repository. It is inspired
by the real sport of extreme ironing.

Fonts: [Archivo Black](https://github.com/Omnibus-Type/ArchivoBlack) and Anonymous Pro (Mark
Simonson), both under the SIL Open Font License (see `src/ExtremeIroningChampionship/Content/Fonts`).
Music and sound effects: original, generated by the game's code. All rivals are fictional.
