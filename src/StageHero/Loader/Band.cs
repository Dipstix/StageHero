namespace StageHero.Loader;

/// <summary>
/// What the drummer's arms do, with the numbers of the game. The snare is on the second of two beats, or on the first of them
/// in those that say so.
/// </summary>
public enum DrumMove
{
    HiHat = 0, Ride = 1, Crash = 2, // no snare
    QuarterHiHat = 3, QuarterRide = 4, QuarterCrash = 5, QuarterToms = 6,
    QuarterHiHatSnareFirst = 7, QuarterRideSnareFirst = 8, QuarterCrashSnareFirst = 9, QuarterTomsSnareFirst = 10,
    EighthHiHat = 11, EighthRide = 12, EighthCrash = 13, EighthToms = 14,
    EighthHiHatSnareFirst = 15, EighthRideSnareFirst = 16, EighthCrashSnareFirst = 17, EighthTomsSnareFirst = 18,
    EveryBeatHiHat = 29, EveryBeatRide = 30,
    RollSnare = 33, RollHighTom = 34, RollMiddleTom = 35, RollFloorTom = 36,
    Rest = 200,
}

/// <summary>What the singer's mouth looks like, with the numbers of the game.</summary>
public enum Mouth { Closed = -1, Aaa = 0, Eh = 1, Ahh = 2, Ohh = 3, Uuu = 4, Iee = 5, Mbp = 11, Lntd = 15 }

/// <summary>
/// What the drummer, the singer and the bassist of an added song do. The game's own songs say that for every note. Added songs
/// mostly have only the guitars, so this makes something that fits: from real drums and words if the file has them, or else from
/// the marks of the first Guitar Hero, or else from the beats, the sections and the bass. The same song always gets the same.
/// </summary>
public sealed class Band
{
    private const long Eighths = 360_000; // with shorter beats than this, arms only have time for one hit on each
    private const long SlowEnoughToRoll = 400_000;
    private const int BarsBetweenFills = 8;
    private const long LongestWord = 600_000;
    private const long Consonant = 45_000;
    private const double MostDrift = 0.03; // of a beat
    private const double OtherTempo = 0.01;

    private static readonly string[] Instrumental = { "solo", "lead", "shred", "riff", "intro", "outro", "ending", "break", "jam", "guitar", "gtr", "bass", "drum", "organ", "slide", "fill", "hammer", "scales", "trill" };
    private static readonly string[] Sung = { "verse", "chorus", "vocal", "sing", "vox", "refrain", "hook", "bridge" };
    private static readonly Mouth[] Vowels = { Mouth.Aaa, Mouth.Eh, Mouth.Iee, Mouth.Ohh, Mouth.Ahh, Mouth.Uuu, Mouth.Eh, Mouth.Aaa, Mouth.Ohh, Mouth.Iee };

    private readonly SongChart _song;
    private readonly List<Pulse> _pulses;
    private readonly List<(long Tick, long Time)> _kicks = new();
    private readonly List<(long Time, DrumMove Move, float Speed)> _drums = new();
    private readonly List<(long Time, Mouth Shape)> _mouth = new();

    public Band(SongChart song)
    {
        _song = song;
        _pulses = PulsesOf(song);
        var beats = song.Drums.Count > 0 ? FromDrums() : song.Marks.Any(mark => mark.Text.StartsWith("drum_", StringComparison.Ordinal)) ? FromMarks() : FromSections();
        Drum(beats, hasFills: song.Drums.Count == 0 && beats.All(beat => beat.Kind is Kind.Rest or Kind.Groove));
        if (song.Drums.Count > 0)
        {
            _kicks.Clear();
            _kicks.AddRange(song.Drums.Where(hit => (hit.Lanes & DrumHit.Kick) != 0).Select(hit => (hit.Tick, hit.Time)));
        }

        if (song.Words.Count > 0) SingWords();
        else foreach (var (from, until) in SungParts()) Sing(from, until);
        Bass = song.Second is null ? MakeBass() : Array.Empty<ChartNote>();
    }

