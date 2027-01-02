namespace StageHero.Loader;

/// <summary>What is held after a note was hit.</summary>
/// <param name="Lanes">Which frets: 1 is an open note, 2 is green and 32 is orange.</param>
public readonly record struct HeldNote(long EndTick, long EndTime, int Lanes);

public enum NoteStyle { Strum, HammerOn, Tap }

public sealed record ChartNote(long Tick, long Time, int Lanes, NoteStyle Style, IReadOnlyList<HeldNote> Held);

/// <summary>What one guitar plays.</summary>
/// <param name="Levels">From easy to expert.</param>
/// <param name="Powers">The phrases that give Stage Power, from one time to another.</param>
public sealed record GuitarPart(IReadOnlyList<IReadOnlyList<ChartNote>> Levels, IReadOnlyList<(long, long)> Powers, IReadOnlyList<(long, long)> Solos)
{
    /// <summary>It has notes on every difficulty, which a career needs.</summary>
    public bool HasEveryLevel => Levels.All(level => level.Count > 0);
}

/// <summary>The guitar parts of a song, with the time of everything in microseconds.</summary>
public sealed class SongChart
{
    private const long TimeAfterLastNote = 1_500_000;

    // Beyond these a file must be damaged.
    private const long LongestSong = 30 * 60 * 1_000_000L;
    private const int MostBeats = 20_000;

    private static readonly string[] PartNames = { "intro", "verse", "chorus", "bridge", "solo", "outro" };

    private readonly SongNotes _notes;
    private readonly List<(long Tick, long PerQuarter, long Time)> _tempos = new();

    /// <param name="isBattle">A boss plays the second part. That is the rhythm guitar, and the bass only if the other is not complete.</param>
    public SongChart(SongNotes notes, SongIni ini, bool isBattle = false)
    {
        (_notes, IsBattle) = (notes, isBattle);

        foreach (var (tick, perQuarter) in notes.Tempos)
        {
            var time = _tempos.Count == 0 ? ini.Number("delay") is { } delay and not 0 ? delay * 1000 : notes.Delay : TimeOf(tick);
            if (_tempos.Count > 0 && _tempos[^1].Tick == tick) _tempos.RemoveAt(_tempos.Count - 1);
            _tempos.Add((tick, perQuarter, time));
        }

        Lead = Timed(notes.Lead);
        SecondIsBass = notes.Bass is not null && !(isBattle && notes.Rhythm is { HasEveryLevel: true });
        Second = Timed(SecondIsBass ? notes.Bass : notes.Rhythm);

        var texts = notes.Events.Select(text => (text.Tick, Text: text.Text.Trim().Trim('[', ']').Trim())).OrderBy(text => text.Tick).ToList();
        Sections = texts.Select(text => (Time: TimeOf(text.Tick), Name: SectionName(text.Text))).Where(section => section.Name.Length > 0).ToList();

        Marks = texts.Select(text => (TimeOf(text.Tick), text.Text.ToLowerInvariant())).ToList();
        Parts = Sections.Count > 0 ? Sections : Marks.Where(mark => PartNames.Contains(mark.Text)).ToList();
        Drums = notes.Drums.OrderBy(hit => hit.Tick).Select(hit => (hit.Tick, TimeOf(hit.Tick), hit.Lanes)).ToList();
        Words = notes.Words.OrderBy(word => word.Start).Select(word => (TimeOf(word.Start), TimeOf(word.End))).ToList();

        var all = new[] { Lead, Second }.OfType<GuitarPart>().SelectMany(part => part.Levels).SelectMany(level => level).ToList();
        LastNote = all.Count == 0 ? 0 : all.Max(note => note.Held.Count == 0 ? note.Time : note.Held.Max(held => held.EndTime));
        End = texts.Where(text => text.Text.Equals("end", StringComparison.OrdinalIgnoreCase)).Select(text => (long?)TimeOf(text.Tick)).FirstOrDefault() ?? LastNote + TimeAfterLastNote;
        End = Math.Max(End, LastNote);
        if (End > LongestSong) throw Damaged();
        Signatures = notes.Signatures.Where((signature, i) => i == 0 || TimeOf(signature.Tick) <= End).ToList();
        Beats = ReadBeats();
    }

    public int Resolution => _notes.Resolution;

    public IReadOnlyList<(long Tick, long PerQuarter, long Time)> Tempos => _tempos;

    /// <summary>Those that begin in the song. One that is far behind its end can only be a mistake, and would need very many beats.</summary>
    public IReadOnlyList<(long Tick, int Beats, int UnitPower)> Signatures { get; }

    /// <summary>
    /// Where each of the signatures is in the game's other unit of time, in which every bar is as long as one of four quarters. It measures
    /// Stage Power with that, so a position that is too far makes the power wrong, and in the end so large that the game leaves the song.
    /// </summary>
    public IReadOnlyList<long> BarTicks
    {
        get
        {
            var ticks = new List<long>();
            foreach (var (tick, _, _) in Signatures)
            {
                if (ticks.Count == 0) ticks.Add(0);
                else
                {
                    var (start, beats, unitPower) = Signatures[ticks.Count - 1];
                    var perBar = 4.0 / (1 << unitPower) * (beats * Resolution);
                    ticks.Add(ticks[^1] + (long)Math.Round((tick - start) / perBar * (Resolution * 4)));
                }
            }

            return ticks;
        }
    }

