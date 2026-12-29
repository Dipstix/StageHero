using System.Text;
using StageHero.Audio;
using Xunit;

namespace StageHero.Tests;

public sealed class SynthTests
{
    [Theory]
    [InlineData(Effect.Hit)]
    [InlineData(Effect.BossHit)]
    [InlineData(Effect.CareerHit)]
    [InlineData(Effect.SignalLost)]
    [InlineData(Effect.PowerCut)]
    [InlineData(Effect.Bell)]
    [InlineData(Effect.Whistle)]
    [InlineData(Effect.AmpOverload)]
    [InlineData(Effect.DifficultyUp)]
    [InlineData(Effect.DoubleNotes)]
    [InlineData(Effect.LeftyFlip)]
    [InlineData(Effect.BrokenString)]
    [InlineData(Effect.WhammyBar)]
    [InlineData(Effect.DeathDrain)]
    public void A_sound_is_a_full_wav_file_that_ends_in_silence(Effect effect)
    {
        var file = Synth.Wav(effect);

        Assert.Equal("RIFF", Encoding.ASCII.GetString(file[..4]));
        Assert.Equal("WAVE", Encoding.ASCII.GetString(file[8..12]));
        Assert.Equal(file.Length - 8, BitConverter.ToInt32(file, 4));
        Assert.Equal(file.Length - 44, BitConverter.ToInt32(file, 40));

        var samples = Enumerable.Range(0, (file.Length - 44) / 2).Select(i => (int)BitConverter.ToInt16(file, 44 + i * 2)).ToArray();
        Assert.InRange(samples.Max(Math.Abs), 13000, 30000);
        Assert.InRange(samples.TakeLast(50).Max(Math.Abs), 0, 60);
    }

    [Fact]
    public void Every_attack_has_a_sound_of_its_own() => Assert.Equal(Enum.GetValues<StageHero.Play.Attack>().Length, Enum.GetValues<StageHero.Play.Attack>().Select(Synth.Of).Distinct().Count());

    [Fact]
    public void The_second_hit_comes_with_the_line_below_the_title()
    {
        var file = Synth.Wav(Effect.CareerHit);

        Assert.True(Loudness(1.5) > 2 * Loudness(1.4));

        double Loudness(double from) => Enumerable.Range((int)(from * Synth.Rate), Synth.Rate / 20).Average(i => Math.Abs((double)BitConverter.ToInt16(file, 44 + i * 2)));
    }

    [Fact]
    public void The_dying_signal_comes_back_for_an_instant()
    {
        Assert.InRange(Synth.Dying(0), 0.99, 1.01);
        Assert.True(Synth.Dying(1.7) > 3 * Synth.Dying(1.3));
        Assert.True(Synth.Dying(2.4) < 0.01);
    }
}
