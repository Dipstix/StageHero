using System.Text;
using System.Text.Json;
using StageHero.Careers;
using StageHero.Loader;
using StageHero.Songs;
using Xunit;

namespace StageHero.Tests;

/// <summary>The songs are written here as MIDI files with 480 ticks to a beat and, unless it changes, half a second to a beat.</summary>
[Collection(Alone.Name)]
public sealed class LoaderTests : IDisposable
{
    private const int Expert = 96;
    private const int Beat = 480;

    private readonly string _folder = Path.Combine(Path.GetTempPath(), $"StageHero-{Guid.NewGuid():N}");

    public void Dispose()
    {
        if (Directory.Exists(_folder)) Directory.Delete(_folder, true);
    }

    [Fact]
    public void Too_many_beats_are_refused_and_do_not_fill_the_memory()
    {
        var beats = Track("BEAT", Enumerable.Range(0, 20_050).Select(i => Key(i, 13, 1)).ToArray());
        Assert.Throws<InvalidDataException>(() => Read(Midi(beats, Track("PART GUITAR", Key(2_000 * Beat, Expert, 10))), new SongIni("")));
    }

    [Fact]
    public void Many_marks_are_read_fast()
    {
        const int count = 60_000;
        var events = Enumerable.Range(0, count).SelectMany(i => new[] { Key(i * 4, Expert, 2), Key(i * 4, 104, 2) }).ToArray();
        var clock = System.Diagnostics.Stopwatch.StartNew();
        var chart = Read(Midi(Track("PART GUITAR", events)), new SongIni(""));
        Assert.All(chart.Lead!.Levels[3], note => Assert.Equal(NoteStyle.Tap, note.Style));
        Assert.True(clock.Elapsed.TotalSeconds < 5, $"It took {clock.Elapsed.TotalSeconds:0.0} seconds.");
    }

    [Fact]
    public void A_file_that_is_far_too_large_is_refused()
    {
        Directory.CreateDirectory(_folder);
        var file = Path.Combine(_folder, "song.ini");
        using (var stream = File.Create(file)) stream.SetLength(1024 * 1024 + 1);
        Assert.Throws<IOException>(() => SongFile.Text(file));
    }

    [Fact]
    public void Song_ini_gives_texts_and_numbers()
    {
        var ini = new SongIni("[song]\r\nname = <color=#ffa500>A = B</color>\r\n; year = 1\r\nDelay=-20\r\nlength = 1.5e3\r\nempty =\r\npro = True\r\n");

        Assert.Equal(("A = B", "", ""), (ini.Text("NAME"), ini.Text("empty"), ini.Text("year")));
        Assert.Equal((-20L, 1500L, null, null), (ini.Number("delay"), ini.Number("length"), ini.Number("name"), ini.Number("empty")));
        Assert.True(ini.IsOn("pro") && !ini.IsOn("name"));
    }

    [Fact]
    public void Song_ini_can_be_from_an_old_program()
    {
        Directory.CreateDirectory(_folder);
        var file = Path.Combine(_folder, "song.ini");
        foreach (var encoding in new[] { Encoding.UTF8, Encoding.Unicode, Encoding.Latin1 })
        {
            File.WriteAllText(file, "name = Café", encoding);
            Assert.Equal("Café", new SongIni(SongFile.Text(file)).Text("name"));
        }
    }

    [Fact]
    public void Old_programs_on_windows_have_signs_of_their_own()
    {
        var file = Encoding.Latin1.GetBytes("name = I Love Rock \u0091n\u0092 Roll\nartist = \u008Eeljko \u0080\u009F \u0081");
        var ini = new SongIni(SongFile.Decode(file));

        Assert.Equal(("I Love Rock ‘n’ Roll", "Željko €Ÿ \uFFFD"), (ini.Text("name"), ini.Text("artist")));
        var songs = new[] { ini.Text("name"), "I Love Rock 'n Roll" }.Select(title => { GhSetlists.Gh1.Find(new AddedSong[] { new("id", title, "", Artist: "Joan Jett") }, out var missing); return missing.Count; });
        Assert.Equal(new[] { 29, 29 }, songs);
    }

