using System.Runtime.InteropServices;

namespace StageHero.Play;

/// <summary>The notes that can be seen on a highway, right where the game keeps them. Each fret of a note is one of its own here.</summary>
/// <remarks>One is 16 bytes: its time, the number of the note, its lane, its style, whether it belongs to a phrase, and what has happened to it.
/// They are sorted by the number of the note. The lanes count from 0, an open note, to 5, orange.</remarks>
public readonly record struct DrawnNotes(IntPtr First, int Count, int Room)
{
    public const int Size = 16;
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

    /// <summary>The first note that has not been drawn yet, or 0.</summary>
    public int Next => All.Select(NumberOf).DefaultIfEmpty(-1).Max() + 1;

    public static int NumberOf(IntPtr drawn) => Marshal.ReadInt32(drawn, sizeof(long));

    public static byte StateOf(IntPtr drawn) => Marshal.ReadByte(drawn, StateAt);

    public static void SetState(IntPtr drawn, byte state) => Marshal.WriteByte(drawn, StateAt, state);

    /// <summary>Notes from this one on have changed while they could be seen, so the frets that they have got are added, and all are drawn as strummed.</summary>
    /// <returns>How many there are now. If there is no room for more, the rest is played but not seen.</returns>
    public int Follow(LiveNotes notes, int from)
    {
        var count = Count;
        for (var i = 0; i < count; i++)
        {
            var drawn = IntPtr.Add(First, i * Size);
            var number = NumberOf(drawn);
            if (number < from || number >= notes.Count || StateOf(drawn) != 0) continue;
            Marshal.WriteByte(drawn, StyleAt, 0);
            if (i + 1 < count && NumberOf(IntPtr.Add(drawn, Size)) == number) continue; // only after the last fret of each note
            var missing = notes.FretsOf(number) << 1;
            for (var other = i; other >= 0 && NumberOf(IntPtr.Add(First, other * Size)) is var its && its == number; other--) missing &= ~(1 << Marshal.ReadByte(IntPtr.Add(First, other * Size), LaneAt));
            for (var lane = 1; lane <= 5 && count < Room; lane++)
            {
                if ((missing & 1 << lane) == 0) continue;
                var rest = new byte[(count - i) * Size];
                Marshal.Copy(drawn, rest, 0, rest.Length);
                Marshal.Copy(rest, 0, IntPtr.Add(drawn, Size), rest.Length); // the same once more, and then in the other lane
                drawn = IntPtr.Add(drawn, Size);
                Marshal.WriteByte(drawn, LaneAt, (byte)lane);
                (i, count) = (i + 1, count + 1);
            }
        }

        return count;
    }
}
