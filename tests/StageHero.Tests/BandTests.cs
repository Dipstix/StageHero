using StageHero.Loader;
using Xunit;

namespace StageHero.Tests;

public class BandTests
{
    private const int Resolution = 480;
    private const long Beat = 500_000; // at 120 beats a minute
    private const long Bar = 4 * Beat;

    private static readonly DrumMove[] Rolls = { DrumMove.RollSnare, DrumMove.RollHighTom, DrumMove.RollMiddleTom, DrumMove.RollFloorTom };

    [Fact]
    public void Without_marks_the_drums_come_in_after_the_intro_with_a_crash()
    {
        var band = new Band(Song(16, new[] { (0, "[section Intro]"), (4, "[section Verse 1]"), (8, "[section Chorus 1]") }));

        Assert.Equal((0L, DrumMove.Rest), (band.Drums[0].Time, band.Drums[0].Move));
        Assert.Equal((4 * Bar, DrumMove.Crash), (band.Drums[1].Time, band.Drums[1].Move));
        Assert.Equal((4 * Bar + Beat, DrumMove.EighthHiHatSnareFirst, 1f), band.Drums[2]);
        Assert.Contains(band.Drums, drum => drum.Time == 8 * Bar && drum.Move == DrumMove.Crash);
        Assert.Equal(DrumMove.Rest, band.Drums[^1].Move); // when the last note is over
    }

    [Theory]
    [InlineData(4, 2, 120)]
    [InlineData(4, 2, 190)]
    [InlineData(4, 2, 70)]
    [InlineData(3, 2, 120)]
    [InlineData(5, 2, 120)]
    [InlineData(6, 3, 100)]
    [InlineData(12, 3, 100)]
    [InlineData(7, 3, 120)]
    public void The_snare_is_on_the_second_beat_of_a_pair_in_every_kind_of_bar(int beats, int unit, int tempo)
    {
        var song = Song(24, new[] { (0, "[section Verse]"), (9, "[section Chorus]") }, beats: beats, unit: unit, tempo: tempo);
        var band = new Band(song);

        var bars = song.Beats.Where(beat => beat.IsBar).Select(beat => beat.Time).ToList();
        var pulse = unit == 3 ? beats % 3 == 0 ? 3 : 2 : 1; // eighths that one tap of the foot takes
        var step = 60_000_000 / tempo / (unit == 3 ? 2 : 1) * pulse;
        foreach (var snare in SnaresOf(band, song.LastNote - step).Where(snare => !IsFill(band, snare)))
        {
            var place = (snare - bars.Last(bar => bar <= snare + 5000)) / (double)step;
            Assert.InRange(Math.Abs(place - Math.Round(place)), 0, 0.03);
            Assert.Equal(1, (int)Math.Round(place) % 2);
        }
    }

    [Fact]
    public void A_drum_roll_leads_into_a_new_part()
    {
        var band = new Band(Song(16, new[] { (0, "[section Verse 1]"), (8, "[section Chorus 1]") }));

        var before = band.Drums.Where(drum => drum.Time >= 8 * Bar - 2 * Beat && drum.Time < 8 * Bar).ToList();
        Assert.Equal(new[] { 8 * Bar - 2 * Beat, 8 * Bar - Beat }, before.Select(drum => drum.Time));
        Assert.All(before, drum => Assert.Contains(drum.Move, Rolls));
    }

    [Fact]
    public void The_marks_of_the_first_game_say_who_plays_when()
    {
        var song = Song(16, new[] { (0, "drum_off"), (0, "sing_off"), (0, "bass_off"), (2, "drum_normal"), (3, "bass_on"), (4, "sing_on"), (8, "drum_half"), (10, "drum_allbeat"), (12, "sing_off"), (13, "drum_off"), (13, "bass_off") });
        var band = new Band(song);

        Assert.Equal(new[] { DrumMove.Rest, DrumMove.Crash, DrumMove.EighthHiHatSnareFirst, DrumMove.EighthHiHat, DrumMove.EveryBeatHiHat, DrumMove.Rest }, band.Drums.Select(drum => drum.Move));
        Assert.Equal(new[] { 0, 2 * Bar, 2 * Bar + Beat, 8 * Bar, 10 * Bar, 13 * Bar }, band.Drums.Select(drum => drum.Time));
        Assert.Equal(0.5f, band.Drums[3].Speed);
        Assert.InRange(band.Mouths[0].Time, 4 * Bar - Beat, 4 * Bar + Beat);
        Assert.InRange(band.Mouths[^1].Time, 11 * Bar, 12 * Bar);
        Assert.Equal((3 * Bar, 13 * Bar - Beat / 2), (band.Bass[0].Time, band.Bass[^1].Time));
    }

