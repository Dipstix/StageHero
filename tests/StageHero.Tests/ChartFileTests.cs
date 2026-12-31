using System.Text;
using StageHero.Loader;
using Xunit;

namespace StageHero.Tests;

/// <summary>Songs with 192 ticks to a beat and, unless it changes, half a second to a beat.</summary>
[Collection(Alone.Name)]
public class ChartFileTests
{
    [Fact]
    public void Notes_have_their_lanes_times_and_lengths()
    {
        var notes = Expert("0 = N 0 0", "192 = N 1 96", "192 = N 4 192", "384 = N 7 10");

        Assert.Equal(new[] { (0L, 0L, 2), (192, 500_000L, 4 + 32), (384, 1_000_000L, 1) }, notes.Select(note => (note.Tick, note.Time, note.Lanes)));
        Assert.Equal(new[] { new HeldNote(288, 750_000, 4), new HeldNote(384, 1_000_000, 32) }, notes[1].Held);
        Assert.Equal((0, 10), (notes[0].Held.Count, notes[2].Held[0].EndTick - 384)); // also a short one is held
    }

    [Theory]
    [InlineData(65, NoteStyle.HammerOn)]
    [InlineData(66, NoteStyle.Strum)]
    public void Close_notes_are_hammer_ons(int distance, NoteStyle style) => Assert.Equal(style, Expert("0 = N 0 0", $"{distance} = N 1 0")[1].Style);

    [Fact]
    public void The_same_note_again_and_chords_are_strummed_and_a_mark_turns_that_around()
    {
        Assert.Equal(NoteStyle.Strum, Last("0 = N 0 0", "48 = N 0 0"));
        Assert.Equal(NoteStyle.Strum, Last("0 = N 0 0", "48 = N 1 0", "48 = N 2 0"));
        Assert.Equal(NoteStyle.HammerOn, Last("0 = N 0 0", "0 = N 1 0", "48 = N 1 0")); // not in a notes.mid
        Assert.Equal(NoteStyle.Strum, Last("0 = N 0 0", "48 = N 1 0", "48 = N 5 0"));
        Assert.Equal(NoteStyle.HammerOn, Last("0 = N 0 0", "960 = N 5 0", "960 = N 1 0"));
        Assert.Equal(NoteStyle.Tap, Last("0 = N 0 0", "48 = N 1 0", "48 = N 5 0", "48 = N 6 0"));
        Assert.Single(Expert("0 = N 0 0", "48 = N 5 0")); // a mark is no note

        static NoteStyle Last(params string[] lines) => Expert(lines)[^1].Style;
    }

    [Fact]
    public void A_fret_is_let_go_for_its_next_note()
    {
        var notes = Expert("0 = N 0 400", "0 = N 1 400", "192 = N 0 0", "384 = N 2 0");
        Assert.Equal(new[] { (192L, 2), (400L, 4) }, notes[0].Held.Select(held => (held.EndTick, held.Lanes)));
    }

    [Fact]
    public void The_tempo_and_the_time_signature_can_change()
    {
        var chart = Read("[SyncTrack]\n{\n0 = TS 3\n0 = B 120000\n0 = A 5\n384 = B 240000\n576 = TS 6 3\n}\n[ExpertSingle]\n{\n384 = N 0 0\n768 = N 0 0\n}");

        Assert.Equal(new[] { 1_000_000L, 1_500_000L }, chart.Lead!.Levels[3].Select(note => note.Time));
        Assert.Equal(new[] { (0L, 3, 2), (576, 6, 3) }, chart.Signatures);
        Assert.Contains(chart.Beats, beat => beat.IsBar && beat.Time > chart.LastNote);
    }

    [Theory]
    [InlineData("Offset = 0.5", "", 500_000)]
    [InlineData("Offset = \"0.5\"", "", 500_000)]
    [InlineData("Offset = 0.5", "delay = 0", 500_000)] // some programs always write one
    [InlineData("Offset = 0.5", "delay = -20", -20_000)]
    [InlineData("Offset = 1e9", "", 0)]
    [InlineData("Name = \"Offset\"", "", 0)]
    public void The_notes_can_be_later_than_the_sound(string about, string ini, long time) =>
        Assert.Equal(time, Read($"[Song]\n{{\n{about}\n}}\n[ExpertSingle]\n{{\n0 = N 0 0\n}}", ini).Lead!.Levels[3][0].Time);