    [Fact]
    public void A_file_of_only_old_letters_is_read_fast()
    {
        var clock = System.Diagnostics.Stopwatch.StartNew();
        Assert.Equal(8_000_000, SongFile.Decode(Enumerable.Repeat(new byte[] { 0xE9, (byte)'\n' }, 4_000_000).SelectMany(line => line).ToArray()).Length);
        Assert.True(clock.Elapsed.TotalSeconds < 10, $"It took {clock.Elapsed.TotalSeconds:0.0} seconds.");
    }

    [Theory]
    [InlineData('<')]
    [InlineData('(')]
    [InlineData(' ')]
    public void A_strange_title_does_not_hold_up_the_start(char letter)
    {
        var ini = $"name = a{new string(letter, 1_000_000)}b\nartist = a{new string(letter, 1_000_000)}b"; // half a minute and more, if each letter would look at all others
        var clock = System.Diagnostics.Stopwatch.StartNew();
        var song = AddedSong.Read("id", new SongIni(ini).Text("name"), ini);
        Assert.Null(GhSetlists.Gh1.Find(new[] { song }, out _));
        SongDoubles.Find(new[] { new ListedSong("id", song.Title, song.Artist, null) }, Array.Empty<ListedSong>());
        Assert.True(clock.Elapsed.TotalSeconds < 10, $"It took {clock.Elapsed.TotalSeconds:0.0} seconds.");
    }

    [Theory]
    [InlineData("")]
    [InlineData("This is not a song at all")]
    public void Something_else_is_not_a_song(string text) => Assert.Throws<InvalidDataException>(() => new MidiFile(Encoding.ASCII.GetBytes(text)));

    [Fact]
    public void A_file_that_is_cut_off_gives_what_is_there_or_a_clear_error()
    {
        var whole = Midi(Track("PART GUITAR", Enumerable.Range(0, 20).Select(i => Key(i * Beat, Expert, 100)).ToArray()));
        for (var length = 0; length < whole.Length; length++)
        {
            try { _ = Read(whole[..length], new SongIni("")); }
            catch (InvalidDataException) { }
        }
    }

    [Fact]
    public void A_damaged_file_does_not_make_a_song_of_hours_or_millions_of_beats()
    {
        var late = Midi(Track("PART GUITAR", Key(4000 * Beat, Expert, 100), Key(8000 * Beat, Expert, 100)));
        Assert.Throws<InvalidDataException>(() => Read(late, new SongIni("")));

        // With a tempo of a millionth of a second to a beat a short song has very many of them.
        var random = new Random(1);
        var whole = Midi(Track("PART GUITAR", Enumerable.Range(0, 200).Select(i => Key(i * Beat, Expert, 100)).ToArray()));
        for (var i = 0; i < 2000; i++)
        {
            var bytes = (byte[])whole.Clone();
            for (var n = 0; n < 4; n++) bytes[random.Next(bytes.Length)] = (byte)random.Next(256);
            try { Assert.InRange(Read(bytes, new SongIni("")).Beats.Count, 0, 20_000); }
            catch (InvalidDataException) { }
        }
    }

    [Fact]
    public void Notes_have_their_lanes_and_times()
    {
        var chart = Chart("", Key(0, Expert, 10), Key(Beat, Expert + 1, 10), Key(Beat, Expert + 4, 10), Key(2 * Beat, 60, 10));

        Assert.Equal(new[] { (0L, 0L, 2), (Beat, 500_000L, 4 + 32) }, chart.Lead!.Levels[3].Select(note => (note.Tick, note.Time, note.Lanes)));
        Assert.Equal(new[] { 1, 0, 0, 2 }, chart.Lead.Levels.Select(level => level.Count));
        Assert.Null(chart.Second);
    }

    [Fact]
    public void A_change_of_tempo_moves_everything_after_it()
    {
        var chart = Read(Midi(Track("", Tempo(0, 500_000), Tempo(2 * Beat, 250_000)), Track("PART GUITAR", Key(2 * Beat, Expert, 10), Key(4 * Beat, Expert, 10))), new SongIni("delay = 100"));

        Assert.Equal(new[] { 1_100_000L, 1_600_000L }, chart.Lead!.Levels[3].Select(note => note.Time));
    }

