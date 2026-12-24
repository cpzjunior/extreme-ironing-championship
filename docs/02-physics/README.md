| 🇺🇸 [en](README.md) | 🇧🇷 [pt-BR](README.pt-BR.md) | 🤖 [ai](README.ai.md) |
|---|---|---|

# 2. Game loop and physics

## Fixed step

The game updates 60 times per second with a constant step of 1/60 s. With a constant step, the same
commands always produce the same jump, so a course that is possible on one computer is possible on
all of them.

Speeds that approach a target use an exponential, not a plain fraction:

```csharp
velocity.X += (move * RunSpeed - velocity.X) * (1f - MathF.Exp(-14f * dt));
```

`x += (target - x) * 0.2f` depends on how many steps fit in a second; this formula does not.

## A jump that forgives

A full jump leaves at 620 units/s against a gravity of 1600 units/s². It rises
620² / (2 · 1600) = 120 units and lasts 2 · 620 / 1600 = 0.775 s. At 270 units/s, that covers about
209 units.

People do not press buttons with that precision, so there are four kindnesses:

| Kindness | Value | Forgives |
|---|---|---|
| Coyote time | 0.10 s | Jumping just after the edge |
| Jump buffer | 0.12 s | Pressing just before landing |
| Edge grace | 10 units | Standing with half a foot outside |
| Variable height | cut to 45% | Tapping for a short hop |

Nobody notices them. Everybody notices when they are missing.

## Landing: compare before and after

Platforms are "one way": they only stop feet that come from above. The test does not ask "is the
foot inside the platform?". It asks "was the foot above it before the step, and is it below now?".

At the terminal speed of 800 units/s a step covers 13 units. A thin platform could be skipped by the
first question, but never by the second. The platform also uses its own position before and after the
step, because it may have moved.

An athlete standing on something that moves receives the same displacement. Otherwise the raft would
slide away under the feet.

## Hazards as functions of time

Moving platforms, rocks and wind do not store a state. Their position is a formula:

```csharp
public Vector2 LeftAt(float time) => Rest + Travel * MathF.Sin(MathF.Tau * time / Period + Phase);
```

Three things come for free: no accumulated error, nothing to reset after a fall, and anybody can ask
about the future. The CPU uses this to check whether a raft will be there when it lands.

## A course that is always possible

`CourseGenerator` chains links from the start to the last station: a jump, a climb or a rope over a
wide gap. Each jump is a fraction of the reach calculated above (`GapFactor`), so an impossible gap
cannot be generated. Early gaps are up to 25% gentler than the last ones.

Rocks need more care. After a rock passes, there must be time to reach the top before the next one:

```
period >= time for the rock to pass the body + time to climb + 1 s of slack
```

For a wall of 300 units: 370 / 380 + 300 / 150 + 1 = 3.97 s. The first version used a flat 3 s in the
rock storm. The CPU got stuck at the foot of the walls, and it was right: nobody could climb them.
`FairRockPeriod` now guarantees the window, and a test proves it.

![A rock falls towards a climber who started too late](../media/images/rocky-falling-rock.png)

## Platforms that give up

Some platforms have orange edges. They crack at the first touch, fall after 1.2 s and return 3.4 s after the
crack. The widest one takes 220 / 270 = 0.8 s to cross, so there is time to run, but not to think twice.

![The pieces of a fragile platform fall; a dashed line marks where it will return](../media/images/water-fragile-platform.png)

Danger must be fair, so the generator follows three rules:

- what comes after a fragile platform is still, solid and a plain jump away: never a raft to wait for or a wall
  to climb;
- stations and the ends of climbs never break;
- after a fall, the athlete returns to the last **solid** platform.

The Forest has none, because the first event teaches the basics.

## Falling

A fall used to end 380 units below the last platform, at once. It was practical and harmless. Now, at that
depth, the fall can no longer be saved, but it goes on to 720 units: the camera dives, the light goes away and
only then the athlete returns. It costs about half a second more, and the penalty is the same 3 s. The abyss
feels deeper because the player sees it.

The wind also grows with height, up to 50% more at 1200 units above the start.

## Stamina

Climbing spends stamina, hanging still spends half and the ground gives it back. In Rocky, the arms
last 3.6 s and the tallest wall takes 340 / 150 = 2.3 s. The margin allows one pause, not two.

## The board: an inverted pendulum

Balancing a broom on a finger is an inverted pendulum: the more it leans, the faster it falls.

```csharp
TiltSpeed += (Tilt * FallAcceleration + shake + push * PushAcceleration) * dt;
TiltSpeed *= MathF.Exp(-Damping * dt);
Tilt += TiltSpeed * dt;
```

The shake is the sum of two sines with unrelated frequencies: it looks random and is repeatable. The
board is ready after 3 s level. The share of the time it was level becomes the **stability**, which
absorbs up to 60% of the shaking while ironing. A careful setup pays off later.

## The garment: a grid

Simulating fabric would be a project of its own. The garment is a grid of 16 x 10 cells, and each one
has creases, heat and a "burned" mark. Per step, the cells under the iron (an ellipse):

- lose creases, 1.8 times faster with steam;
- stop at 55% if they are stubborn and there is no steam;
- gain heat, and burn forever at 1.

The others cool down. A T-shirt heats at 0.7 per second: the iron can stand still for about 1.4 s. At
full speed the iron crosses a cell in about a quarter of a second, so sweeping is safe. All the
strategy comes from these few lines.

Every now and then a **jolt** is announced 0.9 s in advance. A lifted iron earns a style point; a
pressed one slips and crumples the cloth. A warning followed by a decision is fair; a surprise is
only bad luck.