    public IReadOnlyList<(long Time, string Name)> Sections { get; }

    /// <summary>The same, or the parts of a song for the first Guitar Hero, which says less about them. Only the band and the lights use these.</summary>
    public IReadOnlyList<(long Time, string Name)> Parts { get; }

    /// <summary>All texts for the whole song, in small letters.</summary>
    public IReadOnlyList<(long Time, string Text)> Marks { get; }

    /// <summary>What the drums play, if the file has them.</summary>
    public IReadOnlyList<(long Tick, long Time, int Lanes)> Drums { get; }

    /// <summary>When each word is sung, if the file has them.</summary>
    public IReadOnlyList<(long Start, long End)> Words { get; }

    public bool IsBattle { get; }

    /// <summary>The lines over the highway. The first beat of a bar has a heavier one.</summary>
    public IReadOnlyList<(long Time, bool IsBar)> Beats { get; }

    /// <summary>Null if there is no lead guitar.</summary>
    public GuitarPart? Lead { get; }

    /// <summary>The bass or the rhythm guitar, or null.</summary>
    public GuitarPart? Second { get; }

    public bool SecondIsBass { get; }

    public long LastNote { get; }

    public long End { get; }

    private static InvalidDataException Damaged() => new("It seems to be damaged.");

    private static string SectionName(string text)
    {
        var name = text.StartsWith("section ", StringComparison.OrdinalIgnoreCase) ? text[8..] : text.StartsWith("prc_", StringComparison.OrdinalIgnoreCase) ? text[4..] : "";
        name = name.Replace('_', ' ').Trim();
        return name.Length == 0 ? "" : char.ToUpperInvariant(name[0]) + name[1..];
    }

    /// <summary>The last tempo for which this is so, or the first one. They are in order, so half of them can be left out at every step.</summary>
    private int LastTempo(Func<(long Tick, long PerQuarter, long Time), bool> isBefore)
    {
        var (low, high) = (0, _tempos.Count - 1);
        while (low < high)
        {
            var middle = (low + high + 1) / 2;
            if (isBefore(_tempos[middle])) low = middle;
            else high = middle - 1;
        }

        return low;
    }

    private long TimeOf(long tick)
    {
        var (start, perQuarter, time) = _tempos[LastTempo(tempo => tempo.Tick <= tick)];
        return time + (tick - start) * perQuarter / Resolution;
    }

    /// <summary>How long a quarter note is at that time, in microseconds.</summary>
    public long QuarterAt(long time) => _tempos[LastTempo(tempo => tempo.Time <= time)].PerQuarter;

    public long TickOf(long time)
    {
        var (tick, perQuarter, start) = _tempos[LastTempo(tempo => tempo.Time <= time)];
        return tick + (time - start) * Resolution / perQuarter;
    }

    private GuitarPart? Timed(TickPart? part)
    {
        if (part is null) return null;
        return new(part.Levels.Select(level => (IReadOnlyList<ChartNote>)level.Select(Timed).ToList()).ToList(), Times(part.Powers), Times(part.Solos));

        List<(long, long)> Times(IEnumerable<(long Start, long End)> ranges) => ranges.Select(range => (TimeOf(range.Start), TimeOf(range.End))).ToList();
    }

    private ChartNote Timed(TickNote note) =>
        new(note.Tick, TimeOf(note.Tick), note.Lanes, note.Style, note.Held.Select(held => new HeldNote(held.End, TimeOf(held.End), held.Lanes)).ToList());

    /// <summary>The game needs a bar line after the last note, so they go on until there is one.</summary>
    private List<(long, bool)> ReadBeats()
    {
        var beats = _notes.Beats.OrderBy(beat => beat.Tick).ToList();
        if (beats.Count > MostBeats) throw Damaged();

        var signatures = Signatures;
        if (beats.Count == 0)
        {
            var last = TickOf(End);
            for (var i = 0; i < signatures.Count; i++)
            {
                var until = i + 1 < signatures.Count ? signatures[i + 1].Tick : last + 1;
                var number = 0;
                for (var tick = signatures[i].Tick; tick < until; tick += BeatTicks(signatures[i])) Add(tick, number++ % signatures[i].Beats == 0);
            }
        }

        var lastNote = TickOf(LastNote);
        var sinceBar = beats.Count - 1 - beats.FindLastIndex(beat => beat.IsBar);
        while (beats.Count == 0 || beats.FindLast(beat => beat.IsBar) is not { IsBar: true } bar || bar.Tick <= lastNote)
        {
            var next = beats.Count == 0 ? 0 : beats[^1].Tick + BeatTicks(signatures[^1]);
            sinceBar = beats.Count == 0 ? 0 : (sinceBar + 1) % signatures[^1].Beats;
            Add(next, sinceBar == 0);
        }

        return beats.Select(beat => (TimeOf(beat.Tick), beat.IsBar)).ToList();

        void Add(long tick, bool isBar)
        {
            if (beats.Count >= MostBeats) throw Damaged();
            beats.Add((tick, isBar));
        }

        long BeatTicks((long Tick, int Beats, int UnitPower) signature) => Math.Max(1, Resolution * 4 >> signature.UnitPower);
    }
}