    public IReadOnlyList<(long Time, DrumMove Move, float Speed)> Drums => _drums;

    /// <summary>The right foot of the drummer.</summary>
    public IReadOnlyList<(long Tick, long Time)> Kicks => _kicks;

    /// <summary>In order. Each lasts until the next.</summary>
    public IReadOnlyList<(long Time, Mouth Shape)> Mouths => _mouth;

    /// <summary>Notes for a bassist whose part is not in the file. Nobody else sees them. There are none if the song has a second guitar or a bass.</summary>
    public IReadOnlyList<ChartNote> Bass { get; }

    /// <summary>A beat that a foot taps to. In a bar of six eighths there are two of them.</summary>
    /// <param name="InBar">Which one of its bar, from 0.</param>
    /// <param name="Quarters">How many quarter notes long it is.</param>
    private sealed record Pulse(long Tick, long Time, long Length, int InBar, int BarLength, double Quarters)
    {
        public long End => Time + Length;
    }

    private enum Kind { Rest, Groove, HalfTime, DoubleTime, EveryBeat, NoSnare, SnareRoll, HighRoll, MiddleRoll, FloorRoll }

    /// <param name="SnareFirst">The snare is on the first and third beat of a bar instead of the second and fourth.</param>
    private readonly record struct Beat(Kind Kind, bool SnareFirst = false);

    private static List<Pulse> PulsesOf(SongChart song)
    {
        var beats = song.Beats.Where(beat => beat.Time >= 0).ToList();
        var pulses = new List<Pulse>();
        for (var i = 0; i < beats.Count;)
        {
            var next = i + 1;
            while (next < beats.Count && !beats[next].IsBar) next++;
            var end = next < beats.Count ? beats[next].Time : beats[^1].Time + (beats.Count > 1 ? beats[^1].Time - beats[^2].Time : 500_000);
            var count = next - i;
            var beat = (end - beats[i].Time) / (double)count / song.QuarterAt(beats[i].Time);
            var step = beat > 0.75 ? 1 : count % 3 == 0 ? 3 : 2;
            var starts = Enumerable.Range(0, (count + step - 1) / step).Select(at => beats[i + at * step].Time).ToList();
            for (var at = 0; at < starts.Count; at++)
            {
                var length = (at + 1 < starts.Count ? starts[at + 1] : end) - starts[at];
                if (length > 0) pulses.Add(new(song.TickOf(starts[at]), starts[at], length, at, starts.Count, length / (double)song.QuarterAt(starts[at])));
            }

            i = next;
        }

        return pulses;
    }

    /// <summary>The first Guitar Hero says when the drummer starts, stops and goes at another pace, always on a beat.</summary>
    private List<Beat> FromMarks()
    {
        var marks = _song.Marks.Where(mark => mark.Text.StartsWith("drum_", StringComparison.Ordinal)).ToList();
        var (kind, next) = (Kind.Rest, 0);
        var beats = new List<Beat>();
        foreach (var pulse in _pulses)
        {
            for (; next < marks.Count && marks[next].Time < pulse.Time + pulse.Length / 3; next++)
            {
                kind = marks[next].Text["drum_".Length..] switch
                {
                    "off" => Kind.Rest,
                    "half" or "half_tempo" => Kind.HalfTime,
                    "double" or "double_tempo" => Kind.DoubleTime,
                    "allbeat" => Kind.EveryBeat,
                    _ => Kind.Groove,
                };
            }

            beats.Add(new(pulse.Time < _song.LastNote ? kind : Kind.Rest));
        }

        return beats;
    }

