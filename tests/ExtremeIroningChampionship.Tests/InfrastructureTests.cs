using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using ExtremeIroningChampionship.Audio;
using ExtremeIroningChampionship.Core;
using ExtremeIroningChampionship.Core.Championship;
using ExtremeIroningChampionship.Core.Events;
using ExtremeIroningChampionship.Localization;
using ExtremeIroningChampionship.Settings;
using Xunit;

namespace ExtremeIroningChampionship.Tests;

public class EventBusTests
{
    private sealed record Ping(int Value);

    [Fact]
    public void Subscribers_receive_events_until_disposed()
    {
        var bus = new EventBus();
        var received = new List<int>();
        var subscription = bus.Subscribe<Ping>(ping => received.Add(ping.Value));

        bus.Publish(new Ping(1));
        subscription.Dispose();
        bus.Publish(new Ping(2));

        Assert.Equal(new[] { 1 }, received);
    }

    [Fact]
    public void Publishing_without_subscribers_is_a_no_op()
    {
        new EventBus().Publish(new Ping(1));
    }
}

public class LocalizationTests
{
    private static string LangFile(string code) => Path.Combine(AppContext.BaseDirectory, "Lang", $"{code}.json");

    private static IReadOnlyDictionary<string, string> Table(string code)
    {
        using var stream = File.OpenRead(LangFile(code));
        return Localizer.ParseTable(stream);
    }

    private static Localizer LoadLocalizer(string code) =>
        Localizer.Load(language => File.OpenRead(LangFile(language)), code);

    /// <summary>The sprite fonts contain Basic Latin and Latin-1 only (see Content/Fonts/*.spritefont).</summary>
    private static bool IsSupportedByFont(char character) =>
        character is >= ' ' and <= '~' or >= '\u00A0' and <= '\u00FF';

    [Fact]
    public void Every_language_has_exactly_the_same_keys_as_english()
    {
        var englishKeys = Table(LanguageCatalog.English.Code).Keys.OrderBy(k => k).ToArray();

        foreach (var language in LanguageCatalog.All)
        {
            Assert.Equal(englishKeys, Table(language.Code).Keys.OrderBy(k => k).ToArray());
        }
    }

    [Fact]
    public void Every_key_built_from_game_data_exists()
    {
        // Many keys are built at runtime from enum names (e.g. $"stage.{stage}"), so a typo or
        // a new enum value would only show up as [missing.key] on screen. This test lists them all.
        var keys = new List<string>();
        foreach (var rival in RivalCatalog.All)
        {
            keys.AddRange(new[] { $"rival.{rival.Id}.intro", $"rival.{rival.Id}.win", $"rival.{rival.Id}.lose" });
        }

        keys.AddRange(Enum.GetValues<Discipline>().SelectMany(d => new[] { $"discipline.{d}", $"discipline.{d}.text" }));
        keys.AddRange(Enum.GetValues<Scenery>().SelectMany(s => new[] { $"scenery.{s}", $"jolt.{s}" }));
        keys.AddRange(Enum.GetValues<GarmentKind>().SelectMany(g => new[] { $"garment.{g}", $"garment.{g}.help" }));
        keys.AddRange(Enum.GetValues<EventModifier>().SelectMany(m => new[] { $"modifier.{m}", $"modifier.{m}.help" }));
        keys.AddRange(Enum.GetValues<StationRisk>().Select(r => $"station.{r}"));
        keys.AddRange(Enum.GetValues<TrickKind>().Select(t => $"trick.{t}"));
        keys.AddRange(Enum.GetValues<PoseKind>().Select(p => $"pose.{p}"));
        keys.AddRange(Enum.GetValues<CourseLength>().Select(l => $"length.{l}"));
        keys.AddRange(Enum.GetValues<ThemeId>().Select(t => $"theme.{t}"));
        keys.AddRange(Enum.GetValues<ControlScheme>()
            .Select(c => c.ToString().ToLowerInvariant())
            .SelectMany(c => new[] { $"control.{c}", $"control.help.{c}" }));

        // With a finger, the buttons on the screen take the place of these lines.
        keys.AddRange(Enum.GetValues<ControlScheme>()
            .Where(c => c != ControlScheme.Touch)
            .Select(c => c.ToString().ToLowerInvariant())
            .SelectMany(c => new[] { $"control.course.{c}", $"control.iron.{c}" }));

        var table = Table(LanguageCatalog.English.Code);
        var missing = keys.Where(key => !table.ContainsKey(key)).ToArray();

        Assert.True(missing.Length == 0, "Missing keys: " + string.Join(", ", missing));
    }