    [Theory]
    [InlineData("", 160, 0)]
    [InlineData("", 161, 1)]
    [InlineData("sustain_cutoff_threshold = 0", 1, 1)]
    public void Only_long_notes_are_held(string ini, int length, int held) => Assert.Equal(held, Chart(ini, Key(0, Expert, length)).Lead!.Levels[3][0].Held.Count);

    [Fact]
    public void The_notes_of_a_chord_can_end_apart()
    {
        var held = Chart("", Key(0, Expert, Beat), Key(0, Expert + 1, 2 * Beat)).Lead!.Levels[3][0].Held;
        Assert.Equal(new[] { new HeldNote(Beat, 500_000, 2), new HeldNote(2 * Beat, 1_000_000, 4) }, held);
    }

    [Theory]
    [InlineData("", 162, NoteStyle.HammerOn)]
    [InlineData("", 163, NoteStyle.Strum)]
    [InlineData("hopo_frequency = 250", 250, NoteStyle.HammerOn)]
    [InlineData("eighthnote_hopo = 1", 240, NoteStyle.HammerOn)]
    public void Close_notes_are_hammer_ons(string ini, int distance, NoteStyle style) =>
        Assert.Equal(style, Chart(ini, Key(0, Expert, 10), Key(distance, Expert + 1, 10)).Lead!.Levels[3][1].Style);

    [Fact]
    public void The_same_note_again_and_chords_are_strummed_and_marks_change_that()
    {
        Assert.Equal(NoteStyle.Strum, Second(Key(100, Expert, 10)));
        Assert.Equal(NoteStyle.Strum, Second(Key(100, Expert + 1, 10), Key(100, Expert + 2, 10)));
        Assert.Equal(NoteStyle.Strum, Second(Key(100, Expert + 1, 10), Key(90, Expert + 6, 50)));
        Assert.Equal(NoteStyle.HammerOn, Second(Key(900, Expert + 1, 10), Key(890, Expert + 5, 50)));
        Assert.Equal(NoteStyle.Tap, Second(Key(900, Expert + 1, 10), Key(890, 104, 50)));

        static NoteStyle Second(params Event[] events) => Chart("", events.Prepend(Key(0, Expert, 10)).ToArray()).Lead!.Levels[3][1].Style;
    }

    [Fact]
    public void Power_phrases_and_solos_are_told_apart()
    {
        var chart = Chart("", Key(0, Expert, 10), Key(0, 116, Beat), Key(Beat, 103, Beat));
        Assert.Equal((0L, 500_000L), Assert.Single(chart.Lead!.Powers));
        Assert.Equal((500_000L, 1_000_000L), Assert.Single(chart.Lead.Solos));

        var old = Chart("multiplier_note = 103", Key(0, Expert, 10), Key(Beat, 103, Beat));
        Assert.Equal((1, 0), (old.Lead!.Powers.Count, old.Lead.Solos.Count));
    }

    [Theory]
    [InlineData("PART BASS", true)]
    [InlineData("PART RHYTHM", false)]
    public void The_other_guitar_is_the_bass_or_the_rhythm_guitar(string name, bool isBass)
    {
        var chart = Read(Midi(Track("PART GUITAR", Key(0, Expert, 10)), Track(name, Key(0, Expert + 2, 10))), new SongIni(""));
        Assert.Equal((8, isBass), (chart.Second!.Levels[3][0].Lanes, chart.SecondIsBass));
    }

    [Fact]
    public void Sections_get_a_readable_name_and_the_song_ends_where_it_says()
    {
        var chart = Read(Midi(Track("EVENTS", Text(0, "[section guitar_solo_1]"), Text(Beat, "[music_start]"), Text(8 * Beat, "[end]")), Track("PART GUITAR", Key(0, Expert, 10))), new SongIni(""));
        Assert.Equal((0L, "Guitar solo 1"), Assert.Single(chart.Sections));
        Assert.Equal((4_000_000L, 0L), (chart.End, chart.LastNote));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(3 * Beat)]
    [InlineData(4 * Beat)]
    [InlineData(37 * Beat)]
    public void There_is_a_bar_line_after_the_last_note(int last)
    {
        var chart = Chart("", Key(last, Expert, 10));
        Assert.Contains(chart.Beats, beat => beat.IsBar && beat.Time > chart.LastNote);
        Assert.All(chart.Beats.Select((beat, i) => (beat, i)), item => Assert.Equal(item.i % 4 == 0, item.beat.IsBar));
        Assert.Equal(chart.Beats.OrderBy(beat => beat.Time), chart.Beats);
    }