    /// <summary>The drums play where the bass does, or else from the first part that is not an intro.</summary>
    private List<Beat> FromSections()
    {
        var bass = _song.SecondIsBass ? _song.Second!.Levels.MaxBy(level => level.Count)! : Array.Empty<ChartNote>();
        var start = _song.Parts.Where(part => !Has(part.Name, "intro", "start")).Select(part => (long?)part.Time).FirstOrDefault() ?? 0;
        if (_song.Parts.Count == 0) start = _pulses.Where(pulse => pulse.InBar == 0).Skip(2).FirstOrDefault()?.Time ?? 0;

        // A bar or two without a bass note is only a pause of the bass.
        var beats = new List<Beat>();
        var note = 0;
        long lastBass = long.MinValue / 2;
        foreach (var pulse in _pulses)
        {
            var twoBars = pulse.Length * pulse.BarLength * 2;
            while (note < bass.Count && bass[note].Time < pulse.End)
            {
                lastBass = Math.Max(lastBass, bass[note].Held.Count == 0 ? bass[note].Time : bass[note].Held.Max(held => held.EndTime));
                note++;
            }

            var plays = bass.Count > 0 ? pulse.Time - lastBass < twoBars : pulse.Time >= start - pulse.Length / 3;
            beats.Add(new(plays && pulse.Time < _song.LastNote ? Kind.Groove : Kind.Rest));
        }

        return beats;
    }

    /// <summary>The file has real drums. Each bar gets the move that has its snare where they have it.</summary>
    private List<Beat> FromDrums()
    {
        var beats = new List<Beat>();
        var at = 0;
        for (var i = 0; i < _pulses.Count;)
        {
            var bar = _pulses.Skip(i).Take(1).Concat(_pulses.Skip(i + 1).TakeWhile(pulse => pulse.InBar > 0)).ToList();
            var hits = new List<List<(double Place, int Lanes)>>();
            foreach (var pulse in bar)
            {
                var end = pulse.End - pulse.Length / 16;
                var here = new List<(double, int)>();
                for (; at < _song.Drums.Count && _song.Drums[at].Time < end; at++) here.Add(((_song.Drums[at].Time - pulse.Time) / (double)pulse.Length, _song.Drums[at].Lanes));
                hits.Add(here);
            }

            var on = hits.Select(beat => beat.Any(hit => hit.Place < 0.15 && (hit.Lanes & DrumHit.Snare) != 0)).ToList();
            var between = hits.Count(beat => beat.Any(hit => hit.Place is > 0.35 and < 0.65 && (hit.Lanes & DrumHit.Snare) != 0));
            var odd = on.Where((_, beat) => beat % 2 == 1).Count(snare => snare);
            var even = on.Where((_, beat) => beat % 2 == 0).Count(snare => snare);
            var all = new Beat(hits.All(beat => beat.Count == 0) ? Kind.Rest
                : on.All(snare => snare) && bar.Count > 1 ? Kind.EveryBeat
                : between * 2 >= bar.Count && between > odd + even ? Kind.DoubleTime
                : bar.Count == 4 && on[2] && even == 1 && odd == 0 ? Kind.HalfTime
                : odd + even == 0 ? Kind.NoSnare
                : Kind.Groove, SnareFirst: even > odd);
            beats.AddRange(hits.Select(beat => RollIn(beat) is { } roll ? new Beat(roll) : all));
            i += bar.Count;
        }

        return beats;

        static Kind? RollIn(List<(double, int Lanes)> beat)
        {
            var rolls = new[] { (DrumHit.Snare, Kind.SnareRoll), (DrumHit.HighTom, Kind.HighRoll), (DrumHit.MiddleTom, Kind.MiddleRoll), (DrumHit.FloorTom, Kind.FloorRoll) }
                .Select(drum => (Count: beat.Count(hit => (hit.Lanes & drum.Item1) != 0), Kind: drum.Item2)).ToList();
            return rolls.Sum(roll => roll.Count) >= 3 ? rolls.MaxBy(roll => roll.Count).Kind : null;
        }
    }