    [Fact]
    public void Power_phrases_and_solos_are_those_of_the_hardest_level()
    {
        var part = Read("[EasySingle]\n{\n0 = N 0 0\n0 = S 2 10\n}\n[ExpertSingle]\n{\n0 = N 0 0\n0 = E solo\n192 = S 2 192\n192 = E soloend\n192 = E solo\n384 = E soloend\n400 = S 1 10\n}").Lead!;

        Assert.Equal((500_000L, 1_000_000L), Assert.Single(part.Powers));
        Assert.Equal(new[] { (0L, 500_000L), (500_000L, 1_002_604L) }, part.Solos); // the note at the very end is in it
    }

    [Fact]
    public void Every_level_and_the_other_guitar_have_a_part_of_their_own()
    {
        var chart = Read("[EasySingle]\n{\n0 = N 0 0\n}\n[HardSingle]\n{\n0 = N 1 0\n9 = N 1 0\n}\n[MediumDoubleRhythm]\n{\n0 = N 2 0\n}\n[ExpertDoubleGuitar]\n{\n0 = N 3 0\n}");

        Assert.Equal(new[] { 1, 0, 2, 0 }, chart.Lead!.Levels.Select(level => level.Count));
        Assert.Equal((8, false), (chart.Second!.Levels[1][0].Lanes, chart.SecondIsBass));
        Assert.True(Read("[ExpertDoubleBass]\n{\n0 = N 2 0\n}\n[ExpertDoubleRhythm]\n{\n0 = N 3 0\n}").SecondIsBass);
    }

    [Fact]
    public void Sections_get_a_readable_name_and_the_song_ends_where_it_says()
    {
        var chart = Read("[Events]\n{\n0 = E \"section guitar_solo_1\"\n10 = E \"lyric la\"\n1536 = E \"end\"\n}\n[ExpertSingle]\n{\n0 = N 0 0\n}");
        Assert.Equal((0L, "Guitar solo 1"), Assert.Single(chart.Sections));
        Assert.Equal(4_000_000L, chart.End);
    }

    [Theory]
    [InlineData("utf-8")]
    [InlineData("utf-16")]
    public void It_can_be_saved_in_more_than_one_way(string encoding)
    {
        var kind = Encoding.GetEncoding(encoding);
        var file = kind.GetPreamble().Concat(kind.GetBytes("[Song]\r\n{\r\n  Resolution = 480\r\n}\r\n[ExpertSingle]\r\n{\r\n  480 = N 0 0\r\n}\r\n")).ToArray();
        Assert.Equal((480, 500_000L), (Of(file).Resolution, Of(file).Lead!.Levels[3][0].Time));
    }

    [Fact]
    public void Sections_can_be_written_by_an_old_program()
    {
        var file = Encoding.Latin1.GetBytes("[Events]\n{\n0 = E \"section Café\"\n}\n[ExpertSingle]\n{\n0 = N 0 0\n}");
        Assert.Equal("Café", Of(file).Sections[0].Name);
    }

    [Fact]
    public void Tabs_and_quotes_can_be_around_the_numbers()
    {
        var chart = Read("[Song]\n{\n\tResolution = \"480\"\n}\n[Events]\n{\n0\t=\tE\t\"section A\"\n}\n[ExpertSingle]\n{\n480\t=\tN\t0\t96\n}");
        Assert.Equal((480, 500_000L, 576L), (chart.Resolution, chart.Lead!.Levels[3][0].Time, chart.Lead.Levels[3][0].Held[0].EndTick));
        Assert.Equal("A", chart.Sections[0].Name);
    }

    [Fact]
    public void Of_two_parts_with_one_name_the_first_with_something_in_it_counts() =>
        Assert.Equal(5, Assert.Single(Read("[ExpertSingle]\n{\n}\n[ExpertSingle]\n{\n5 = N 0 0\n}\n[ExpertSingle]\n{\n6 = N 0 0\n}").Lead!.Levels[3]).Tick);

    [Fact]
    public void A_time_signature_long_after_the_song_does_no_harm()
    {
        var chart = Read("[SyncTrack]\n{\n0 = TS 4\n90000000 = TS 3\n}\n[ExpertSingle]\n{\n0 = N 0 0\n}");
        Assert.Equal((0L, 4, 2), Assert.Single(chart.Signatures));
    }

