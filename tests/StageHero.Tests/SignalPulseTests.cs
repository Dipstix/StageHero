using StageHero.Looks;
using Xunit;

namespace StageHero.Tests;

public class SignalPulseTests
{
    private const double Frame = 1.0 / 60;

    public static IEnumerable<object[]> Speeds => new[] { 40, 60, 89, 91, 119, 121, 140, 179, 181, 220, 300, 400 }.Select(speed => new object[] { speed });

    [Theory]
    [MemberData(nameof(Speeds))]
    public void It_is_calm_in_every_song(int beatsAMinute)
    {
        var levels = Play(new SignalPulse(true), 20, time => time * beatsAMinute / 60, _ => beatsAMinute / 60.0);
        Assert.InRange(MostTopsInASecond(levels), 0, 2);
        Assert.InRange(Tops(levels).Count / 20.0, 0.45, 1.55); // and it is always there
    }

    [Fact]
    public void It_stays_calm_when_the_song_changes_its_speed()
    {
        // From one beat a second to six and back, again and again.
        double SpeedAt(double time) => 3.5 + 2.5 * Math.Sin(time);
        double BeatAt(double time) => 3.5 * time - 2.5 * Math.Cos(time);
        Assert.InRange(MostTopsInASecond(Play(new SignalPulse(true), 60, BeatAt, SpeedAt)), 0, 2);
    }

    [Fact]
    public void Nothing_makes_the_light_jump()
    {
        var random = new Random(1);
        var pulse = new SignalPulse(true);
        var before = 0.0;
        for (var i = 0; i < 2000; i++)
        {
            pulse.Update(i / 300 % 2 == 0, random.NextDouble() * 100, 2, i % 100 == 0 ? 3 : Frame); // also after a frame that took very long
            Assert.InRange(Math.Abs(pulse.Level - before), 0, 0.36);
            Assert.InRange(pulse.Level, 0, 1);
            before = pulse.Level;
        }
    }

    [Fact]
    public void Its_top_is_on_the_beat()
    {
        var levels = Play(new SignalPulse(true), 10, time => time, _ => 1);
        Assert.All(Tops(levels).Skip(1), top => Assert.InRange(Math.Abs(top - Math.Round(top)), 0, 0.05));
    }

    [Fact]
    public void Without_pulses_the_light_stays_as_it_is()
    {
        var levels = Play(new SignalPulse(false), 10, time => time * 2, _ => 2);
        Assert.Single(levels.Skip(60).Distinct());
        Assert.InRange(levels[^1], 0.3, 0.8);
    }

    [Fact]
    public void After_Stage_Power_the_lane_is_exactly_as_before()
    {
        var pulse = new SignalPulse(true);
        Play(pulse, 3.3, time => time * 2, _ => 2);
        for (var i = 0; i < 30; i++) pulse.Update(false, 7, 2, Frame);
        Assert.Equal(0, pulse.Level);
        Assert.Equal(SignalPulse.Off, pulse.Light);
    }

    [Fact]
    public void It_is_never_near_white()
    {
        var wood = new Paint(57, 56, 57); // as light as the game's own floor gets
        Assert.All(new[] { (wood.Red, SignalPulse.Top.Red), (wood.Green, SignalPulse.Top.Green), (wood.Blue, SignalPulse.Top.Blue) },
            each => Assert.InRange(LaneArt.FromLight(LaneArt.ToLight(each.Item1) * each.Item2), 0, 90));
    }

    private static List<double> Play(SignalPulse pulse, double seconds, Func<double, double> beat, Func<double, double> speed)
    {
        var levels = new List<double>();
        for (var i = 0; i < seconds / Frame; i++)
        {
            pulse.Update(true, beat(i * Frame), speed(i * Frame), Frame);
            levels.Add(pulse.Level);
        }

        return levels;
    }

    /// <summary>When it was brighter than just before and just after, in seconds.</summary>
    private static List<double> Tops(IReadOnlyList<double> levels)
    {
        var tops = new List<double>();
        var isRising = false;
        for (var i = 1; i < levels.Count; i++)
        {
            if (levels[i] > levels[i - 1]) isRising = true;
            else if (levels[i] < levels[i - 1])
            {
                if (isRising) tops.Add((i - 1) * Frame);
                isRising = false;
            }
        }

        return tops;
    }

    private static int MostTopsInASecond(IReadOnlyList<double> levels) => Tops(levels) is var tops && tops.Count == 0 ? 0 : tops.Max(from => tops.Count(top => top >= from && top < from + 1));
}