    /// <summary>Turns beats into moves. A move goes on by itself, so there is a new one only when something changes.</summary>
    private void Drum(IReadOnlyList<Beat> beats, bool hasFills)
    {
        (Step Step, int At, Pulse Pulse)? last = null;
        var (bars, cymbal, part) = (0, 0, 0);
        for (var i = 0; i < _pulses.Count; i++)
        {
            var (pulse, beat) = (_pulses[i], beats[i]);
            var begins = false;
            for (; part < _song.Parts.Count && _song.Parts[part].Time < pulse.Time + pulse.Length / 3; part++) (begins, cymbal) = (true, CymbalFor(_song.Parts[part].Name, part));
            bars = begins ? 0 : pulse.InBar == 0 ? bars + 1 : bars;

            Step step;
            if (beat.Kind == Kind.Rest) step = new(DrumMove.Rest, 1);
            else
            {
                Kick(pulse, beat);
                var enters = pulse.InBar == 0 && last is null or { Step.Move: DrumMove.Rest };
                step = (begins || enters) && beat.Kind is Kind.Groove or Kind.HalfTime or Kind.DoubleTime ? new(DrumMove.Crash, 1)
                    : hasFills && FillAt(i, pulse, part, bars) is { } fill ? Roll(fill, pulse)
                    : StepFor(beat, pulse, cymbal);
            }

            // A move keeps the tempo that it began with. So if the song has another by now, it begins again with the next bar.
            var drift = last is { } then ? Math.Abs(pulse.Time - then.Pulse.Time - (i - then.At) * then.Pulse.Length) / (double)pulse.Length : 0;
            var isOff = last is not null && step.Move != DrumMove.Rest && pulse.InBar == 0 && (drift > MostDrift || Math.Abs(last!.Value.Pulse.Length / (double)pulse.Length - 1) > OtherTempo);
            if (last is { } now && now.Step.GoesOnTo(step, i - now.At) && !isOff) continue;
            if (step.IsBetween) step = new(DrumMove.HiHat + Math.Min(cymbal, 1), 1);
            last = (step, i, pulse);

            // The game counts in quarter notes, and a beat can be longer than that.
            _drums.Add((pulse.Time, step.Move, step.Move == DrumMove.Rest ? 1 : (float)Math.Round(step.Speed / pulse.Quarters, 3)));
        }
    }

    /// <param name="Speed">1 for a move that is made for beats of this length.</param>
    /// <param name="Period">After how many beats it is the same again.</param>
    /// <param name="Phase">Which one of those this beat is.</param>
    private readonly record struct Step(DrumMove Move, float Speed, int Period = 1, int Phase = 0)
    {
        /// <summary>With the snare on the first or on the second beat it is one groove, which only starts somewhere else.</summary>
        private int Groove => (int)Move switch { >= 7 and <= 10 or >= 15 and <= 18 => (int)Move - 4, var other => other };

        /// <summary>Half time can go on here, but only start on the first or third beat. Until then there is a cymbal.</summary>
        public bool IsBetween => Period == 4 && Phase % 2 == 1;

        public bool GoesOnTo(Step next, int beats) => Groove == next.Groove && Speed == next.Speed && Period == next.Period && (Phase + beats) % Period == next.Phase;
    }

    private static Step StepFor(Beat beat, Pulse pulse, int cymbal)
    {
        var inPair = (pulse.InBar + (beat.SnareFirst ? 1 : 0)) % 2;
        var inBar = pulse.InBar % 4;
        return beat.Kind switch
        {
            Kind.EveryBeat => new(cymbal == 1 ? DrumMove.EveryBeatRide : DrumMove.EveryBeatHiHat, 1),
            Kind.DoubleTime => new(DrumMove.QuarterHiHat + Math.Min(cymbal, 2), 2),
            Kind.HalfTime => new(DrumMove.EighthHiHat + cymbal + inBar / 2 * 4, 0.5f, 4, inBar),
            Kind.NoSnare => new(DrumMove.HiHat + Math.Min(cymbal, 1), 1),
            Kind.SnareRoll => Roll(DrumMove.RollSnare, pulse),
            Kind.HighRoll => Roll(DrumMove.RollHighTom, pulse),
            Kind.MiddleRoll => Roll(DrumMove.RollMiddleTom, pulse),
            Kind.FloorRoll => Roll(DrumMove.RollFloorTom, pulse),
            _ => new((pulse.Length >= Eighths ? DrumMove.EighthHiHat : DrumMove.QuarterHiHat) + cymbal + inPair * 4, 1, 2, inPair),
        };
    }

