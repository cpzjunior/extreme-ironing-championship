using System.Collections.Generic;

namespace ExtremeIroningChampionship.Audio.Music;

/// <summary>
/// The menu music: an original 16-bar loop composed for this game, a bouncy "steam march".
/// </summary>
/// <remarks>
/// Choices that keep it pleasant for hours:
/// <list type="bullet">
/// <item>A brisk marching tempo (116 BPM) in C major: C - Am - F - G, one of the most familiar
/// progressions there is.</item>
/// <item>Melody only on the C major pentatonic scale (C D E G A): no clashing notes.</item>
/// <item>Nothing above G5 (784 Hz): no piercing highs.</item>
/// <item>A bouncing bass (root, fifth, octave) keeps the march going; a quieter middle section
/// without drums gives the ear a break.</item>
/// </list>
/// </remarks>
public static class MenuTheme
{
    /// <summary>Highest MIDI note any instrument may use (G5).</summary>
    public const int HighestNote = 79;

    /// <summary>Pitch classes of the C major pentatonic scale (C=0, D=2, E=4, G=7, A=9).</summary>
    public static readonly int[] MelodyScale = { 0, 2, 4, 7, 9 };

    private const int BeatsPerBar = 4;

    // Chords as (bass root, arpeggio notes); MIDI numbers.
    private static readonly (int Bass, int[] Arp) C = (48, new[] { 55, 60, 64, 67 });
    private static readonly (int Bass, int[] Arp) Am = (45, new[] { 57, 60, 64, 69 });
    private static readonly (int Bass, int[] Arp) F = (41, new[] { 53, 57, 60, 65 });
    private static readonly (int Bass, int[] Arp) G = (43, new[] { 55, 59, 62, 67 });
    private static readonly (int Bass, int[] Arp) Dm = (50, new[] { 53, 57, 62, 65 });
    private static readonly (int Bass, int[] Arp) Em = (40, new[] { 55, 59, 64, 67 });

    /// <summary>Builds the song.</summary>
    public static Song Create()
    {
        var chords = new[]
        {
            C, Am, F, G, // A
            C, Am, F, G, // A'
            Dm, Em, F, G, // B: contrast, no kick drum
            C, Am, F, C, // A'': ends at home
        };

        // Melody per bar: (MIDI note or 0 for a rest, length in beats). Each bar sums to 4 beats.
        var melody = new (int Midi, float Beats)[][]
        {
            new[] { (67, 0.5f), (67, 0.5f), (72, 1f), (76, 0.5f), (74, 0.5f), (72, 1f) },
            new[] { (69, 0.5f), (72, 0.5f), (69, 1f), (67, 2f) },
            new[] { (69, 0.5f), (69, 0.5f), (72, 1f), (74, 0.5f), (72, 0.5f), (69, 1f) },
            new[] { (74, 1f), (67, 1f), (74, 2f) },

            new[] { (67, 0.5f), (67, 0.5f), (72, 1f), (76, 0.5f), (74, 0.5f), (72, 1f) },
            new[] { (76, 0.5f), (74, 0.5f), (72, 1f), (69, 2f) },
            new[] { (0, 0.5f), (69, 0.5f), (72, 0.5f), (74, 0.5f), (76, 1f), (72, 1f) },
            new[] { (74, 3f), (0, 1f) },

            new[] { (0, 1f), (74, 1f), (72, 1f), (69, 1f) },
            new[] { (67, 2f), (64, 2f) },
            new[] { (0, 1f), (69, 1f), (72, 1f), (76, 1f) },
            new[] { (74, 3f), (0, 1f) },

            new[] { (67, 0.5f), (67, 0.5f), (72, 1f), (76, 0.5f), (74, 0.5f), (72, 1f) },
            new[] { (76, 0.5f), (74, 0.5f), (76, 1f), (79, 2f) },
            new[] { (76, 1f), (74, 1f), (72, 1f), (69, 1f) },
            new[] { (72, 3f), (0, 1f) },
        };

        var notes = new List<Note>();
        for (var bar = 0; bar < chords.Length; bar++)
        {
            var start = bar * BeatsPerBar;
            var chord = chords[bar];
            var isContrastSection = bar is >= 8 and < 12;

            AddBass(notes, chord.Bass, start);
            AddArpeggio(notes, chord.Arp, start);
            if (!isContrastSection)
            {
                notes.Add(new Note(Instrument.Kick, 0, start, 0.5f));
                notes.Add(new Note(Instrument.Kick, 0, start + 2, 0.5f));
            }

            var beat = (float)start;
            foreach (var (midi, length) in melody[bar])
            {
                if (midi > 0)
                {
                    notes.Add(new Note(Instrument.Lead, midi, beat, length));
                }

                beat += length;
            }
        }

        return new Song(116f, chords.Length * BeatsPerBar, notes);
    }

    /// <summary>
    /// A bouncing bass, like marching boots: root, fifth, root, octave and fifth again.
    /// </summary>
    private static void AddBass(List<Note> notes, int root, int barStart)
    {
        notes.Add(new Note(Instrument.Bass, root, barStart, 0.9f));
        notes.Add(new Note(Instrument.Bass, root + 7, barStart + 1f, 0.7f));
        notes.Add(new Note(Instrument.Bass, root, barStart + 2f, 0.45f));
        notes.Add(new Note(Instrument.Bass, root + 12, barStart + 2.5f, 0.4f));
        notes.Add(new Note(Instrument.Bass, root + 7, barStart + 3f, 0.75f));
    }

    /// <summary>Eight eighth notes skipping around the chord.</summary>
    private static void AddArpeggio(List<Note> notes, int[] chord, int barStart)
    {
        var pattern = new[] { 0, 2, 1, 3, 2, 1, 3, 2 };
        for (var i = 0; i < pattern.Length; i++)
        {
            notes.Add(new Note(Instrument.Arpeggio, chord[pattern[i]], barStart + i * 0.5f, 0.45f));
        }
    }
}
