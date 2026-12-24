| 🇺🇸 [en](README.md) | 🇧🇷 [pt-BR](README.pt-BR.md) | 🤖 [ai](README.ai.md) |
|---|---|---|

# 5. Audio

There are no audio files. At startup, the game calculates every sample and hands the buffers to
MonoGame. It takes a moment, saves megabytes and avoids any license question.

## A sound in one line

An effect is a sweep from one frequency to another with a wave shape, a duration and a volume:

```csharp
Add(SoundCue.Jump, ToneGenerator.Generate(380f, 620f, 0.09f, Waveform.Triangle, 0.28f));
```

| Shape | Sounds like | Used for |
|---|---|---|
| Triangle | A soft flute | Jumps, tricks, menus |
| Square | An old arcade | Stumbles, warnings |
| Noise | Air and impacts | Steam, rocks, cracks, thunder, burns |

The ear reads the direction of the sweep. Up is good or upwards: jump, trick, station ready. Down is bad or
downwards: stumble, fall, defeat.

Noise here holds a random value for one cycle. The frequency sets how often the value changes: at 9000 Hz it
hisses like steam, and at 220 Hz it rumbles like a tremor. Same code, one different number.

## The envelope

Each sound has a 4 ms attack and a linear decay. Without the attack, the wave would jump from zero to a high
value, and a loudspeaker plays such a jump as a click.

## The music

`MenuTheme` is an original loop of 16 bars, a "steam march" at 116 beats per minute:

- C - Am - F - G, a progression that everybody has heard;
- a melody that uses only C, D, E, G and A (the pentatonic scale), in which no two notes clash;
- a bass that alternates root, fifth and octave, like marching boots;
- a middle section without the drum, so the ear can rest.

It is data, a list of notes with a start and a length, and `SongRenderer` turns it into samples. A soft low-pass
filter removes the harsh edge.

Menu music is heard hundreds of times, so the tests protect the comfort of the listener: nothing above G5, only
notes of the scale in the melody, every note inside the loop and a safe volume.

During an event there is no music, which leaves room for the place itself.

## The sound of a place

Wind, waterfalls and distant traffic are the same thing: noise through a low-pass filter. A filter that is almost
closed gives a deep city; an open one gives rushing water. Moving it slowly gives gusts. `AmbienceSynth` renders one
loop of 8 s per scenery.

A loop of noise clicks where the end meets the beginning, because the two have nothing in common. The solution is to
render one extra second and mix it over the first one. The gusts use whole numbers of cycles per loop, so they also
meet.

The sound grows with the height and with the danger, and always stays below the effects, because a warning must be
heard over the storm. When the arms get tired, a heart beats at 75 Hz, faster and faster: the player feels the stamina
without looking at the bar.

## Volumes

There are three: master, music and effects. The defaults are 80, 60 and 80. If the computer has no audio device, the
service stays silent and the game goes on.
