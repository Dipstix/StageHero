using System.Runtime.InteropServices;
using StageHero.Play;
using Xunit;

namespace StageHero.Tests;

/// <summary>With memory that is laid out as in the game.</summary>
public sealed class LiveNotesTests : IDisposable
{
    private readonly List<IntPtr> _memory = new();

    private IntPtr _notes;
    private IntPtr _held;
    private double _hold = 1;

    public void Dispose() => _memory.ForEach(Marshal.FreeHGlobal);

    private IntPtr Take(byte[] bytes)
    {
        var place = Marshal.AllocHGlobal(Math.Max(1, bytes.Length));
        Marshal.Copy(bytes, 0, place, bytes.Length);
        _memory.Add(place);
        return place;
    }

    /// <param name="notes">The time in seconds, the lanes, and the lanes of what is held with it for a second. Lanes are the game's: open is 1 and green is 2.</param>
    private LiveNotes Of(params (double Time, int Lanes, int[] Held)[] notes)
    {
        var (times, all, held, ends) = (new List<byte>(), new List<byte>(), new List<byte>(), new List<byte>());
        foreach (var (time, lanes, with) in notes)
        {
            times.AddRange(BitConverter.GetBytes((long)(time * 1e6)));
            all.AddRange(new byte[] { (byte)lanes, 1, Count(lanes), (byte)with.Length });
            all.AddRange(BitConverter.GetBytes(with.Length == 0 ? -1 : held.Count / 3));
            all.AddRange(BitConverter.GetBytes(-1));
            all.AddRange(BitConverter.GetBytes(-1));
            foreach (var each in with)
            {
                held.AddRange(new byte[] { (byte)each, Count(each), 1 });
                ends.AddRange(BitConverter.GetBytes((long)((time + _hold) * 1e6)));
            }
        }

        (_notes, _held) = (Take(all.ToArray()), Take(held.ToArray()));
        return new LiveNotes(new(Take(times.ToArray()), Take(times.ToArray()), _notes, notes.Length), new(Take(ends.ToArray()), Take(ends.ToArray()), _held, held.Count / 3));

        static byte Count(int lanes) => (byte)System.Numerics.BitOperations.PopCount((uint)lanes);
    }

    private static (double, int, int[]) Note(double time, int lanes, params int[] held) => (time, lanes, held);

    private byte[] Bytes(IntPtr place, int from, int count)
    {
        var bytes = new byte[count];
        Marshal.Copy(IntPtr.Add(place, from), bytes, 0, count);
        return bytes;
    }

    /// <summary>As the game draws them: the number of the note, the lane, the style and the state.</summary>
    private DrawnNotes Drawn(int room, params (int Note, int Lane, int Style, int State)[] notes)
    {
        var bytes = new byte[room * DrawnNotes.Size];
        for (var i = 0; i < notes.Length; i++)
        {
            BitConverter.GetBytes(1000L + notes[i].Note).CopyTo(bytes, i * 16);
            BitConverter.GetBytes(notes[i].Note).CopyTo(bytes, i * 16 + 8);
            new[] { (byte)notes[i].Lane, (byte)notes[i].Style, (byte)1, (byte)notes[i].State }.CopyTo(bytes, i * 16 + 12);
        }

        return new DrawnNotes(Take(bytes), notes.Length, room);
    }

    [Fact]
    public void Notes_on_the_highway_get_the_frets_that_they_have_now()
    {
        var notes = Of(Note(1, 2 | 4), Note(2, 2 | 4), Note(3, 4 | 8 | 16), Note(4, 32 | 16), Note(5, 1));
        var drawn = Drawn(12, (0, 1, 2, 0), (1, 1, 2, 1), (2, 2, 2, 0), (2, 3, 2, 0), (3, 5, 0, 0));

        drawn = drawn with { Count = drawn.Follow(notes, from: 1) };
        Assert.Equal(new[] { (0, 1, 2, 0), (1, 1, 2, 1), (2, 2, 0, 0), (2, 3, 0, 0), (2, 4, 0, 0), (3, 5, 0, 0), (3, 4, 0, 0) }, drawn.All.Select(note => (DrawnNotes.NumberOf(note), (int)Marshal.ReadByte(note, 12), (int)Marshal.ReadByte(note, 13), (int)DrawnNotes.StateOf(note))));
        Assert.Equal(new long[] { 1000, 1001, 1002, 1002, 1002, 1003, 1003 }, drawn.All.Select(note => Marshal.ReadInt64(note)));
        Assert.Equal(drawn.Count, drawn.Follow(notes, from: 1)); // nothing twice
    }

    [Fact]
    public void Without_room_for_more_notes_the_drawn_ones_stay_as_they_are()
    {
        var drawn = Drawn(2, (0, 1, 0, 0), (1, 1, 0, 0));
        Assert.Equal(2, drawn.Follow(Of(Note(1, 2 | 4), Note(2, 2 | 4)), 0));
        Assert.Equal(new[] { 0, 1 }, drawn.All.Select(DrawnNotes.NumberOf));
    }

