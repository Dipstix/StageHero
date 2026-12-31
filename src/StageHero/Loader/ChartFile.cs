using System.Globalization;

namespace StageHero.Loader;

/// <summary>
/// Reads a notes.chart. It is a text with parts such as [ExpertSingle], and in each of them lines of "tick = what it is".
/// A line that makes no sense is left out, as in other games that read these files.
/// </summary>
public static class ChartFile
{
    private const int UsualResolution = 192;
    private const int Flipped = 5;
    private const int Tapped = 6;
    private const int Open = 7;
    private const int PowerPhrase = 2;
    private const int SecondKick = 32;
    private const int FirstCymbal = 66;

    // Beyond this a number must be damaged, and it still fits when it is multiplied with a tempo.
    private const long LastTick = 100_000_000;

    private static readonly string[] Levels = { "Easy", "Medium", "Hard", "Expert" }; // as many as SongNotes.LevelCount

    public static SongNotes Read(byte[] file, SongIni ini)
    {
        var parts = Split(file);
        if (parts.Count == 0) throw new InvalidDataException("It has no parts such as [ExpertSingle], so it may be damaged or another kind of file.");
        var resolution = Number(parts, "Resolution") ?? UsualResolution;
        if (resolution is not (>= 1 and < 0x8000)) throw new InvalidDataException("Its Resolution is not a usable number.");

        var sync = Moments(parts, "SyncTrack").ToList();
        var tempos = sync.Where(line => line.Code == "B" && line.First is > 0).Select(line => (line.Tick, Math.Clamp(60_000_000_000 / line.First!.Value, 1, SongNotes.SlowestTempo))).ToList();
        if (tempos.Count == 0 || tempos[0].Tick > 0) tempos.Insert(0, (0, 500_000));
        var signatures = sync.Where(line => line.Code == "TS" && line.First is > 0).Select(line => (line.Tick, (int)Math.Min(line.First!.Value, 255), (int)Math.Clamp(line.Second ?? 2, 0, 6))).ToList();
        if (signatures.Count == 0 || signatures[0].Tick > 0) signatures.Insert(0, (0, 4, 2));

        var closeTicks = SongNotes.CloseTicks(ini, (int)resolution);
        var events = Moments(parts, "Events").Where(line => line.Code == "E").Select(line => (line.Tick, line.Text)).ToList();
        return new(
            (int)resolution, tempos, signatures, events, Array.Empty<(long, bool)>(),
            Part(parts, "Single", closeTicks), Part(parts, "DoubleBass", closeTicks), Part(parts, "DoubleRhythm", closeTicks), Delay(Number(parts, "Offset") ?? 0)) { Drums = Drums(parts), Words = SongNotes.WordsIn(events) };
    }

    /// <summary>The drums on expert. A yellow, blue or green note is a tom if the file marks others as cymbals and not this one.</summary>
    private static List<(long, int)> Drums(Dictionary<string, List<string>> parts)
    {
        var lines = Moments(parts, "ExpertDrums").Where(line => line.Code == "N" && line.First is not null).ToList();
        var marksCymbals = lines.Any(line => line.First is >= FirstCymbal and < FirstCymbal + 3);
        return lines.GroupBy(line => line.Tick).Select(chord => (chord.Key, chord.Aggregate(0, (all, line) => all | LaneOf(line.First!.Value, chord)))).Where(chord => chord.Item2 != 0).ToList();

        int LaneOf(long lane, IEnumerable<Moment> chord) => lane switch
        {
            0 or SecondKick => DrumHit.Kick,
            1 => DrumHit.Snare,
            2 or 3 or 4 => (marksCymbals && !chord.Any(line => line.First == FirstCymbal + lane - 2) ? DrumHit.HighTom : DrumHit.HiHat) << (int)lane - 2,
            _ => 0,
        };
    }

    /// <summary>The file has seconds. More than a minute is no delay.</summary>
    private static long Delay(double seconds) => Math.Abs(seconds) <= 60 ? (long)Math.Round(seconds * 1_000_000) : 0;

    /// <summary>What the [Song] part says about the whole song. Some programs put quotes around it. Null if it is not there, and not a number if it is something else.</summary>
    private static double? Number(Dictionary<string, List<string>> parts, string name)
    {
        var about = Lines(parts, "Song").Select(line => line.Split('=', 2)).LastOrDefault(line => line[0].Trim().Equals(name, StringComparison.OrdinalIgnoreCase));
        if (about is null) return null;
        return double.TryParse(about[1].Trim().Trim('"'), NumberStyles.Float, CultureInfo.InvariantCulture, out var number) ? number : double.NaN;
    }

    private static Dictionary<string, List<string>> Split(byte[] file)
    {
        var parts = new Dictionary<string, List<string>>(StringComparer.OrdinalIgnoreCase);
        List<string>? lines = null;
        using var reader = new StringReader(SongFile.Decode(file));
        while (reader.ReadLine() is { } line)
        {
            line = line.Trim();
            if (line.Length > 2 && line[0] == '[' && line[^1] == ']')
            {
                // The first one with something in it counts if there are two.
                var name = line[1..^1].Trim();
                lines = new();
                if (Lines(parts, name).Count == 0) parts[name] = lines;
            }
            else if (line.Contains('=')) lines?.Add(line);
        }

        return parts;
    }

    private static IReadOnlyList<string> Lines(Dictionary<string, List<string>> parts, string name) => parts.TryGetValue(name, out var lines) ? lines : Array.Empty<string>();