    [Theory]
    [InlineData("", "It has no parts such as [ExpertSingle], so it may be damaged or another kind of file.")]
    [InlineData("[Song]\nResolution = 0", "Its Resolution is not a usable number.")]
    [InlineData("[ExpertSingle]\n99999999 = N 0 0", "It seems to be damaged.")]
    public void It_says_which_file_is_no_good_and_why(string text, string why)
    {
        var folder = Directory.CreateDirectory(Path.Combine(Path.GetTempPath(), $"StageHero-{Guid.NewGuid():N}")).FullName;
        try
        {
            foreach (var (name, content) in new[] { ("song.ini", ""), ("song.ogg", ""), ("notes.chart", text) }) File.WriteAllText(Path.Combine(folder, name), content);
            Assert.Equal($"Its notes.chart cannot be read. {why}", Assert.Throws<InvalidDataException>(() => new SongFolder("id", folder).ReadChart()).Message);
        }
        finally { Directory.Delete(folder, true); }
    }

    [Fact]
    public void Lines_that_make_no_sense_are_left_out()
    {
        var notes = Expert("x = N 0 0", "= N 0 0", "-5 = N 0 0", "5 =", "6 = N", "7 = N x 0", "8 = N 9 0", "99999999999999999999 = N 0 0", "999999999999 = N 0 0", "9 = N 0 -50", "10 = N 1 x", $"{long.MinValue} = N 0 0", $"11 = N 2 {long.MinValue}");
        Assert.Equal(new[] { (9L, 2, 0), (10, 4, 0), (11, 8, 0) }, notes.Select(note => (note.Tick, note.Lanes, note.Held.Count)));
    }

    [Theory]
    [InlineData("")]
    [InlineData("This is not a song at all")]
    [InlineData("[Song]\nResolution = 0")]
    [InlineData("[Song]\nResolution = 99999999")]
    [InlineData("[Song]\nResolution = many")] // the times would all be wrong
    [InlineData("[Song]\nResolution = 0.5")]
    [InlineData("[ExpertSingle]\n99999999 = N 0 0")] // hours
    [InlineData("[SyncTrack]\n0 = B 100000000\n[ExpertSingle]\n9999999 = N 0 0")] // a short song with very many beats
    public void Something_else_or_a_damaged_one_is_refused(string text) => Assert.Throws<InvalidDataException>(() => Read(text));

    [Fact]
    public void Damage_gives_what_is_left_or_a_clear_error()
    {
        var random = new Random(1);
        var whole = Encoding.UTF8.GetBytes("[Song]\n{\nResolution = 192\nOffset = 0\n}\n[SyncTrack]\n{\n0 = TS 4\n0 = B 120000\n768 = B 90000\n}\n[Events]\n{\n0 = E \"section A\"\n}\n[ExpertSingle]\n{\n" + string.Concat(Enumerable.Range(0, 60).Select(i => $"{i * 96} = N {i % 8} {i % 3 * 40}\n{i * 96} = S 2 90\n")) + "}\n");
        for (var i = 0; i < 3000; i++)
        {
            var bytes = (byte[])whole.Clone();
            for (var n = 0; n < 5; n++) bytes[random.Next(bytes.Length)] = (byte)random.Next(256);
            try { Assert.InRange(Of(bytes).Beats.Count, 0, 20_000); }
            catch (InvalidDataException) { }
        }
    }

    [Fact]
    public void A_long_file_is_read_fast()
    {
        var clock = System.Diagnostics.Stopwatch.StartNew(); // about a second, but minutes if each line would look at all others
        Assert.Equal(300_000, Expert(Enumerable.Range(0, 300_000).Select(i => $"{i} = N {i % 5} 20").ToArray()).Count);
        Assert.True(clock.Elapsed.TotalSeconds < 20, $"It took {clock.Elapsed.TotalSeconds:0.0} seconds.");
    }

    [Fact]
    public void A_strange_offset_does_not_hold_up_the_start()
    {
        var clock = System.Diagnostics.Stopwatch.StartNew();
        Read($"[Song]\n{{\nOffset = {new string('<', 4_000_000)}\n}}\n[ExpertSingle]\n{{\n0 = N 0 0\n}}"); // minutes, if each letter would look at all others
        Assert.True(clock.Elapsed.TotalSeconds < 10, $"It took {clock.Elapsed.TotalSeconds:0.0} seconds.");
    }

    private static IReadOnlyList<ChartNote> Expert(params string[] lines) => Read($"[ExpertSingle]\n{{\n{string.Join('\n', lines)}\n}}").Lead!.Levels[3];

    private static SongChart Read(string text, string ini = "") => Of(Encoding.UTF8.GetBytes(text), ini);

    private static SongChart Of(byte[] file, string ini = "") => new(ChartFile.Read(file, new SongIni(ini)), new SongIni(ini));
}