    [Fact]
    public void A_time_signature_long_after_the_song_does_no_harm()
    {
        var chart = Read(Midi(Track("", Signature(0, 3, 2), Signature(6 * Beat, 4, 2), Signature(2_000_000, 5, 2), Signature(4_000_000, 7, 2)), Track("PART GUITAR", Key(7 * Beat, Expert, 10))), new SongIni(""));
        Assert.Equal(new[] { (0L, 3, 2), (6 * Beat, 4, 2) }, chart.Signatures);
        Assert.InRange(chart.Beats.Count, 8, 20);
    }

    /// <summary>The game measures Stage Power in bars. This count once doubled with every signature, until the game left the song.</summary>
    [Fact]
    public void Every_bar_counts_the_same_however_often_the_signature_changes()
    {
        var changes = Enumerable.Range(0, 60).SelectMany(pair => new[] { Signature(pair * 7 * Beat, 4, 2), Signature((pair * 7 + 4) * Beat, 3, 2) });
        var chart = Read(Midi(Track("", changes.ToArray()), Track("PART GUITAR", Key(7 * 60 * Beat, Expert, 10))), new SongIni(""));

        Assert.Equal(Enumerable.Range(0, 120).Select(bar => bar * 4L * Beat), chart.BarTicks);
    }

    [Theory]
    [InlineData(6, 3, 3)] // 6/8 is as long as three quarters
    [InlineData(7, 2, 7)]
    [InlineData(1, 3, 1)] // half a quarter, so two bars in this one
    public void A_bar_of_any_length_is_one_bar(int beats, int unitPower, int quarters)
    {
        var chart = Read(Midi(Track("", Signature(0, beats, unitPower), Signature(quarters * Beat, 4, 2)), Track("PART GUITAR", Key(20 * Beat, Expert, 10))), new SongIni(""));
        Assert.Equal(new[] { 0L, (beats == 1 ? 2 : 1) * 4 * Beat }, chart.BarTicks);
    }

    [Fact]
    public void Both_kinds_of_file_give_the_same_song()
    {
        // Two tempos and time signatures, chords that end apart, every mark, open notes, phrases, solos and sections.
        var midi = Midi(
            Track("", Tempo(0, 500_000), Signature(0, 4, 2), Tempo(4 * Beat, 250_000), Signature(4 * Beat, 6, 3)),
            Track("EVENTS", Text(0, "[section Intro]"), Text(4 * Beat, "[section solo_1]"), Text(12 * Beat, "[end]")),
            Track("PART GUITAR", Text(0, "[ENHANCED_OPENS]"),
                Key(0, 60, 10), Key(0, 72, 10), Key(0, 84, Beat), Key(0, 116, 2 * Beat), Key(4 * Beat, 103, 2 * Beat),
                Key(0, Expert, Beat), Key(0, Expert + 1, 2 * Beat), Key(2 * Beat, Expert + 2, 10), Key(2 * Beat + 120, Expert + 3, 10), // a hammer-on by itself
                Key(2 * Beat + 240, Expert + 4, 10), Key(2 * Beat + 240, Expert + 6, 10), // one that is strummed
                Key(4 * Beat, Expert + 1, 10), Key(4 * Beat, Expert + 5, 10), // one that would be strummed
                Key(5 * Beat, Expert, 10), Key(5 * Beat, 104, 10), Key(6 * Beat, Expert - 1, 3 * Beat)),
            Track("PART BASS", Key(Beat, Expert + 4, Beat)));
        const string chart = @"
            [Song]
            {
              Resolution = 480
            }
            [SyncTrack]
            {
              0 = B 120000
              0 = TS 4
              1920 = B 240000
              1920 = TS 6 3
            }
            [Events]
            {
              0 = E ""section Intro""
              1920 = E ""section solo_1""
              5760 = E ""end""
            }
            [EasySingle]
            {
              0 = N 0 0
            }
            [MediumSingle]
            {
              0 = N 0 0
            }
            [HardSingle]
            {
              0 = N 0 480
            }
            [ExpertSingle]
            {
              0 = N 0 480
              0 = N 1 960
              0 = S 2 960
              960 = N 2 0
              1080 = N 3 0
              1200 = N 4 0
              1200 = N 5 0
              1920 = E solo
              1920 = N 1 0
              1920 = N 5 0
              2400 = N 0 0
              2400 = N 6 0
              2879 = E soloend
              2880 = N 7 1440
            }
            [ExpertDoubleBass]
            {
              480 = N 4 480
            }";

        var (one, other) = (Everything(Read(midi, new SongIni(""))), Everything(new SongChart(ChartFile.Read(Encoding.UTF8.GetBytes(chart), new SongIni("")), new SongIni(""))));

        Assert.Contains("\"Style\":2", one);
        Assert.Equal(one, other);

        static string Everything(SongChart song) => JsonSerializer.Serialize(song, new JsonSerializerOptions { IncludeFields = true });
    }

