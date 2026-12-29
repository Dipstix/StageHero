namespace StageHero.Loader;

/// <summary>What is held after a note was hit.</summary>
/// <param name="Lanes">Which frets: 1 is an open note, 2 is green and 32 is orange.</param>
public readonly record struct HeldNote(long EndTick, long EndTime, int Lanes);

public enum NoteStyle { Strum, HammerOn, Tap }

public sealed record ChartNote(long Tick, long Time, int Lanes, NoteStyle Style, IReadOnlyList<HeldNote> Held);

/// <summary>What one guitar plays.</summary>
/// <param name="Levels">From easy to expert.</param>
/// <param name="Powers">The phrases that give Stage Power, from one time to another.</param>
public sealed record GuitarPart(IReadOnlyList<IReadOnlyList<ChartNote>> Levels, IReadOnlyList<(long, long)> Powers, IReadOnlyList<(long, long)> Solos);

/// <summary>The guitar parts of a song, read from the notes.mid that Clone Hero uses too. Times are in microseconds.</summary>
public sealed class SongChart
{
    private const int LevelCount = 4;
    private const int LanesPerLevel = 5;
    private const int FirstKey = 60;
    private const int KeysPerLevel = 12;
    private const int SoloKey = 103;
    private const int TapKey = 104;
    private const int PowerKey = 116;
    private const long TimeAfterLastNote = 1_500_000;

    // Beyond these a file must be damaged.
    private const long LongestSong = 30 * 60 * 1_000_000L;
    private const int MostBeats = 20_000;

    private readonly MidiFile _file;
    private readonly SongIni _ini;
    private readonly List<(long Tick, long PerQuarter, long Time)> _tempos = new();

    public SongChart(byte[] midi, SongIni ini)
    {
        _file = new MidiFile(midi);
        _ini = ini;

        foreach (var (tick, perQuarter) in _file.Tempos)
        {
            var time = _tempos.Count == 0 ? (ini.Number("delay") ?? 0) * 1000 : TimeOf(tick);
            if (_tempos.Count > 0 && _tempos[^1].Tick == tick) _tempos.RemoveAt(_tempos.Count - 1);
            _tempos.Add((tick, perQuarter, time));
        }

        Lead = Part("PART GUITAR", "T1 GEMS");
        Second = Part("PART BASS");
        SecondIsBass = Second is not null;
        Second ??= Part("PART RHYTHM");

        var texts = _file.Tracks.Where(track => Is(track, "EVENTS")).SelectMany(track => track.Texts).Select(text => (text.Tick, Text: text.Text.Trim().Trim('[', ']').Trim())).OrderBy(text => text.Tick).ToList();
        Sections = texts.Select(text => (Time: TimeOf(text.Tick), Name: SectionName(text.Text))).Where(section => section.Name.Length > 0).ToList();

        var notes = new[] { Lead, Second }.OfType<GuitarPart>().SelectMany(part => part.Levels).SelectMany(level => level).ToList();
        LastNote = notes.Count == 0 ? 0 : notes.Max(note => note.Held.Count == 0 ? note.Time : note.Held.Max(held => held.EndTime));
        End = texts.Where(text => text.Text.Equals("end", StringComparison.OrdinalIgnoreCase)).Select(text => (long?)TimeOf(text.Tick)).FirstOrDefault() ?? LastNote + TimeAfterLastNote;
        End = Math.Max(End, LastNote);
        if (End > LongestSong) throw Damaged();
        Beats = ReadBeats();
    }

    public int Resolution => _file.Resolution;

    public IReadOnlyList<(long Tick, long PerQuarter, long Time)> Tempos => _tempos;

    public IEnumerable<(long Tick, int Beats, int UnitPower)> Signatures => _file.Signatures;

    public IReadOnlyList<(long Time, string Name)> Sections { get; }

    /// <summary>The lines over the highway. The first beat of a bar has a heavier one.</summary>
    public IReadOnlyList<(long Time, bool IsBar)> Beats { get; }

    /// <summary>Null if there is no lead guitar.</summary>
    public GuitarPart? Lead { get; }

    /// <summary>The bass or the rhythm guitar, or null.</summary>
    public GuitarPart? Second { get; }

    public bool SecondIsBass { get; }

    public long LastNote { get; }

    public long End { get; }

    private static InvalidDataException Damaged() => new("Its notes.mid is damaged.");

    private static bool Is(MidiTrack track, string name) => track.Name.Trim().Equals(name, StringComparison.OrdinalIgnoreCase);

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

    private long TickOf(long time)
    {
        var (tick, perQuarter, start) = _tempos[LastTempo(tempo => tempo.Time <= time)];
        return tick + (time - start) * Resolution / perQuarter;
    }