    private static Step Roll(DrumMove roll, Pulse pulse) => new(roll, pulse.Length >= SlowEnoughToRoll ? 1 : 0.5f);

    /// <summary>What the right hand is on: 0 is the hi-hat, 1 the ride, 2 the crash and 3 the toms.</summary>
    private static int CymbalFor(string name, int number)
    {
        if (Has(name, "chorus", "hook", "refrain")) return number % 2 == 0 ? 1 : 2;
        if (Has(name, "solo", "lead", "shred", "outro", "end")) return 1;
        if (Has(name, "bridge", "break", "build")) return 3;
        return 0;
    }

    /// <summary>Two beats of drum roll into a new part, and one after some bars of the same.</summary>
    private DrumMove? FillAt(int i, Pulse pulse, int part, int bars)
    {
        if (pulse.BarLength < 3) return null;
        var left = pulse.BarLength - pulse.InBar; // beats until the next bar, with this one
        if (left > 2) return null;
        var bar = i + left < _pulses.Count ? _pulses[i + left].Time : long.MaxValue;
        if (part < _song.Parts.Count && Math.Abs(_song.Parts[part].Time - bar) < pulse.Length / 2) return left == 2 ? DrumMove.RollSnare : part % 2 == 0 ? DrumMove.RollFloorTom : DrumMove.RollMiddleTom;
        return left == 1 && bars > 0 && bars % BarsBetweenFills == 0 ? DrumMove.RollSnare : null;
    }

    private void Kick(Pulse pulse, Beat beat)
    {
        var isKick = beat.Kind switch
        {
            Kind.EveryBeat or Kind.DoubleTime => true,
            Kind.HalfTime => pulse.InBar % 4 == 0,
            _ => pulse.InBar % 2 == (beat.SnareFirst ? 1 : 0),
        };
        if (!isKick) return;
        _kicks.Add((pulse.Tick, pulse.Time));
        if (beat.Kind == Kind.Groove && pulse.InBar == 2 && pulse.Length >= Eighths) _kicks.Add((_song.TickOf(pulse.Time + pulse.Length / 2), pulse.Time + pulse.Length / 2));
    }

    private List<(long From, long Until)> SungParts()
    {
        var marks = _song.Marks.Where(mark => mark.Text is "sing_on" or "sing_off").ToList();
        if (marks.Count > 0) return Between(marks.Select(mark => (mark.Time, mark.Text == "sing_on")));
        var parts = _song.Parts;
        var isNamed = parts.Any(part => Has(part.Name, "verse", "chorus", "vocal", "refrain"));

        // Some songs have a name of their own for every part. Then the guitar is busy where nobody sings.
        var busy = isNamed || _song.IsBattle || _song.Lead is null ? 0 : BusynessOf(0, _song.LastNote);
        return Between(parts.Select((part, i) => (part.Time, isNamed ? Has(part.Name, Sung) && !Has(part.Name, Instrumental)
            : busy > 0 && !Has(part.Name, Instrumental) && BusynessOf(part.Time, i + 1 < parts.Count ? parts[i + 1].Time : _song.LastNote) < busy)));

        double BusynessOf(long from, long until) => _song.Lead!.Levels[^1].Count(note => note.Time >= from && note.Time < until) / (double)Math.Max(1, until - from);

        List<(long, long)> Between(IEnumerable<(long Time, bool IsOn)> changes)
        {
            var ranges = new List<(long, long)>();
            long? start = null;
            foreach (var (time, isOn) in changes)
            {
                if (isOn) start ??= time;
                else if (start is { } from)
                {
                    ranges.Add((from, time));
                    start = null;
                }
            }

            if (start is { } last) ranges.Add((last, _song.LastNote));
            return ranges;
        }
    }