    [Fact]
    public void The_drums_rest_with_the_bass()
    {
        var bass = Enumerable.Range(0, 16 * 4).Where(beat => beat is < 24 or >= 44).ToList();
        var band = new Band(Song(16, new[] { (0, "[section Verse]") }, bass: bass));

        Assert.Contains(band.Drums, drum => drum.Move == DrumMove.Rest && drum.Time > 24 * Beat && drum.Time <= 33 * Beat);
        Assert.Contains(band.Drums, drum => drum.Move != DrumMove.Rest && drum.Time == 44 * Beat);
        Assert.Empty(band.Bass); // the file has it
    }

    [Fact]
    public void Real_drums_are_followed()
    {
        // Four bars with the snare on two and four, four in half time, four with it on every beat, four of nothing and then a roll.
        var hits = new List<(long, int)>();
        for (var beat = 0; beat < 48; beat++)
        {
            var bar = beat / 4;
            hits.Add((beat * Resolution, beat % 2 == 0 ? DrumHit.Kick | DrumHit.HiHat : DrumHit.HiHat));
            if (bar < 4 ? beat % 2 == 1 : bar < 8 ? beat % 4 == 2 : true) hits.Add((beat * Resolution, DrumHit.Snare));
        }

        for (var i = 0; i < 4; i++) hits.Add((67 * Resolution + i * Resolution / 4, DrumHit.FloorTom));
        var band = new Band(Song(20, Array.Empty<(int, string)>(), drums: hits));

        Assert.Equal(new[] { DrumMove.Crash, DrumMove.EighthHiHatSnareFirst, DrumMove.EighthHiHat, DrumMove.EveryBeatHiHat, DrumMove.Rest }, band.Drums.Take(5).Select(drum => drum.Move));
        Assert.Contains(band.Drums, drum => drum.Time == 67 * Beat && drum.Move == DrumMove.RollFloorTom);
        Assert.Equal(hits.Count(hit => (hit.Item2 & DrumHit.Kick) != 0), band.Kicks.Count);
    }

    [Fact]
    public void The_singer_sings_the_verse_and_the_chorus_but_not_the_solo()
    {
        var band = new Band(Song(20, new[] { (0, "[section Intro]"), (4, "[section Verse 1]"), (8, "[section Chorus riff]"), (10, "[section Chorus 1]"), (14, "[section Gtr Solo A]") }));

        var open = band.Mouths.Where(mouth => mouth.Shape != Mouth.Closed).Select(mouth => mouth.Time).ToList();
        Assert.All(open, time => Assert.True(time is > 4 * Bar - Beat and < 8 * Bar or > 10 * Bar - Beat and < 14 * Bar, $"{time}"));
        Assert.InRange(open.Count, 40, 120);
        Assert.Equal(band.Mouths.Select(mouth => mouth.Time).Distinct().OrderBy(time => time), band.Mouths.Select(mouth => mouth.Time));
        Assert.Equal(Mouth.Closed, band.Mouths[^1].Shape);
    }

    [Fact]
    public void Real_words_are_sung_when_they_come()
    {
        var words = new[] { (0L, 240L), (480L, 480L), (960L, 1440L) };
        var band = new Band(Song(4, new[] { (0, "[section Verse]") }, words: words));

        Assert.Equal(new[] { 0, Beat, 2 * Beat }, band.Mouths.Where(mouth => mouth.Shape is not (Mouth.Closed or Mouth.Mbp or Mouth.Lntd)).Select(mouth => mouth.Time));
    }

    [Fact]
    public void Nobody_sings_in_a_song_without_words_or_in_a_battle()
    {
        Assert.Empty(new Band(Song(8, new[] { (0, "[section Riff 1]"), (4, "[section Fast solo]") })).Mouths);
        Assert.Empty(new Band(Song(8, new[] { (0, "[section First blood]"), (4, "[section Your turn]") }, isBattle: true)).Mouths);
    }