    [Fact]
    public void Held_notes_on_the_highway_get_a_second_tail()
    {
        var notes = Of(Note(1, 2, 2), Note(2, 2, 2), Note(3, 4 | 8, 4, 8), Note(4, 32));
        for (var i = 1; i < 4; i++) notes.Double(i, 5);

        // Two starts, the number of the note, its own number, the lane, whether it is in a phrase, and the state.
        var bytes = new byte[8 * DrawnTails.Size];
        var tails = new (int Note, int Own, int Lane)[] { (0, 0, 1), (1, 1, 1), (2, 2, 2), (2, 3, 3) };
        for (var i = 0; i < tails.Length; i++)
        {
            BitConverter.GetBytes(tails[i].Note).CopyTo(bytes, i * 32 + 16);
            BitConverter.GetBytes(tails[i].Own).CopyTo(bytes, i * 32 + 20);
            bytes[i * 32 + 24] = (byte)tails[i].Lane;
            bytes[i * 32 + 25] = 1;
        }

        var place = Take(bytes);
        var drawn = new DrawnTails(place, 4, 8);
        Assert.Equal(5, drawn.Follow(notes, from: 1));
        Assert.Equal(new[] { (0, 1, 1), (1, 1, 1), (1, 2, 1), (2, 2, 1), (3, 3, 1) }, Enumerable.Range(0, 5).Select(i => (Marshal.ReadInt32(place, i * 32 + 20), (int)Marshal.ReadByte(place, i * 32 + 24), (int)Marshal.ReadByte(place, i * 32 + 25))));
        Assert.Equal(5, (drawn with { Count = 5 }).Follow(notes, from: 1));
    }

    [Fact]
    public void It_reads_times_and_frets()
    {
        var notes = Of(Note(1.5, 2), Note(2.25, 32 | 4), Note(3, 1));
        Assert.Equal((3, 1.5, 2.25), (notes.Count, notes.TimeOf(0), notes.TimeOf(1)));
        Assert.Equal(new[] { 0b00001, 0b10010, 0 }, Enumerable.Range(0, 3).Select(notes.FretsOf));
    }

    [Theory]
    [InlineData(0, 0)]
    [InlineData(1.5, 0)]
    [InlineData(1.6, 1)]
    [InlineData(3, 2)]
    [InlineData(9, 3)]
    public void It_finds_the_first_note_from_a_time(double time, int expected) => Assert.Equal(expected, Of(Note(1.5, 2), Note(2, 2), Note(3, 2)).FirstFrom(time));

    [Fact]
    public void Doubling_changes_that_note_and_nothing_else()
    {
        var notes = Of(Note(1, 2), Note(2, 2), Note(3, 2));
        var before = Bytes(_notes, 0, 48);
        notes.Double(1, 5);
        Assert.Equal(new[] { 1, 3, 1 }, Enumerable.Range(0, 3).Select(notes.FretsOf));

        before[16] = 2 | 4;
        before[18] = 2;
        Assert.Equal(before, Bytes(_notes, 0, 48));
    }

    [Fact]
    public void A_held_note_is_held_with_both_frets()
    {
        var notes = Of(Note(1, 4, 4), Note(2, 2, 2));
        notes.Double(1, 5);
        Assert.Equal(new byte[] { 4, 1, 1, 2 | 4, 2, 1 }, Bytes(_held, 0, 6));
        Assert.Equal(3, notes.FretsOf(1));
    }

    [Theory]
    [InlineData(1.5, 1)] // the red fret is still held
    [InlineData(2.0, 3)]
    public void A_fret_that_is_still_held_is_not_used_again(double time, int expected)
    {
        var notes = Of(Note(1, 4, 4), Note(1.2, 16), Note(time, 2));
        notes.Double(2, 5);
        Assert.Equal(expected, notes.FretsOf(2));
    }

    [Theory]
    [InlineData(1.5, 1)] // the red fret is needed while the green one is held
    [InlineData(2.0, 3)]
    public void A_held_note_does_not_take_a_fret_that_comes_during_it(double time, int expected)
    {
        var notes = Of(Note(1, 2, 2), Note(1.2, 16), Note(time, 4));
        notes.Double(0, 5);
        Assert.Equal(expected, notes.FretsOf(0));
    }

    [Fact]
    public void Open_notes_and_notes_held_for_different_times_stay_as_they_are()
    {
        var notes = Of(Note(1, 1), Note(2, 2 | 8, 2, 8), Note(3, 2 | 8, 2), Note(4, 62));
        var (before, held) = (Bytes(_notes, 0, 64), Bytes(_held, 0, 9));
        for (var i = 0; i < 4; i++) notes.Double(i, 5);
        Assert.Equal(before, Bytes(_notes, 0, 64));
        Assert.Equal(held, Bytes(_held, 0, 9));
    }