    /// <summary>The games from World Tour on have a file each for the kick, the snare, the toms and the cymbals.</summary>
    [Theory]
    [InlineData("drums_1.ogg drums_2.ogg drums_3.ogg drums_4.ogg", "drums_1.ogg drums_2.ogg drums_3.ogg drums_4.ogg")]
    [InlineData("drums.ogg drums_1.ogg drums_2.ogg", "drums_1.ogg drums_2.ogg")]
    [InlineData("drums.ogg drums_1.ogg", "drums.ogg")]
    [InlineData("Drums_1.ogg drums_1.mp3", "drums_1.mp3")]
    [InlineData("drums_2.ogg drums_1 (1).ogg", "drums_2.ogg")]
    [InlineData("drums.ogg", "drums.ogg")]
    public void Drums_can_be_in_more_than_one_file(string files, string expected)
    {
        Directory.CreateDirectory(_folder);
        foreach (var file in files.Split(".ogg ").Select(file => file.Contains('.') ? file : file + ".ogg")) File.WriteAllText(Path.Combine(_folder, file), "");
        File.WriteAllText(Path.Combine(_folder, "song.ini"), "name = A");
        File.WriteAllBytes(Path.Combine(_folder, "notes.mid"), Midi(Track("PART GUITAR", Key(0, Expert, 10))));

        var song = new SongFolder("id", _folder);

        Assert.Equal(new[] { Recording.Drums }, song.Recordings.Keys);
        Assert.Equal(expected.Split(' '), song.Recordings[Recording.Drums].Select(file => Path.GetFileName(file).ToLowerInvariant()));
    }

    [Fact]
    public void A_song_folder_has_a_file_for_each_recording()
    {
        Directory.CreateDirectory(_folder);
        foreach (var file in new[] { "song.ogg", "guitar.MP3", "preview.ogg", "album.png", "notes.txt" }) File.WriteAllText(Path.Combine(_folder, file), "");
        File.WriteAllText(Path.Combine(_folder, "song.ini"), "name = A\nyear = , 2007");
        File.WriteAllBytes(Path.Combine(_folder, "notes.mid"), Midi(Track("PART GUITAR", Key(0, Expert, 10))));

        var song = new SongFolder("id", _folder);

        Assert.Equal(new[] { Recording.Backing, Recording.Guitar }, song.Recordings.Keys.OrderBy(recording => recording));
        Assert.Equal(("A", "Unknown artist", 2007, Path.Combine(_folder, "album.png")), (song.Title, song.Artist, song.Year, song.Cover));
        Assert.Equal(Path.Combine(_folder, "preview.ogg"), song.Preview);
        Assert.Single(song.ReadChart().Lead!.Levels[3]);
    }

    [Fact]
    public void The_notes_are_in_a_midi_file_or_else_in_a_chart_file()
    {
        Directory.CreateDirectory(_folder);
        foreach (var file in new[] { "song.ogg", "song.ini" }) File.WriteAllText(Path.Combine(_folder, file), "");
        Assert.Throws<InvalidDataException>(() => new SongFolder("id", _folder));

        File.WriteAllText(Path.Combine(_folder, "notes.chart"), "[ExpertSingle]\n{\n0 = N 0 0\n9 = N 0 0\n}");
        Assert.Equal(2, new SongFolder("id", _folder).ReadChart().Lead!.Levels[3].Count);

        File.WriteAllBytes(Path.Combine(_folder, "notes.mid"), Midi(Track("PART GUITAR", Key(0, Expert, 10))));
        Assert.Single(new SongFolder("id", _folder).ReadChart().Lead!.Levels[3]);
    }

