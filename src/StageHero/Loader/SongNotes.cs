namespace StageHero.Loader;

/// <summary>A note as the file of a song has it. A tick is the file's own unit of time.</summary>
/// <param name="Lanes">Which frets: 1 is an open note, 2 is green and 32 is orange.</param>
/// <param name="Held">Until when which of them are held, in order.</param>
public sealed record TickNote(long Tick, int Lanes, NoteStyle Style, IReadOnlyList<(long End, int Lanes)> Held);

/// <summary>What one guitar plays.</summary>
/// <param name="Levels">From easy to expert.</param>
/// <param name="Powers">The phrases that give Stage Power. The tick at the end is not in them anymore.</param>
public sealed record TickPart(IReadOnlyList<IReadOnlyList<TickNote>> Levels, IReadOnlyList<(long Start, long End)> Powers, IReadOnlyList<(long Start, long End)> Solos)
{
    public bool IsEmpty => Levels.All(level => level.Count == 0);

    public bool HasEveryLevel => Levels.All(level => level.Count > 0);
}

/// <summary>What a drummer hits, as bits that can be together.</summary>
public static class DrumHit
{
    public const int Kick = 1, Snare = 2, HighTom = 4, MiddleTom = 8, FloorTom = 16, HiHat = 32, Ride = 64, Crash = 128;
}

/// <summary>What the notes of a song say, whichever kind of file they are in: <see cref="SongMidi"/> reads one kind and <see cref="ChartFile"/> the other.</summary>
/// <param name="Resolution">The number of ticks in a quarter note.</param>
/// <param name="Tempos">In order, and the first is at the start. The time is in microseconds for a quarter note.</param>
/// <param name="Signatures">In order, and the first is at the start. A unit power of 2 is a quarter note, and 3 an eighth.</param>
/// <param name="Events">Texts for the whole song, such as where its sections begin.</param>
/// <param name="Beats">The lines over the highway, if the file has its own.</param>
/// <param name="Delay">How much later the notes are than the file says, in microseconds, if song.ini has nothing about it.</param>
public sealed record SongNotes(
    int Resolution, IReadOnlyList<(long Tick, long PerQuarter)> Tempos, IReadOnlyList<(long Tick, int Beats, int UnitPower)> Signatures,
    IReadOnlyList<(long Tick, string Text)> Events, IReadOnlyList<(long Tick, bool IsBar)> Beats, TickPart? Lead, TickPart? Bass, TickPart? Rhythm, long Delay = 0)
{
    /// <summary>What the drums play on expert, in order, if the file has them. See <see cref="DrumHit"/>.</summary>
    public IReadOnlyList<(long Tick, int Lanes)> Drums { get; init; } = Array.Empty<(long, int)>();

    /// <summary>When each word is sung, in order, if the file has them. The end can be the same as the start, and then nobody knows it.</summary>
    public IReadOnlyList<(long Start, long End)> Words { get; init; } = Array.Empty<(long, long)>();

    /// <summary>From easy to expert.</summary>
    public const int LevelCount = 4;

    /// <summary>The slowest tempo that a MIDI file can have.</summary>
    public const long SlowestTempo = 0xFFFFFF;

    /// <summary>Many files say "lyric" and a word where it is sung, but not until when.</summary>
    public static List<(long Start, long End)> WordsIn(IEnumerable<(long Tick, string Text)> events) =>
        events.Where(text => text.Text.Trim().StartsWith("lyric ", StringComparison.OrdinalIgnoreCase)).Select(text => (text.Tick, text.Tick)).OrderBy(word => word.Item1).ToList();

    /// <summary>How close to the one before a note has to be to be a hammer-on.</summary>
    public static long CloseTicks(SongIni ini, int resolution) =>
        ini.Number("hopo_frequency") ?? (ini.IsOn("eighthnote_hopo") ? resolution / 2 : resolution * 65 / 192);

    /// <summary>Whether a note is a hammer-on without a mark that says so.</summary>
    /// <param name="afterChords">Also right after a chord that has the same fret in it.</param>
    public static bool IsHammerOn(TickNote? before, long tick, int lanes, long closeTicks, bool afterChords)
    {
        if (before is null || !IsSingle(lanes) || tick - before.Tick > closeTicks) return false;
        return (before.Lanes & lanes) == 0 || (afterChords && !IsSingle(before.Lanes));
    }

    private static bool IsSingle(int lanes) => (lanes & (lanes - 1)) == 0;
}