    [Fact]
    public void Placeholders_are_the_same_in_every_language()
    {
        // A translation that forgets "{0}" would hide a number; one with an extra "{1}" would crash.
        var english = Table(LanguageCatalog.English.Code);
        foreach (var language in LanguageCatalog.All)
        {
            var table = Table(language.Code);
            foreach (var (key, text) in english)
            {
                for (var i = 0; i < 4; i++)
                {
                    var placeholder = "{" + i + "}";
                    Assert.True(text.Contains(placeholder) == table[key].Contains(placeholder), $"{language.Code} {key} {placeholder}");
                }
            }
        }
    }

    [Fact]
    public void Every_displayed_text_fits_the_font_character_set()
    {
        var texts = LanguageCatalog.All.SelectMany(language => Table(language.Code).Values)
            .Concat(LanguageCatalog.All.Select(language => language.NativeName))
            .Concat(RivalCatalog.All.Select(rival => rival.Name));

        foreach (var text in texts)
        {
            var unsupported = text.Where(c => !IsSupportedByFont(c)).ToArray();
            Assert.True(unsupported.Length == 0, $"'{text}' has unsupported characters: {new string(unsupported)}");
        }
    }

    [Fact]
    public void Translates_and_switches_language_at_runtime()
    {
        var localizer = LoadLocalizer("en");
        Assert.Equal("Quick event", localizer.Get("menu.quick"));

        localizer.SetLanguage("pt-BR");

        Assert.Equal("Prova rápida", localizer.Get("menu.quick"));
        Assert.Equal("Você caiu: +3 s", localizer.Format("say.fall", 3));
        Assert.Equal("Elige tu idioma", localizer.GetIn("es", "language.choose"));
    }

    [Fact]
    public void Unknown_key_is_shown_in_brackets()
    {
        Assert.Equal("[nope]", LoadLocalizer("en").Get("nope"));
    }

    [Fact]
    public void Unknown_language_falls_back_to_english()
    {
        Assert.Equal(LanguageCatalog.English, LoadLocalizer("xx").Current);
    }
}

public class JsonFileStoreTests : IDisposable
{
    private readonly string _directory = Path.Combine(Path.GetTempPath(), "extreme-ironing-tests-" + Guid.NewGuid());

    private string FilePath(string name) => Path.Combine(_directory, name);

    private FileSaves Storage() => new(new SaveFolder(_directory, IsTemporary: false));

    private JsonFileStore<GameSettings> SettingsStore() =>
        new(Storage(), "settings.json", settings => settings.Sanitize(LanguageCatalog.Codes));

    public void Dispose()
    {
        if (Directory.Exists(_directory))
        {
            Directory.Delete(_directory, recursive: true);
        }
    }

    [Fact]
    public void Missing_file_returns_defaults_without_language()
    {
        var settings = SettingsStore().Load();

        Assert.Null(settings.Language);
        Assert.Equal(80, settings.MasterVolume);
    }