    [Theory]
    [InlineData("preview.mp3", "36780", 0)] // the file is the preview
    [InlineData(null, "36780", 36.78)]
    [InlineData(null, "-1", 60)] // not known, so a third of the song
    [InlineData(null, "", 60)]
    public void A_preview_starts_where_the_song_says(string? preview, string start, double seconds)
    {
        Directory.CreateDirectory(_folder);
        foreach (var file in new[] { "song.ogg", "notes.mid", preview }.OfType<string>()) File.WriteAllText(Path.Combine(_folder, file), "");
        File.WriteAllText(Path.Combine(_folder, "song.ini"), $"name = A\npreview_start_time = {start}");
        Assert.Equal(seconds, new SongFolder("id", _folder).PreviewStart(180), 3);
    }

    [Theory]
    [InlineData("Guitar Battle vs. Someone Real", "Guitar Battle vs. Jon Protello")]
    [InlineData("Someone Real Guitar Battle", "Guitar Battle vs. Jon Protello")]
    [InlineData("The Devil Went Down to Georgia", "The Devil Went Down to Georgia")]
    public void A_guitar_battle_is_named_after_our_boss(string name, string title)
    {
        Directory.CreateDirectory(_folder);
        foreach (var file in new[] { "song.ogg", "notes.mid" }) File.WriteAllText(Path.Combine(_folder, file), "");
        File.WriteAllText(Path.Combine(_folder, "song.ini"), $"name = {name}\nloading_phrase = Someone Real wants to battle!");
        var (ours, theirs) = (new SongFolder("id", _folder, "Jon Protello"), new SongFolder("id", _folder));
        Assert.Equal((title, title == name), (ours.Title, ours.LoadingPhrase.Length > 0));
        Assert.Equal((name, "Someone Real wants to battle!"), (theirs.Title, theirs.LoadingPhrase));
    }

    [Theory]
    [InlineData("Slow Ride", "Foghat", 250.975, true)]
    [InlineData("SLOW  <b>Ride</b> ", "foghat", 252.5, true)] // written or measured in another way
    [InlineData("Slow Ride", "Foghat", null, true)]
    [InlineData("Slow Ride", "Foghat", 240.0, false)] // another version
    [InlineData("Slow Ride (Co-op)", "Foghat", 250.975, false)]
    [InlineData("Slow Ride", "Someone else", 250.975, false)]
    public void A_song_is_a_double_if_another_mod_adds_the_same_one(string title, string artist, double? seconds, bool isDouble)
    {
        var ours = new ListedSong[] { new("ours", "Slow Ride", "Foghat", 250.975), new("alone", "Barracuda", "Heart", 260) };

        Assert.Equal(isDouble ? new[] { "ours" } : Array.Empty<string>(), SongDoubles.Find(ours, new ListedSong[] { new("theirs", title, artist, seconds) }));
    }

    [Fact]
    public void Without_a_length_in_song_ini_the_title_and_artist_are_enough()
    {
        var ours = new ListedSong[] { new("ours", "Infected", "Bad Religion", null) };

        Assert.Equal(new[] { "ours" }, SongDoubles.Find(ours, new ListedSong[] { new("theirs", "Infected", "Bad Religion", 250) }));
        Assert.Empty(SongDoubles.Find(ours, Array.Empty<ListedSong>()));
    }

    [Fact]
    public void One_version_that_is_as_long_is_enough_and_each_of_ours_is_looked_at()
    {
        var ours = new ListedSong[] { new("a", "Stellar", "Incubus", 212.28), new("b", "Stellar", "Incubus", 205.801), new("c", "Stellar", "Incubus", 100) };
        var others = new ListedSong[] { new("x", "Stellar", "Incubus", 205.801), new("y", "Stellar", "Incubus", 212.28) };

        Assert.Equal(new[] { "a", "b" }, SongDoubles.Find(ours, others).OrderBy(id => id));
    }

