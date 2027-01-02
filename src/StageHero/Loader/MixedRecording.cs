using System.Runtime.InteropServices;

namespace StageHero.Loader;

/// <summary>One recording in memory that was made of more than one file. It goes when the song and everything that plays it are done with it.</summary>
internal sealed unsafe class MixedRecording
{
    private int _users = 1; // the song itself

    public MixedRecording(long frames, int rate)
    {
        (Frames, Rate) = (frames, rate);
        At = (IntPtr)NativeMemory.Alloc((nuint)Bytes);
    }

    public IntPtr At { get; private set; }

    public long Frames { get; }

    public int Rate { get; }

    public uint Bytes => checked((uint)(Frames * SoundMix.BytesPerFrame));

    public void Use() => Interlocked.Increment(ref _users);

    public void Done()
    {
        if (Interlocked.Decrement(ref _users) != 0) return;
        NativeMemory.Free((void*)At);
        At = IntPtr.Zero;
    }
}
