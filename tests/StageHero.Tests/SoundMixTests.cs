using StageHero.Loader;
using Xunit;

namespace StageHero.Tests;

public sealed unsafe class SoundMixTests
{
    [Fact]
    public void Everything_is_heard_at_once_and_one_channel_on_both_sides()
    {
        short[] kick = { 1000, 2000, 3000, 4000 }; // left and right
        float[] snare = { 0.1f, 0.2f, 0.3f }; // one channel, and a moment longer
        fixed (short* one = kick)
        fixed (float* two = snare)
        {
            var mixed = Mix(48000, new Samples((IntPtr)one, 2, 2, 48000, SampleKind.Short), new Samples((IntPtr)two, 3, 1, 48000, SampleKind.Float));

            Assert.Equal(6, mixed.Length);
            Near(new[] { 1000 + 3277, 2000 + 3277, 3000 + 6553, 4000 + 6553, 9830, 9830 }, mixed);
        }
    }

    [Fact]
    public void A_part_with_another_rate_keeps_its_speed()
    {
        var slow = Enumerable.Range(0, 44100).Select(i => (short)(i / 2)).ToArray();
        fixed (short* at = slow)
        {
            var mixed = Mix(48000, new Samples((IntPtr)at, slow.Length, 1, 44100, SampleKind.Short));

            Assert.Equal(48000, mixed.Length / 2); // still one second
            Near(new[] { 11025 }, new[] { mixed[48000] }); // and in the middle it is halfway
        }
    }

    [Fact]
    public void Too_loud_is_pressed_together_and_never_turns_over()
    {
        var loud = Enumerable.Range(0, 200).Select(i => (i - 100) / 50f).ToArray(); // from -2 to 2
        fixed (float* at = loud)
        {
            var mixed = Mix(48000, new Samples((IntPtr)at, loud.Length, 1, 48000, SampleKind.Float)).Where((_, i) => i % 2 == 0).ToArray();

            Assert.Equal(mixed.OrderBy(value => value), mixed);
            Near(new[] { 16384 }, new[] { mixed[125] }); // 0.5 is as it was
        }
    }

    [Fact]
    public void A_mix_stays_until_everybody_is_done_with_it()
    {
        var mix = new MixedRecording(10, 48000);
        mix.Use();
        mix.Done();
        Assert.NotEqual(IntPtr.Zero, mix.At);
        mix.Done();
        Assert.Equal(IntPtr.Zero, mix.At);
    }

    private static short[] Mix(int rate, params Samples[] parts)
    {
        var mixed = new short[SoundMix.FramesOf(parts, rate) * SoundMix.Channels];
        fixed (short* into = mixed) SoundMix.Mix(parts, into, mixed.Length / SoundMix.Channels, rate);
        return mixed;
    }

    private static void Near(int[] expected, short[] actual) => Assert.All(expected.Zip(actual), pair => Assert.InRange(pair.Second, pair.First - 2, pair.First + 2));
}