    [Fact]
    public void A_guitar_battle_is_compared_by_the_name_in_its_folder()
    {
        Directory.CreateDirectory(_folder);
        foreach (var file in new[] { "song.ogg", "notes.mid" }) File.WriteAllText(Path.Combine(_folder, file), "");
        File.WriteAllText(Path.Combine(_folder, "song.ini"), "name = Guitar Battle vs. Someone Real\nartist = Someone Real\nsong_length = 180500");

        Assert.Equal(new ListedSong("id", "Guitar Battle vs. Someone Real", "Someone Real", 180.5), ListedSong.Of(new SongFolder("id", _folder, "Jon Protello")));
    }

    [Fact]
    public void A_song_without_sound_is_refused()
    {
        Directory.CreateDirectory(_folder);
        File.WriteAllText(Path.Combine(_folder, "song.ini"), "name = A");
        File.WriteAllBytes(Path.Combine(_folder, "notes.mid"), Midi());
        Assert.Throws<InvalidDataException>(() => new SongFolder("id", _folder));
    }

    [Fact]
    public void Songs_are_called_after_their_place_in_the_career()
    {
        var tiers = Gh3Songs.Tiers.Select(GhSetlists.Gh3.IdsOf).ToList();

        Assert.Equal(new[] { "stagehero_gh3_2.1", "stagehero_gh3_2.2", "stagehero_gh3_2.3", "stagehero_gh3_2.4", "stagehero_gh3_2boss", "stagehero_gh3_2enc" }, tiers[1].All);
        Assert.Equal(Gh3Songs.Tiers.Select(tier => tier.All.Count()), tiers.Select(tier => tier.All.Count()));
        Assert.Equal(GhSetlists.Gh3.SongCount, tiers.SelectMany(tier => tier.All).Distinct().Count());
        Assert.All(tiers.SelectMany(tier => tier.All), id => Assert.True(Song.IsCustom(id)));
    }

    private sealed record Event(int Tick, byte[] Data);

    /// <summary>What the drummer and the singer do in a midi file. A yellow note is a cymbal, unless it is marked as a tom.</summary>
    [Fact]
    public void The_drums_and_the_words_are_read_too()
    {
        var notes = SongMidi.Read(Midi(
            Track("PART DRUMS", Key(0, 96, 10), Key(0, 97, 10), Key(Beat, 95, 10), Key(Beat, 98, 10), Key(2 * Beat, 98, 10), Key(2 * Beat, 110, 10), Key(3 * Beat, 100, 10), Key(4 * Beat, 84, 10)),
            Track("PART VOCALS", Text(0, "Hel-"), Key(0, 60, Beat), Text(Beat, "+"), Key(Beat, 62, Beat), Text(2 * Beat, "[idle]"), Text(3 * Beat, "lo"), Key(3 * Beat, 64, 20), Key(3 * Beat, 105, 900))), new SongIni(""));
        Assert.Equal(new[] { (0L, DrumHit.Kick | DrumHit.Snare), (Beat, DrumHit.Kick | DrumHit.HiHat), (2L * Beat, DrumHit.HighTom), (3L * Beat, DrumHit.Crash) }, notes.Drums);
        Assert.Equal(new[] { (0L, (long)Beat), (3L * Beat, 3L * Beat + 20) }, notes.Words);

        var without = SongMidi.Read(Midi(Track("PART GUITAR", Key(0, Expert, 10)), Track("EVENTS", Text(Beat, "lyric Hey"))), new SongIni(""));
        Assert.Empty(without.Drums);
        Assert.Equal((long)Beat, Assert.Single(without.Words).Start);
    }

    private static SongChart Read(byte[] midi, SongIni ini) => new(SongMidi.Read(midi, ini), ini);

    private static SongChart Chart(string ini, params Event[] events) => Read(Midi(Track("PART GUITAR", events)), new SongIni(ini));

    private static Event Key(int tick, int key, int length) => new(tick, new[] { (byte)key, (byte)(length >> 8), (byte)length });

    private static Event Text(int tick, string text) => new(tick, new byte[] { 0xFF, 1, (byte)text.Length }.Concat(Encoding.ASCII.GetBytes(text)).ToArray());