    /// <summary>In order of time, and those of the same moment as they are in the file.</summary>
    private static IEnumerable<Moment> Moments(Dictionary<string, List<string>> parts, string name) =>
        Lines(parts, name).Select(Moment.Read).OfType<Moment>().OrderBy(line => line.Tick);

    private static TickPart? Part(Dictionary<string, List<string>> parts, string name, long closeTicks)
    {
        var lines = Levels.Select(level => Moments(parts, level + name).ToList()).ToList();

        // Every level has its own phrases here, and the game has one list for all. The hardest one that is there is the most complete.
        var marks = lines.FindLast(level => level.Any(line => line.Code == "N")) ?? new();
        var powers = marks.Where(line => line.Code == "S" && line.First == PowerPhrase).Select(line => (line.Tick, line.Tick + Math.Max(1, line.Second ?? 0))).ToList();
        var part = new TickPart(lines.Select(level => ReadLevel(level, closeTicks)).ToList(), powers, Solos(marks));
        return part.IsEmpty ? null : part;
    }

    /// <summary>A note at the end of a solo is still in it, unless the next solo begins there.</summary>
    private static List<(long, long)> Solos(IEnumerable<Moment> lines)
    {
        var solos = new List<(long, long)>();
        long? start = null;
        foreach (var moment in lines.Where(line => line.Code == "E" && line.Text.ToLowerInvariant() is "solo" or "soloend").GroupBy(line => line.Tick))
        {
            var begins = moment.Any(line => line.Text.Equals("solo", StringComparison.OrdinalIgnoreCase));
            var ends = moment.Any(line => line.Text.Equals("soloend", StringComparison.OrdinalIgnoreCase));
            if (ends && start is { } from)
            {
                solos.Add((from, begins ? moment.Key : moment.Key + 1));
                start = null;
            }

            if (begins) start ??= moment.Key;
        }

        return solos;
    }

    private static IReadOnlyList<TickNote> ReadLevel(IEnumerable<Moment> lines, long closeTicks)
    {
        var notes = new List<TickNote>();
        foreach (var chord in lines.Where(line => line.Code == "N").GroupBy(line => line.Tick))
        {
            var tick = chord.Key;
            var ends = new SortedDictionary<int, long>();
            var (isFlipped, isTap) = (false, false);
            foreach (var line in chord)
            {
                var kind = line.First;
                if (kind is >= 0 and < 5 or Open)
                {
                    var lane = kind == Open ? 1 : 2 << (int)kind.Value;
                    ends[lane] = Math.Max(ends.GetValueOrDefault(lane), tick + Math.Max(0, line.Second ?? 0));
                }

                isFlipped |= kind == Flipped;
                isTap |= kind == Tapped;
            }

            if (ends.Count == 0) continue;
            var lanes = ends.Keys.Sum();
            var held = ends.Where(end => end.Value > tick).GroupBy(end => end.Value).OrderBy(end => end.Key).Select(end => (end.Key, end.Sum(lane => lane.Key))).ToList();
            var isHammerOn = isFlipped != SongNotes.IsHammerOn(notes.LastOrDefault(), tick, lanes, closeTicks, afterChords: true);
            notes.Add(new(tick, lanes, isTap ? NoteStyle.Tap : isHammerOn ? NoteStyle.HammerOn : NoteStyle.Strum, held));
        }

        LetGo(notes);
        return notes;
    }

    /// <summary>A text can say that a fret is held until after its next note. Nobody can do that, so it is held until then.</summary>
    private static void LetGo(List<TickNote> notes)
    {
        const int laneCount = 6;
        var next = Enumerable.Repeat(long.MaxValue, laneCount).ToArray();
        for (var i = notes.Count - 1; i >= 0; i--)
        {
            var note = notes[i];
            var ends = new SortedDictionary<long, int>();
            foreach (var (end, lanes) in note.Held)
                for (var lane = 0; lane < laneCount; lane++) if ((lanes & 1 << lane) != 0) ends[Math.Min(end, next[lane])] = ends.GetValueOrDefault(Math.Min(end, next[lane])) | 1 << lane;
            if (ends.Count > 0) notes[i] = note with { Held = ends.Select(end => (end.Key, end.Value)).ToList() };
            for (var lane = 0; lane < laneCount; lane++) if ((note.Lanes & 1 << lane) != 0) next[lane] = note.Tick;
        }
    }

    /// <summary>A line such as "768 = N 2 96".</summary>
    /// <param name="Text">What comes after the code, without quotes.</param>
    /// <param name="First">The first number after the code. Null if it is not there, or not a number that can be meant.</param>
    /// <param name="Second">The one after that.</param>
    private sealed record Moment(long Tick, string Code, string Text, long? First, long? Second)
    {
        public static Moment? Read(string line)
        {
            var equals = line.IndexOf('=');
            if (Parse(line.AsSpan(0, equals)) is not { } tick || tick < 0) return null;
            var what = line[(equals + 1)..].Trim();
            var words = what.Split((char[]?)null, 4, StringSplitOptions.RemoveEmptyEntries); // at any white space
            return words.Length == 0 ? null : new(tick, words[0], what[words[0].Length..].Trim().Trim('"').Trim(), words.Length > 1 ? Parse(words[1]) : null, words.Length > 2 ? Parse(words[2]) : null);
        }

        private static long? Parse(ReadOnlySpan<char> text) =>
            long.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out var number) && number is >= -LastTick and <= LastTick ? number : null;
    }
}