    /// <summary>Lines of two bars with a breath at the end, and words that are not all of the same length.</summary>
    private void Sing(long from, long until)
    {
        var word = 0;
        var bar = -1;
        foreach (var pulse in _pulses.Where(pulse => pulse.Time >= from - pulse.Length / 3 && pulse.End <= until + pulse.Length / 3))
        {
            if (pulse.InBar == 0 || bar < 0) bar++;
            var isBreath = bar % 2 == 1 && pulse.InBar == pulse.BarLength - 1;
            var pattern = (bar * 7 + pulse.InBar * 5 + _pulses.Count) % 6;
            if (isBreath || pattern == 5) continue;
            if (pattern >= 2 && pulse.Length >= Eighths)
            {
                Say(pulse.Time, pulse.Length / 2, word++);
                Say(pulse.Time + pulse.Length / 2, pulse.Length / 2, word++);
            }
            else Say(pulse.Time, pulse.Length, word++);
        }
    }

    private void SingWords()
    {
        for (var i = 0; i < _song.Words.Count; i++)
        {
            var (start, end) = _song.Words[i];
            var next = i + 1 < _song.Words.Count ? _song.Words[i + 1].Start : long.MaxValue;
            var length = Math.Min(end > start ? end - start : LongestWord / 2, next - start);
            if (length > Consonant * 2) Say(start, length, i);
        }
    }

    /// <summary>A word closes the mouth a little, opens it, and lets it go again.</summary>
    private void Say(long time, long length, int word)
    {
        while (_mouth.Count > 0 && _mouth[^1].Time >= time - Consonant) _mouth.RemoveAt(_mouth.Count - 1);
        _mouth.Add((time - Consonant, word % 3 == 1 ? Mouth.Mbp : Mouth.Lntd));
        _mouth.Add((time, Vowels[word * 3 % Vowels.Length]));
        _mouth.Add((time + length * 3 / 4, Mouth.Closed));
    }

    /// <summary>The lowest fret that the guitar has at that moment, in eighths, for as long as the bass plays.</summary>
    private IReadOnlyList<ChartNote> MakeBass()
    {
        var lead = _song.Lead?.Levels[^1];
        if (lead is null || lead.Count == 0) return Array.Empty<ChartNote>();
        var marks = _song.Marks.Where(mark => mark.Text is "bass_on" or "bass_off").ToList();
        var rests = _drums.Select(drum => (drum.Time, IsOn: drum.Move != DrumMove.Rest)).ToList();
        var changes = marks.Count > 0 ? marks.Select(mark => (mark.Time, IsOn: mark.Text == "bass_on")).ToList() : rests;
        var notes = new List<ChartNote>();
        var (change, note, plays) = (0, 0, false);
        foreach (var pulse in _pulses.Where(pulse => pulse.Time < _song.LastNote))
        {
            for (; change < changes.Count && changes[change].Time < pulse.Time + pulse.Length / 3; change++) plays = changes[change].IsOn;
            if (!plays) continue;
            var parts = pulse.Length >= Eighths ? 2 : 1;
            for (var i = 0; i < parts; i++)
            {
                var time = pulse.Time + pulse.Length * i / parts;
                while (note + 1 < lead.Count && lead[note + 1].Time <= time) note++;
                var lane = Math.Max(2, lead[note].Lanes & -lead[note].Lanes);
                notes.Add(new(_song.TickOf(time), time, lane, NoteStyle.Strum, Array.Empty<HeldNote>()));
            }
        }

        return notes;
    }

    private static bool Has(string name, params string[] words) => Staging.Has(name.ToLowerInvariant(), words);
}
