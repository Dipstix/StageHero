namespace StageHero.Loader;

/// <summary>What is known of a recording that is in memory: <paramref name="Frames"/> moments, each with a number for every channel.</summary>
internal readonly record struct Samples(IntPtr At, long Frames, int Channels, int Rate, SampleKind Kind);

/// <summary>How a number is written, with FMOD's own numbers for them.</summary>
internal enum SampleKind { Short = 2, Float = 5 }

/// <summary>Adds up recordings that belong together, such as the kick, the snare and the cymbals of one drummer. The game only takes one for each musician.</summary>
internal static unsafe class SoundMix
{
    public const int Channels = 2, BytesPerFrame = Channels * sizeof(short);

    private const float Knee = 0.8f;

    /// <summary>How long all of it is at this rate.</summary>
    public static long FramesOf(IEnumerable<Samples> parts, int rate) => parts.Max(part => part.Frames * rate / part.Rate);

    /// <param name="into">Gets a left and a right number for each moment.</param>
    /// <param name="rate">How many moments there are in a second of it. A part with another rate is stretched to this.</param>
    public static void Mix(IReadOnlyList<Samples> parts, short* into, long frames, int rate)
    {
        const int piece = 1 << 16;
        Parallel.For(0, (frames + piece - 1) / piece, index =>
        {
            var (from, to) = (index * piece, Math.Min(frames, (index + 1) * piece));
            for (var frame = from; frame < to; frame++)
            {
                float left = 0, right = 0;
                for (var i = 0; i < parts.Count; i++)
                {
                    var part = parts[i];
                    left += At(part, frame, 0, rate);
                    right += At(part, frame, part.Channels > 1 ? 1 : 0, rate); // one channel is heard on both sides
                }

                (into[frame * 2], into[frame * 2 + 1]) = (Round(left), Round(right));
            }
        });
    }

    private static float At(in Samples part, long frame, int channel, int rate)
    {
        if (part.Rate == rate) return frame < part.Frames ? Number(part, frame, channel) : 0;
        var place = (double)frame * part.Rate / rate;
        var before = (long)place;
        if (before >= part.Frames) return 0;
        var (low, high) = (Number(part, before, channel), Number(part, Math.Min(part.Frames - 1, before + 1), channel));
        return low + (high - low) * (float)(place - before);
    }

    private static float Number(in Samples part, long frame, int channel) => part.Kind == SampleKind.Float
        ? ((float*)part.At)[frame * part.Channels + channel]
        : ((short*)part.At)[frame * part.Channels + channel] / 32768f;

    /// <summary>All drums at once can be louder than a number can say. Cutting that off would crackle, so the loudest moments are pressed together.</summary>
    private static short Round(float value)
    {
        var loud = Math.Abs(value);
        if (loud > Knee) value = Math.Sign(value) * (Knee + (1 - Knee) * MathF.Tanh((loud - Knee) / (1 - Knee)));
        return (short)MathF.Round(value * 32767);
    }
}