    private GuitarPart? Part(params string[] names)
    {
        if (_file.Tracks.FirstOrDefault(track => names.Any(name => Is(track, name))) is not { } track) return null;
        var levels = Enumerable.Range(0, LevelCount).Select(level => ReadLevel(track, level)).ToList();
        if (levels.All(level => level.Count == 0)) return null;

        // Songs for older games mark the power phrases as solos.
        var powers = Times(PowerKey);
        var solos = Times(SoloKey);
        return powers.Count == 0 && _ini.Number("multiplier_note") == SoloKey ? new(levels, solos, powers) : new(levels, powers, solos);

        List<(long, long)> Times(int key) => Ranges(track, key).Select(range => (TimeOf(range.Start), TimeOf(range.End))).ToList();
    }

    private static List<(long Start, long End)> Ranges(MidiTrack track, int key) =>
        track.Keys.Where(held => held.Key == key).Select(held => (held.Start, Math.Max(held.End, held.Start + 1))).ToList();

    /// <summary>The other way to mark notes: "PS", 0, 0, the level or 255 for all, what it marks, and whether it starts or stops.</summary>
    private static List<(long Start, long End)> Marked(MidiTrack track, int level, int what)
    {
        var ranges = new List<(long, long)>();
        long? start = null;
        foreach (var (tick, data) in track.Commands)
        {
            if (data.Length < 7 || data[0] != 'P' || data[1] != 'S' || data[2] != 0 || data[3] != 0 || data[5] != what || (data[4] != level && data[4] != 0xFF)) continue;
            if (data[6] != 0) start ??= tick;
            else if (start is { } from)
            {
                ranges.Add((from, Math.Max(tick, from + 1)));
                start = null;
            }
        }

        return ranges;
    }

    private IReadOnlyList<ChartNote> ReadLevel(MidiTrack track, int level)
    {
        // Notes this close to the one before are hammer-ons, and shorter ones are not held.
        var closeTicks = _ini.Number("hopo_frequency") ?? (_ini.IsOn("eighthnote_hopo") ? Resolution / 2 : Resolution * 65 / 192);
        var shortTicks = Math.Max(0, _ini.Number("sustain_cutoff_threshold") ?? Resolution / 3);

        var first = FirstKey + level * KeysPerLevel;
        var hasOpenKey = track.Texts.Any(text => text.Text.Trim().Trim('[', ']').Equals("ENHANCED_OPENS", StringComparison.OrdinalIgnoreCase));
        var hammerOns = new Marks(Ranges(track, first + LanesPerLevel));
        var strums = new Marks(Ranges(track, first + LanesPerLevel + 1));
        var opens = new Marks(Marked(track, level, 1));
        var taps = new Marks(Ranges(track, TapKey).Concat(Marked(track, level, 4)));

        var notes = new List<ChartNote>();
        foreach (var chord in track.Keys.Where(key => key.Key >= (hasOpenKey ? first - 1 : first) && key.Key < first + LanesPerLevel).GroupBy(key => key.Start))
        {
            var tick = chord.Key;
            var isOpen = opens.Has(tick);
            var held = new SortedDictionary<long, int>();
            var lanes = 0;
            foreach (var key in chord)
            {
                var lane = key.Key == first && isOpen ? 1 : 1 << (key.Key - first + 1);
                lanes |= lane;
                if (key.End - tick > shortTicks) held[key.End] = held.GetValueOrDefault(key.End) | lane;
            }

            var isSingle = (lanes & (lanes - 1)) == 0;
            var isClose = notes.Count > 0 && tick - notes[^1].Tick <= closeTicks && isSingle && (notes[^1].Lanes & lanes) == 0;
            var style = taps.Has(tick) ? NoteStyle.Tap : hammerOns.Has(tick) || (isClose && !strums.Has(tick)) ? NoteStyle.HammerOn : NoteStyle.Strum;
            notes.Add(new(tick, TimeOf(tick), lanes, style, held.Select(end => new HeldNote(end.Key, TimeOf(end.Key), end.Value)).ToList()));
        }

        return notes;
    }

    /// <summary>The game needs a bar line after the last note, so they go on until there is one.</summary>
    private List<(long, bool)> ReadBeats()
    {
        const int barKey = 12, beatKey = 13;
        var beats = _file.Tracks.Where(track => Is(track, "BEAT")).SelectMany(track => track.Keys).Where(key => key.Key is barKey or beatKey)
            .Select(key => (Tick: key.Start, IsBar: key.Key == barKey)).OrderBy(beat => beat.Tick).ToList();

        if (beats.Count > MostBeats) throw Damaged();

        var signatures = _file.Signatures.ToList();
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

    /// <summary>Parts of the song where something is so, joined where they overlap.</summary>
    private sealed class Marks
    {
        private readonly List<long> _starts = new();
        private readonly List<long> _ends = new();

        public Marks(IEnumerable<(long Start, long End)> ranges)
        {
            foreach (var (start, end) in ranges.OrderBy(range => range.Start))
            {
                if (_ends.Count > 0 && start <= _ends[^1]) _ends[^1] = Math.Max(_ends[^1], end);
                else
                {
                    _starts.Add(start);
                    _ends.Add(end);
                }
            }
        }

        public bool Has(long tick)
        {
            var at = _starts.BinarySearch(tick);
            if (at < 0) at = ~at - 1;
            return at >= 0 && tick < _ends[at];
        }
    }
}
