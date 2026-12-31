using System.Runtime.InteropServices;

namespace StageHero.Play;

/// <summary>The notes that can be seen on a highway, right where the game keeps them. Each fret of a note is one of its own here.</summary>
/// <remarks>One is 16 bytes: its time, the number of the note, its lane, its style, whether it belongs to a phrase, and what has happened to it.
/// They are sorted by the number of the note. The lanes count from 0, an open note, to 5, orange.</remarks>
public readonly record struct DrawnNotes(IntPtr First, int Count, int Room)
{
    public const int Size = 16;
    private const int NumberAt = 8;
    private const int LaneAt = 12;
    private const int StyleAt = 13;
    private const int StateAt = 15;

    public IEnumerable<IntPtr> All
    {
        get
        {
            var (first, count) = (First, Count);
            return Enumerable.Range(0, count).Select(i => IntPtr.Add(first, i * Size));
        }
    }

    public static int NumberOf(IntPtr drawn) => Marshal.ReadInt32(drawn, NumberAt);

    public static byte StateOf(IntPtr drawn) => Marshal.ReadByte(drawn, StateAt);

    public static void SetState(IntPtr drawn, byte state) => Marshal.WriteByte(drawn, StateAt, state);

    /// <summary>Notes from this one on have changed while they could be seen, so the frets that they have got are added, and all are drawn as strummed.</summary>
    /// <returns>How many there are now. If there is no room for more, the rest is played but not seen.</returns>
    public int Follow(LiveNotes notes, int from)
    {
        foreach (var drawn in All) if (NumberOf(drawn) >= from && NumberOf(drawn) < notes.Count && StateOf(drawn) == 0) Marshal.WriteByte(drawn, StyleAt, 0);
        return DrawnFrets.Add(First, Count, Room, Size, NumberAt, LaneAt, StateAt, number => number >= from && number < notes.Count ? notes.FretsOf(number) << 1 : 0);
    }
}

/// <summary>The same for the tails of the notes that are held. One is 32 bytes: when it starts and ends, the number of its note, its own number,
/// its lane, whether it belongs to a phrase, and what has happened to it. They are sorted by their own number.</summary>
public readonly record struct DrawnTails(IntPtr First, int Count, int Room)
{
    public const int Size = 32;
    private const int NoteAt = 16;
    private const int NumberAt = 20;
    private const int LaneAt = 24;
    private const int StateAt = 26;

    /// <inheritdoc cref="DrawnNotes.Follow"/>
    public int Follow(LiveNotes notes, int from)
    {
        var (first, count) = (First, Count);
        var own = Enumerable.Range(0, count).Select(i => IntPtr.Add(first, i * Size)).Where(tail => Marshal.ReadInt32(tail, NoteAt) >= from).Select(tail => Marshal.ReadInt32(tail, NumberAt)).ToHashSet();
        return DrawnFrets.Add(first, count, Room, Size, NumberAt, LaneAt, StateAt, number => own.Contains(number) ? notes.LanesHeld(number) : 0);
    }
}

/// <summary>What is drawn for a note has one entry for each of its frets, next to each other.</summary>
internal static class DrawnFrets
{
    /// <summary>Copies the last entry of each note once for every fret that it has not got yet.</summary>
    /// <param name="lanesOf">The lanes that the note with this number has now, as bits, or 0 to leave it as it is.</param>
    /// <returns>How many entries there are now.</returns>
    public static int Add(IntPtr first, int count, int room, int size, int numberAt, int laneAt, int stateAt, Func<int, int> lanesOf)
    {
        for (var i = 0; i < count; i++)
        {
            var drawn = At(i);
            var number = NumberOf(i);
            if (Marshal.ReadByte(drawn, stateAt) != 0 || (i + 1 < count && NumberOf(i + 1) == number)) continue; // only after its last one
            var missing = lanesOf(number) & ~1; // open notes have no other fret
            for (var other = i; other >= 0 && NumberOf(other) == number; other--) missing &= ~(1 << Marshal.ReadByte(At(other), laneAt));
            for (var lane = 1; lane <= 5 && count < room; lane++)
            {
                if ((missing & 1 << lane) == 0) continue;
                var rest = new byte[(count - i) * size];
                Marshal.Copy(drawn, rest, 0, rest.Length);
                drawn = IntPtr.Add(drawn, size);
                Marshal.Copy(rest, 0, drawn, rest.Length); // the same once more, and then in the other lane
                Marshal.WriteByte(drawn, laneAt, (byte)lane);
                (i, count) = (i + 1, count + 1);
            }
        }

        return count;

        IntPtr At(int place) => IntPtr.Add(first, place * size);

        int NumberOf(int place) => Marshal.ReadInt32(At(place), numberAt);
    }
}