    [Fact]
    public void A_hammer_on_can_be_made_a_strum()
    {
        var notes = Of(Note(1, 2), Note(2, 4));
        notes.MakeStrum(1);
        Assert.Equal(new byte[] { 2, 1, 1, 0 }, Bytes(_notes, 0, 4));
        Assert.Equal(new byte[] { 4, 0, 1, 0 }, Bytes(_notes, 16, 4));
    }

    [Fact]
    public void A_note_that_was_hit_has_no_lanes_any_more_and_still_counts()
    {
        var notes = Of(Note(1, 2), Note(2, 4));
        Marshal.WriteByte(_notes, 0);
        var time = Take(BitConverter.GetBytes(1_000_000L));
        var again = new LiveNotes(new(time, time, _notes, 1), default);
        Assert.Equal((1, 0), (again.Count, again.FretsOf(0)));
        Assert.Equal((2, 0, 2), (notes.Count, notes.FretsOf(0), notes.FretsOf(1)));
    }

    [Fact]
    public void Battle_phrases_are_counted_and_solos_are_not()
    {
        var notes = Of(Note(1, 2), Note(2, 4), Note(3, 4), Note(4, 4));
        foreach (var (note, phrase, solo) in new[] { (0, 0, 5), (1, 0, 5), (2, -1, 5), (3, 1, -1) })
        {
            Marshal.WriteInt32(_notes, note * LiveNotes.NoteSize + 8, phrase);
            Marshal.WriteInt32(_notes, note * LiveNotes.NoteSize + 12, solo);
        }

        Assert.Equal(new Dictionary<int, int> { [0] = 2, [1] = 1 }, notes.PhraseSizes());
    }

    /// <summary>The mixed notes, read back as the game would have them.</summary>
    private LiveNotes Read((TimedCopy Notes, TimedCopy Held) mix)
    {
        return new LiveNotes(Put(mix.Notes), Put(mix.Held));

        TimedMemory Put(TimedCopy copy) => new(Take(Bytes(copy.Ticks)), Take(Bytes(copy.Times)), Take(copy.Items), copy.Count);

        static byte[] Bytes(long[] numbers) => numbers.SelectMany(BitConverter.GetBytes).ToArray();
    }

    private static string Describe(LiveNotes notes) => string.Join(' ', Enumerable.Range(0, notes.Count).Select(note => $"{notes.TimeOf(note)}:{notes.FretsOf(note)}{string.Concat(Enumerable.Range(notes.FirstHeld(note), notes.HeldWith(note)).Select(held => $"-{notes.EndOf(held)}"))}"));

    [Fact]
    public void Harder_notes_take_the_place_of_the_usual_ones_for_a_while()
    {
        var usual = Of(Note(1, 2, 2), Note(3, 4), Note(4, 4, 4), Note(6, 2, 2), Note(8, 2));
        var harder = Of(Note(1, 6), Note(3, 12), Note(3.5, 12, 4, 8), Note(4.5, 6), Note(5.5, 6), Note(6.5, 6));
        Assert.Equal("1:1-2 3:6 3.5:6-4.5-4.5 4.5:3 6:1-7 8:1", Describe(Read(usual.With(harder, 2.5, 5)!.Value)));
    }

    [Fact]
    public void What_is_held_when_the_notes_change_is_held_to_its_end()
    {
        var usual = Of(Note(2, 2, 2), Note(4.5, 4), Note(5.5, 4), Note(7, 4));
        var harder = Of(Note(2, 6), Note(2.7, 12), Note(3.2, 12), Note(4.9, 12, 4, 8), Note(6, 6));
        Assert.Equal("2:1-3 3.2:6 4.9:6-5.9-5.9 7:2", Describe(Read(usual.With(harder, 2.5, 5)!.Value)));
    }

    [Fact]
    public void Without_harder_notes_nothing_changes()
    {
        var usual = Of(Note(1, 2), Note(3, 4));
        Assert.Null(usual.With(Of(Note(1, 6), Note(9, 6)), 2, 5));
        _hold = 9;
        Assert.Null(Of(Note(1, 2, 2)).With(Of(Note(3, 6)), 2, 5)); // held all the time
    }

    [Fact]
    public void Memory_that_does_not_look_like_notes_is_refused()
    {
        Assert.Throws<InvalidOperationException>(() => Of(Note(2, 2), Note(1, 2)));
        Assert.Throws<InvalidOperationException>(() => Of(Note(1, 200)));
        Assert.Throws<InvalidOperationException>(() => Of(Note(1, 0))); // no lanes, and it never had any
        Assert.Throws<InvalidOperationException>(() => Of(Note(99999, 2)));
        _hold = -1;
        Assert.Throws<InvalidOperationException>(() => Of(Note(5, 2, 2)));
        Assert.Throws<InvalidOperationException>(() => new LiveNotes(new(_notes, IntPtr.Zero, _notes, 1), default));
        Assert.Throws<InvalidOperationException>(() => new LiveNotes(new(_notes, _notes, _notes, 0), default));
    }
}