    private static Event Tempo(int tick, int perBeat) => new(tick, new byte[] { 0xFF, 0x51, 3, (byte)(perBeat >> 16), (byte)(perBeat >> 8), (byte)perBeat });

    private static Event Signature(int tick, int beats, int unitPower) => new(tick, new byte[] { 0xFF, 0x58, 4, (byte)beats, (byte)unitPower, 24, 8 });

    private static byte[] Track(string name, params Event[] events)
    {
        // A key is one event here, and going down and up in the file.
        var all = events.SelectMany(item => item.Data[0] == 0xFF ? new[] { item } : new Event[]
        {
            new(item.Tick, new byte[] { 0x90, item.Data[0], 100 }), new(item.Tick + (item.Data[1] << 8) + item.Data[2], new byte[] { 0x90, item.Data[0], 0 }),
        }).OrderBy(item => item.Tick).ToList();
        var data = new List<byte> { 0, 0xFF, 3, (byte)name.Length };
        data.AddRange(Encoding.ASCII.GetBytes(name));
        var last = 0;
        foreach (var item in all)
        {
            var wait = item.Tick - last;
            data.AddRange(new[] { (byte)(0x80 | (wait >> 14)), (byte)(0x80 | ((wait >> 7) & 0x7F)), (byte)(wait & 0x7F) });
            data.AddRange(item.Data);
            last = item.Tick;
        }

        data.AddRange(new byte[] { 0, 0xFF, 0x2F, 0 });
        return Encoding.ASCII.GetBytes("MTrk").Concat(new[] { (byte)(data.Count >> 24), (byte)(data.Count >> 16), (byte)(data.Count >> 8), (byte)data.Count }).Concat(data).ToArray();
    }

    private static byte[] Midi(params byte[][] tracks) =>
        Encoding.ASCII.GetBytes("MThd").Concat(new byte[] { 0, 0, 0, 6, 0, 1, 0, (byte)tracks.Length, Beat >> 8, Beat & 0xFF }).Concat(tracks.SelectMany(track => track)).ToArray();

    [Fact]
    public void Songs_are_found_up_to_four_folders_deep()
    {
        using var files = new Folder();
        files.Add("a", "[song]\nname = Slow Ride\nartist = Foghat", "notes.mid");
        files.Add("1/2/3/4", "[song]\nname = Deep", "notes.mid");
        files.Add("1/2/3/4/5", "[song]\nname = Too deep", "notes.mid");
        files.Add("chart", "[song]\nname = Only a chart", "notes.chart");
        files.Add("both", "[song]\nname = Both", "notes.mid", "notes.chart");
        files.Add("nothing", "[song]\nname = No notes");

        var songs = SongSearch.In(files.Path, warning => Assert.Fail(warning));

        Assert.Equal(new[] { "Both", "Deep", "Only a chart", "Slow Ride" }, songs.Select(song => song.Title).OrderBy(title => title));
        Assert.Equal("Foghat", songs.Single(song => song.Title == "Slow Ride").Artist);
    }

    [Fact]
    public void A_song_that_cannot_be_read_is_left_out_with_a_warning()
    {
        using var files = new Folder();
        files.Add("good", "[song]\nname = Good", "notes.mid");
        files.Add("locked", "[song]\nname = Locked", "notes.mid");
        var warnings = new List<string>();

        using var locked = new FileStream(Path.Combine(files.Path, "locked", "song.ini"), FileMode.Open, FileAccess.Read, FileShare.None);
        var songs = SongSearch.In(files.Path, warnings.Add);

        Assert.Equal("Good", songs.Single().Title);
        Assert.Contains("locked", warnings.Single());
    }

    private sealed class Folder : IDisposable
    {
        public string Path { get; } = Directory.CreateDirectory(System.IO.Path.Combine(System.IO.Path.GetTempPath(), $"stagehero-test-{Guid.NewGuid():N}")).FullName;

        public void Add(string name, string ini, params string[] files)
        {
            var folder = Directory.CreateDirectory(System.IO.Path.Combine(Path, name)).FullName;
            File.WriteAllText(System.IO.Path.Combine(folder, "song.ini"), ini);
            foreach (var file in files) File.WriteAllText(System.IO.Path.Combine(folder, file), "");
        }

        public void Dispose() => Directory.Delete(Path, recursive: true);
    }
}
