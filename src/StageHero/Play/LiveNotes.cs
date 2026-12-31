using System.Runtime.InteropServices;

namespace StageHero.Play;

/// <summary>Where the game keeps a list of things with a time: their places in the song counted two ways, and what they are.</summary>
public readonly record struct TimedMemory(IntPtr Ticks, IntPtr Times, IntPtr Items, int Count);

/// <summary>The same, not in the game yet.</summary>
public sealed record TimedCopy(long[] Ticks, long[] Times, byte[] Items)
{
    public int Count => Times.Length;
}

/// <summary>
/// The notes of one guitar part, right where the game keeps them, so that they can be changed while the song is played.
/// The game's own methods for one note or time do not work from a mod: what they return points to a copy.
/// </summary>
/// <remarks>
/// A time is a whole number of microseconds. A note is 16 bytes: its lanes, its style, the number of lanes, the number of
/// held notes that go with it, the number of the first of those, and the numbers of its battle phrase and its solo. A held note starts with its lanes and their number,
/// and its time is when it ends.
/// In all of them 1 is an open note, 2 is green and 32 is orange. A note that has been hit has no lanes any more.
/// </remarks>
public sealed class LiveNotes
{
    private const byte Strum = 0;
    public const int NoteSize = 16;
    public const int HeldSize = 3;

    private readonly TimedMemory _notes;
    private readonly TimedMemory _held;
    private readonly double _longestHold;

    /// <summary>Throws if this does not look like the notes of a song, because then nothing may be written there.</summary>
    public LiveNotes(TimedMemory notes, TimedMemory held)
    {
        (_notes, _held) = (notes, held);
        if (notes.Count is <= 0 or > 100_000 || held.Count is < 0 or > 100_000 || !IsThere(notes) || !IsThere(held)) throw NotNotes($"There are {notes.Count} notes and {held.Count} held ones.");

        var last = -60.0;
        for (var i = 0; i < Count; i++)
        {
            var time = TimeOf(i);
            var (lanes, laneCount, first, heldHere) = (ReadLanes(i), Marshal.ReadByte(NoteAt(i), 2), FirstHeld(i), HeldWith(i));
            if (time < last || time > 7200 || lanes > 63 || laneCount is 0 or > 6 || (lanes != 0 && laneCount != System.Numerics.BitOperations.PopCount((uint)lanes))) throw NotNotes($"Note {i} of {Count} has {laneCount} of the frets {lanes}, at {time} s and after {last} s.");
            if (heldHere > 0 && (first < 0 || first + heldHere > held.Count)) throw NotNotes($"Note {i} is held as {first} and {heldHere - 1} more of {held.Count}.");
            for (var hold = first; hold < first + heldHere; hold++)
            {
                if (EndOf(hold) < time || EndOf(hold) > 7200) throw NotNotes($"Note {i} at {time} s is held until {EndOf(hold)} s.");
                _longestHold = Math.Max(_longestHold, EndOf(hold) - time);
            }

            last = time;
        }

        static bool IsThere(TimedMemory memory) => memory.Count == 0 || (memory.Ticks != IntPtr.Zero && memory.Times != IntPtr.Zero && memory.Items != IntPtr.Zero);
        static InvalidOperationException NotNotes(string what) => new($"The game keeps its notes in another way than Stage Hero knows. {what}");
    }

    public int Count => _notes.Count;

    /// <summary>In seconds from the start of the song.</summary>
    public double TimeOf(int note) => Marshal.ReadInt64(_notes.Times, note * sizeof(long)) / 1e6;

    /// <summary>The frets of a note, where green is 1 and orange is 16. An open note is 0.</summary>
    public int FretsOf(int note) => ReadLanes(note) >> 1;

    /// <summary>The first note at this time or later, or <see cref="Count"/>.</summary>
    public int FirstFrom(double time)
    {
        var (from, to) = (0, Count);
        while (from < to)
        {
            var middle = (from + to) / 2;
            if (TimeOf(middle) < time) from = middle + 1;
            else to = middle;
        }

        return from;
    }

    /// <summary>The note has to be strummed, also if it was a hammer-on or a tap.</summary>
    public void MakeStrum(int note) => Marshal.WriteByte(NoteAt(note), 1, Strum);

    /// <summary>Gives a note one more fret. If it is held, that fret has to be held too. A note stays as it is if its frets are
    /// held for different times, or if the new fret would get in the way of another note that is held.</summary>
    /// <param name="fretCount">How many frets this difficulty uses.</param>
    public void Double(int note, int fretCount)
    {
        var (lanes, held) = (ReadLanes(note), HeldWith(note));
        var bigger = Duel.Double(lanes >> 1, fretCount) << 1;
        if ((lanes & 1) != 0 || bigger == lanes || held > 1 || IsInTheWay(note, bigger & ~lanes)) return;

        if (held == 1)
        {
            var place = IntPtr.Add(_held.Items, FirstHeld(note) * HeldSize);
            if (HeldLanes(FirstHeld(note)) != lanes) return;
            Write(place, bigger, countAt: 1);
        }

        Write(NoteAt(note), bigger, countAt: 2);

        static void Write(IntPtr place, int lanes, int countAt)
        {
            Marshal.WriteByte(place, (byte)lanes);
            Marshal.WriteByte(place, countAt, (byte)System.Numerics.BitOperations.PopCount((uint)lanes));
        }
    }