    [Fact]
    public void Settings_round_trip()
    {
        var store = SettingsStore();
        var original = new GameSettings
        {
            Language = "de",
            MasterVolume = 30,
            MusicVolume = 10,
            Control = ControlScheme.Gamepad,
            Theme = ThemeId.Sunset,
            VisualEffects = false,
        };
        original.Quick.Scenery = Scenery.Urban;
        original.Quick.Modifier = EventModifier.Gale;
        original.Quick.Garment = GarmentKind.Tuxedo;
        original.Quick.Length = CourseLength.Long;
        store.Save(original);

        var loaded = store.Load();

        Assert.Equal("de", loaded.Language);
        Assert.Equal(30, loaded.MasterVolume);
        Assert.Equal(10, loaded.MusicVolume);
        Assert.Equal(ControlScheme.Gamepad, loaded.Control);
        Assert.Equal(ThemeId.Sunset, loaded.Theme);
        Assert.False(loaded.VisualEffects);
        Assert.Equal(Scenery.Urban, loaded.Quick.Scenery);
        Assert.Equal(EventModifier.Gale, loaded.Quick.Modifier);
        Assert.Equal(GarmentKind.Tuxedo, loaded.Quick.Garment);
        Assert.Equal(CourseLength.Long, loaded.Quick.Length);
    }

    [Fact]
    public void Corrupted_file_falls_back_to_defaults()
    {
        Directory.CreateDirectory(_directory);
        File.WriteAllText(FilePath("settings.json"), "{ not json");

        Assert.Equal(80, SettingsStore().Load().SfxVolume);
    }

    [Fact]
    public void Out_of_range_values_are_sanitized()
    {
        Directory.CreateDirectory(_directory);
        File.WriteAllText(
            FilePath("settings.json"),
            """{ "Language": "klingon", "MasterVolume": 400, "SfxVolume": -3, "Quick": { "Modifier": 99, "Garment": 7, "Scenery": 42 } }""");

        var settings = SettingsStore().Load();

        Assert.Null(settings.Language);
        Assert.Equal(100, settings.MasterVolume);
        Assert.Equal(0, settings.SfxVolume);
        Assert.Equal(EventModifier.None, settings.Quick.Modifier);
        Assert.Equal(GarmentKind.TShirt, settings.Quick.Garment);
        Assert.Equal(Scenery.Forest, settings.Quick.Scenery);
    }

    [Fact]
    public void Championship_round_trip_keeps_the_season()
    {
        var store = new JsonFileStore<ChampionshipProgress>(Storage(), "championship.json", progress => progress.Sanitize());
        var season = new ChampionshipProgress { Titles = 2 };
        season.StartSeason(42);
        season.Submit(0f);
        season.Submit(100f);
        store.Save(season);

        var loaded = store.Load();

        Assert.Equal(2, loaded.Titles);
        Assert.Equal(Discipline.Water, loaded.Next);
        Assert.Equal(1, loaded.Events[0].Attempt);
        Assert.Equal(season.Standings(), loaded.Standings());
    }

    [Fact]
    public void Saves_of_version_1_1_still_load()
    {
        Directory.CreateDirectory(_directory);
        File.WriteAllText(FilePath("settings.json"), """
            {
              "Language": "pt-BR", "MasterVolume": 80, "MusicVolume": 60, "SfxVolume": 80,
              "Control": "Mouse", "Fullscreen": true, "Theme": "Sunset", "VisualEffects": false,
              "Quick": { "Scenery": "Rocky", "Garment": "SilkDress", "Length": "Long", "Modifier": "Gale" }
            }
            """);
        File.WriteAllText(FilePath("championship.json"), """
            {
              "Seed": 42, "Events": [ { "Discipline": "Forest", "Score": 71.5, "Attempt": 1 } ],
              "Attempt": 0, "Titles": 2, "TitleCounted": false, "IsStarted": true, "IsOver": false, "Next": "Water", "CourseSeed": 7
            }
            """);
        File.WriteAllText(FilePath("records.json"), """{ "Best": { "Urban": 88.2 } }""");

        var settings = SettingsStore().Load();
        var season = new JsonFileStore<ChampionshipProgress>(Storage(), "championship.json", progress => progress.Sanitize()).Load();
        var records = new JsonFileStore<QuickRecords>(Storage(), "records.json", loaded => loaded.Sanitize()).Load();

        Assert.Equal(ControlScheme.Mouse, settings.Control);
        Assert.Equal(ThemeId.Sunset, settings.Theme);
        Assert.Equal(GarmentKind.SilkDress, settings.Quick.Garment);
        Assert.Equal(2, season.Titles);
        Assert.Equal(Discipline.Water, season.Next);
        Assert.Equal(71.5f, season.Events[0].Score);
        Assert.Equal(88.2f, records.BestOf(Scenery.Urban));
    }

