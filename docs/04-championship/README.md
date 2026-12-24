| 🇺🇸 [en](README.md) | 🇧🇷 [pt-BR](README.pt-BR.md) | 🤖 [ai](README.ai.md) |
|---|---|---|

# 4. Championship design

## Five scores, one decision each

| Score | Maximum | The question it asks |
|---|---|---|
| Quality | 40 | Is one more pass worth the time? |
| Difficulty | 20 | Stop at this station or go on? |
| Style | 15 | Is there room for a trick in this jump? |
| Creativity | 15 | Which technique have I not shown yet? |
| Time | 10 | Is it good enough already? |

![The five scores, the total and the ranking of an event](../media/images/result.png)

A score that asks no question is only bookkeeping. Quality is worth the most because, in the end, the
sport is ironing.

## Risk and reward

The stations are at 50%, 75% and 100% of the course:

| Station | Difficulty | Shaking | Jolts |
|---|---|---|---|
| Safe | 8 | x 0.7 | 25% rarer |
| Risky | 14 | x 1 | normal |
| Insane | 20 | x 1.35 | 20% more often |

Going on is a bet: more points, but a harder course, a shakier board and less time. The choice is made
in the middle of the action, with the clock running, and not in a menu.

Difficulty and time only count in full after half of the garment is smooth. Without this, running to the
top, setting up the board and leaving at once would earn 30 points for nothing.

## Variety beats repetition

Each repetition of a trick or pose is worth half of the previous one: 2.5, 1.25, 0.62... The sum never
passes twice the first value. Repeating one trick fifty times gives 5 points at most, so filling the 15
points of style needs variety. Creativity counts only different techniques: six of them, 2.5 points
each.

| Command | In the air | At the board, with the iron down |
|---|---|---|
| X | Board spin | Arm to the sky |
| Up + X | Somersault | Flamingo |
| Down + X | Board surf | Bow |

The first version showed creativity as a number, and a player asked how it worked. A number says how much, but
not what to do next. Now six icons light up one by one, and a line shows the command of the first one missing.
When a rule needs an explanation outside the game, the screen is where to fix it.

## The season

Places give 10, 8, 6, 5, 4, 3, 2 and 1 points. The sum of the five events decides the title.

![The season screen: events on the left, overall table on the right](../media/images/championship.png)

| Event | Place needed | What is new |
|---|---|---|
| Forest | 6 | The basics; no moving platforms or rocks |
| Water | 6 | Drifting rafts, fragile platforms, more jolts |
| Rocky | 5 | Limited stamina, rocks, stubborn creases |
| Urban | 5 | Elevators, wind, silk that burns |
| Freestyle | any | Your own mixture of everything |

Missing the place repeats the event with another course and new rival scores. The bar to **go on** is low
and the bar to **win** is high: a newcomer sees the whole game, and a veteran still has a goal.

In Freestyle, the last station alone is worth 12 points. The place, the garment and the special rule add
up to the maximum of 20: a T-shirt in the forest is easy and cheap; a tuxedo on the mountain, in chaos, is
neither.

![Freestyle: each choice shows the difficulty points it adds](../media/images/freestyle-setup.png)

## Rivals who do not play

Simulating seven rivals for a result screen would be slow, and nobody would see it. Their scores come from
a table instead: the average score of the CPU at five skill levels, plus a favorite discipline and good
and bad days. A consistent rival (Sir Crispin) varies by about 4 points; an unpredictable one (Vinnie), by
about 8.

A table can grow old when the rules change. `BalanceTests` plays the events again and fails if the table is
more than 6 points away from reality.

## Balance by simulation

`CpuController` plays with the same commands as a person and makes human mistakes: it jumps from the wrong
place, starts tricks too late, forgets the iron. One number, the skill, controls all of them. Averages of
60 events per line:

| Skill | Forest | Water | Rocky | Urban | Freestyle |
|---|---|---|---|---|---|
| 0.00 | 42 | 43 | 41 | 36 | 38 |
| 0.25 | 54 | 56 | 52 | 54 | 54 |
| 0.50 | 76 | 78 | 75 | 75 | 74 |
| 0.75 | 93 | 92 | 91 | 90 | 88 |
| 1.00 | 98 | 98 | 98 | 97 | 95 |

The CPU of each skill also chooses its station: Safe below 0.35, Risky below 0.7 and Insane above. The
Freestyle column uses the mountain, the silk dress and the gale.

Another simulation looked for impossible courses: 12,600 events with every place, special rule and three
skills, always aiming for the last station. The first run left 27% of them unfinished, and the reasons were
real problems in the game:

- rocks fell so often that tall walls could not be climbed;
- on a floating raft, the athlete stood just below the end of the ladder and let go at once.

After the fixes, all 12,600 finished. They were played again when the fragile platforms arrived: all finished, and
no average moved by more than 2 points. The CPU does not get tired of failing, so it finds what a playtest of
ten minutes misses.

What simulation cannot say is whether the game is fun, or how a person compares with a skill of 0.5. Only
playing answers that.

## Debug mode

In Debug builds, F9 and F10 end an event through the normal path, so the whole season can be seen in a
minute. F8 lets the CPU play in front of you, which is the fastest way to see what it does wrong. See
[debug keys](../03-how-to/README.md#debug-keys).