    /// <summary>How many notes each battle phrase has.</summary>
    public IReadOnlyDictionary<int, int> PhraseSizes() => Enumerable.Range(0, Count).GroupBy(note => Marshal.ReadInt32(NoteAt(note), 8)).Where(phrase => phrase.Key >= 0).ToDictionary(phrase => phrase.Key, phrase => phrase.Count());

    /// <summary>
    /// These notes, but with the ones of a harder part of the same song from one time until another. What is held on either
    /// side of a change is held to its end first, so no fret is ever needed twice.
    /// </summary>
    /// <returns>Null if that changes nothing.</returns>
    public (TimedCopy Notes, TimedCopy Held)? With(LiveNotes harder, double from, double until)
    {
        var before = FirstFrom(from);
        while (from < until && LastEnd(this, 0, before) is var end && end > from) before = FirstFrom(from = end);
        var (first, last) = (harder.FirstFrom(from), harder.FirstFrom(until));
        if (from >= until || first >= last) return null;
        var after = FirstFrom(Math.Max(until, LastEnd(harder, first, last)));

        var mix = new Mix();
        mix.Add(this, 0, before);
        mix.Add(harder, first, last);
        mix.Add(this, after, Count);
        return mix.Copies;

        static double LastEnd(LiveNotes notes, int from, int to) =>
            Enumerable.Range(from, to - from).SelectMany(note => Enumerable.Range(notes.FirstHeld(note), notes.HeldWith(note))).Select(notes.EndOf).DefaultIfEmpty(double.NegativeInfinity).Max();
    }

    /// <summary>Whether this lane is still held from an earlier note, or needed by a later one while this one is held.</summary>
    private bool IsInTheWay(int note, int lane)
    {
        var time = TimeOf(note);
        for (var i = note - 1; i >= 0 && TimeOf(i) + _longestHold > time; i--)
        {
            for (var hold = FirstHeld(i); hold < FirstHeld(i) + HeldWith(i); hold++) if ((HeldLanes(hold) & lane) != 0 && EndOf(hold) > time) return true;
        }

        if (HeldWith(note) == 0) return false;
        var end = EndOf(FirstHeld(note));
        for (var i = note + 1; i < Count && TimeOf(i) < end; i++) if ((ReadLanes(i) & lane) != 0) return true;
        return false;
    }

    public double EndOf(int hold) => Marshal.ReadInt64(_held.Times, hold * sizeof(long)) / 1e6;

    /// <summary>The lanes in which this is held. They count from 0, an open note, as bits.</summary>
    public int LanesHeld(int hold) => hold >= 0 && hold < _held.Count ? HeldLanes(hold) : 0;

    private int HeldLanes(int hold) => Marshal.ReadByte(_held.Items, hold * HeldSize);

    private IntPtr NoteAt(int note) => IntPtr.Add(_notes.Items, note * NoteSize);

    private int ReadLanes(int note) => Marshal.ReadByte(NoteAt(note));

    public int HeldWith(int note) => Marshal.ReadByte(NoteAt(note), 3);

    public int FirstHeld(int note) => Marshal.ReadInt32(NoteAt(note), 4);

    /// <summary>Notes from more than one place. Each one's held notes go into a new list, so their numbers change.</summary>
    private sealed class Mix
    {
        private readonly List<long> _ticks = new();
        private readonly List<long> _times = new();
        private readonly List<byte> _items = new();
        private readonly List<long> _heldTicks = new();
        private readonly List<long> _heldTimes = new();
        private readonly List<byte> _heldItems = new();

        public (TimedCopy, TimedCopy) Copies => (new(_ticks.ToArray(), _times.ToArray(), _items.ToArray()), new(_heldTicks.ToArray(), _heldTimes.ToArray(), _heldItems.ToArray()));

        public void Add(LiveNotes from, int first, int last)
        {
            for (var note = first; note < last; note++)
            {
                var item = Read(from._notes, note, NoteSize, _ticks, _times);
                if (from.HeldWith(note) > 0) BitConverter.GetBytes(_heldTimes.Count).CopyTo(item, 4);
                _items.AddRange(item);
                for (var i = 0; i < from.HeldWith(note); i++) _heldItems.AddRange(Read(from._held, from.FirstHeld(note) + i, HeldSize, _heldTicks, _heldTimes));
            }
        }

        private static byte[] Read(TimedMemory memory, int place, int size, List<long> ticks, List<long> times)
        {
            ticks.Add(Marshal.ReadInt64(memory.Ticks, place * sizeof(long)));
            times.Add(Marshal.ReadInt64(memory.Times, place * sizeof(long)));
            var item = new byte[size];
            Marshal.Copy(IntPtr.Add(memory.Items, place * size), item, 0, size);
            return item;
        }
    }
}