    [Fact]
    public void Records_round_trip()
    {
        var store = new JsonFileStore<QuickRecords>(Storage(), "records.json", records => records.Sanitize());
        var records = new QuickRecords();
        records.Submit(Scenery.Rocky, 71.5f);
        store.Save(records);

        Assert.Equal(71.5f, store.Load().BestOf(Scenery.Rocky));
    }
}

public class SaveFolderTests : IDisposable
{
    private readonly string _root = Path.Combine(Path.GetTempPath(), "extreme-ironing-championship-folders-" + Guid.NewGuid());

    private string Place(string name) => Path.Combine(_root, name);

    public void Dispose()
    {
        if (Directory.Exists(_root))
        {
            Directory.Delete(_root, recursive: true);
        }
    }

    [Fact]
    public void The_first_place_that_works_is_used_and_nothing_is_left_behind()
    {
        var folder = SaveFolder.Choose(new[] { () => Place("first"), () => Place("second") }, Place("temporary"));

        Assert.Equal(new SaveFolder(Path.Combine(Place("first"), SaveFolder.FolderName), IsTemporary: false), folder);
        Assert.Empty(Directory.GetFileSystemEntries(folder.FullPath));
        Assert.False(Directory.Exists(Place("second")));
    }

    [Fact]
    public void Empty_failing_and_unusable_places_are_skipped()
    {
        Directory.CreateDirectory(_root);
        File.WriteAllText(Place("file"), "a file cannot hold a folder");

        var folder = SaveFolder.Choose(
            new Func<string>[]
            {
                () => string.Empty,
                () => throw new UnauthorizedAccessException(),
                () => throw new IOException(),
                () => Place("file"),
                () => Place("home"),
            },
            Place("temporary"));

        Assert.False(folder.IsTemporary);
        Assert.StartsWith(Place("home"), folder.FullPath, StringComparison.Ordinal);
    }

    [Fact]
    public void Without_any_place_saves_are_temporary_but_still_work()
    {
        var folder = SaveFolder.Choose(new[] { () => string.Empty }, Place("temporary"));
        var store = new JsonFileStore<GameSettings>(new FileSaves(folder), "settings.json");

        store.Save(new GameSettings { MusicVolume = 10 });

        Assert.True(folder.IsTemporary);
        Assert.Equal(10, store.Load().MusicVolume);
    }
}

public class ToneGeneratorTests
{
    [Fact]
    public void Generates_16_bit_mono_pcm_of_the_requested_length()
    {
        var buffer = ToneGenerator.Generate(440f, 440f, 0.1f);

        Assert.Equal((int)(ToneGenerator.SampleRate * 0.1f) * 2, buffer.Length);
    }

    [Theory]
    [InlineData(Waveform.Triangle)]
    [InlineData(Waveform.Square)]
    [InlineData(Waveform.Noise)]
    public void Samples_stay_within_the_requested_amplitude(Waveform waveform)
    {
        var buffer = ToneGenerator.Generate(300f, 900f, 0.2f, waveform, amplitude: 0.5f);

        for (var i = 0; i < buffer.Length; i += 2)
        {
            var sample = (short)(buffer[i] | (buffer[i + 1] << 8));
            Assert.InRange(Math.Abs((int)sample), 0, (int)(short.MaxValue * 0.5f) + 1);
        }
    }

    [Fact]
    public void Noise_is_the_same_every_time()
    {
        // Effects are synthesized at every start; a fixed seed keeps them identical.
        Assert.Equal(
            ToneGenerator.Generate(1000f, 300f, 0.1f, Waveform.Noise),
            ToneGenerator.Generate(1000f, 300f, 0.1f, Waveform.Noise));
    }
}