    [Fact]
    public void A_new_tempo_starts_the_move_again_so_that_it_stays_on_the_beat()
    {
        var notes = Notes(16, new[] { (0, "[section Verse]") }) with { Tempos = new[] { (0L, 500_000L), (6L * 4 * Resolution, 480_000L) } };
        var band = new Band(new SongChart(notes, new SongIni("")));

        Assert.Contains(band.Drums, drum => drum.Time == 6 * Bar && drum.Move == DrumMove.EighthHiHat);
    }

    [Fact]
    public void Drums_and_words_are_read_from_a_text_file()
    {
        const string file = "[Song]\n{\n Resolution = 480\n}\n[SyncTrack]\n{\n 0 = B 120000\n}\n[Events]\n{\n 0 = E \"section Verse\"\n 480 = E \"lyric Hey\"\n}\n[ExpertSingle]\n{\n 0 = N 0 0\n}\n[ExpertDrums]\n{\n 0 = N 0 0\n 480 = N 1 0\n 480 = N 2 0\n 480 = N 66 0\n 960 = N 3 0\n}\n";
        var notes = ChartFile.Read(System.Text.Encoding.UTF8.GetBytes(file), new SongIni(""));

        Assert.Equal(new[] { (0L, DrumHit.Kick), (480L, DrumHit.Snare | DrumHit.HiHat), (960L, DrumHit.MiddleTom) }, notes.Drums);
        Assert.Equal(new[] { (480L, 480L) }, notes.Words);
    }

    /// <summary>When the snare is heard in the moves that keep a beat, as the game's own songs use them.</summary>
    private static IEnumerable<long> SnaresOf(Band band, long end)
    {
        for (var i = 0; i < band.Drums.Count; i++)
        {
            var (time, move, _) = band.Drums[i];
            if ((int)move is not (>= 3 and <= 18)) continue;
            var until = i + 1 < band.Drums.Count ? band.Drums[i + 1].Time : end;
            var beat = 500_000 / (double)band.Drums[i].Speed * _quarter / 500_000;
            var first = (int)move is >= 7 and <= 10 or >= 15 ? 0 : 1;
            for (var at = time + first * beat; at < until - 5000; at += 2 * beat) yield return (long)at;
        }
    }

    [ThreadStatic] private static double _quarter;

    private static bool IsFill(Band band, long time) => Rolls.Contains(band.Drums.Last(drum => drum.Time <= time + 5000).Move);

    private static SongChart Song(int bars, (int Bar, string Text)[] texts, int beats = 4, int unit = 2, int tempo = 120, IReadOnlyList<int>? bass = null, IReadOnlyList<(long, int)>? drums = null, IReadOnlyList<(long, long)>? words = null, bool isBattle = false)
    {
        _quarter = 60_000_000d / tempo;
        var notes = Notes(bars, texts, beats, unit) with { Tempos = new[] { (0L, 60_000_000L / tempo) }, Drums = drums ?? Array.Empty<(long, int)>(), Words = words ?? Array.Empty<(long, long)>() };
        return new(bass is null ? notes : notes with { Bass = Part(bass.Select(beat => (long)beat * Resolution)) }, new SongIni(""), isBattle);
    }

    private static SongNotes Notes(int bars, (int Bar, string Text)[] texts, int beats = 4, int unit = 2)
    {
        var beat = Resolution * 4 >> unit;
        return new(Resolution, new[] { (0L, 500_000L) }, new[] { (0L, beats, unit) }, texts.Select(text => ((long)text.Bar * beats * beat, text.Text)).ToList(), Array.Empty<(long, bool)>(),
            Part(Enumerable.Range(0, bars * beats).Select(at => (long)at * beat)), null, null);
    }

    private static TickPart Part(IEnumerable<long> ticks)
    {
        var notes = ticks.Select(tick => new TickNote(tick, 2, NoteStyle.Strum, Array.Empty<(long, int)>())).ToList();
        return new(Enumerable.Repeat((IReadOnlyList<TickNote>)notes, 4).ToList(), Array.Empty<(long, long)>(), Array.Empty<(long, long)>());
    }
}
