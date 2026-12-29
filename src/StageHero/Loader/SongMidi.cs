namespace StageHero.Loader;

/// <summary>Finds the guitar parts in a notes.mid.</summary>
public static class SongMidi
{
    private const int LanesPerLevel = 5;
    private const int FirstKey = 60;
    private const int KeysPerLevel = 12;
    private const int SoloKey = 103;
    private const int TapKey = 104;
    private const int PowerKey = 116;
    private const int BarKey = 12;
    private const int BeatKey = 13;

    public static SongNotes Read(byte[] midi, SongIni ini)
    {
        var file = new MidiFile(midi);
        var bass = Part(file, ini, "PART BASS");
        return new(
            file.Resolution, file.Tempos.ToList(), file.Signatures.ToList(),
            file.Tracks.Where(track => Is(track, "EVENTS")).SelectMany(track => track.Texts).ToList(),
            file.Tracks.Where(track => Is(track, "BEAT")).SelectMany(track => track.Keys).Where(key => key.Key is BarKey or BeatKey).Select(key => (key.Start, key.Key == BarKey)).ToList(),
            Part(file, ini, "PART GUITAR", "T1 GEMS"), bass ?? Part(file, ini, "PART RHYTHM"), SecondIsBass: bass is not null);
    }

    private static bool Is(MidiTrack track, string name) => track.Name.Trim().Equals(name, StringComparison.OrdinalIgnoreCase);

    private static TickPart? Part(MidiFile file, SongIni ini, params string[] names)
    {
        if (file.Tracks.FirstOrDefault(track => names.Any(name => Is(track, name))) is not { } track) return null;

        // Songs for older games mark the power phrases as solos.
        var (powers, solos) = (Ranges(track, PowerKey), Ranges(track, SoloKey));
        if (powers.Count == 0 && ini.Number("multiplier_note") == SoloKey) (powers, solos) = (solos, powers);
        var part = new TickPart(Enumerable.Range(0, SongNotes.LevelCount).Select(level => ReadLevel(track, level, file.Resolution, ini)).ToList(), powers, solos);
        return part.IsEmpty ? null : part;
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

    private static IReadOnlyList<TickNote> ReadLevel(MidiTrack track, int level, int resolution, SongIni ini)
    {
        var closeTicks = SongNotes.CloseTicks(ini, resolution);
        var shortTicks = Math.Max(0, ini.Number("sustain_cutoff_threshold") ?? resolution / 3); // these are not held

        var first = FirstKey + level * KeysPerLevel;
        var hasOpenKey = track.Texts.Any(text => text.Text.Trim().Trim('[', ']').Equals("ENHANCED_OPENS", StringComparison.OrdinalIgnoreCase));
        var hammerOns = new Marks(Ranges(track, first + LanesPerLevel));
        var strums = new Marks(Ranges(track, first + LanesPerLevel + 1));
        var opens = new Marks(Marked(track, level, 1));
        var taps = new Marks(Ranges(track, TapKey).Concat(Marked(track, level, 4)));

        var notes = new List<TickNote>();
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

            var isClose = SongNotes.IsHammerOn(notes.LastOrDefault(), tick, lanes, closeTicks, afterChords: false);
            var style = taps.Has(tick) ? NoteStyle.Tap : hammerOns.Has(tick) || (isClose && !strums.Has(tick)) ? NoteStyle.HammerOn : NoteStyle.Strum;
            notes.Add(new(tick, lanes, style, held.Select(end => (end.Key, end.Value)).ToList()));
        }

        return notes;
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
