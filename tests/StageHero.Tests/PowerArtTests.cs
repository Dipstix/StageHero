using StageHero.Look;
using StageHero.Looks;
using Xunit;

namespace StageHero.Tests;

/// <summary>Stage Power may be a show, but it must never flash, and the notes have to stay clear.</summary>
public class PowerArtTests
{
    private const double Frame = 1.0 / 60;

    private static readonly Paint Floor = Paint.Grey(35); // the game's own

    public static IEnumerable<object[]> Looks => PowerArt.Ids.Select(id => new object[] { id });

    public static IEnumerable<object[]> LooksAndSpeeds => PowerArt.Ids.SelectMany(id => new[] { 45, 89, 91, 120, 179, 240, 400 }.Select(speed => new object[] { id, speed }));

    [Fact]
    public void Every_look_for_Stage_Power_that_is_ready_can_be_drawn() =>
        Assert.Equal(Array.Empty<string>(), LookCatalogue.Ready.Where(look => look.Kind == LookKind.Power && look.Effects.Count == 0).Select(look => look.Id).Except(PowerArt.Ids));

    /// <summary>More than three flashes a second can make people ill. We stay at two, in every place on the lane, also at the start.</summary>
    [Theory]
    [MemberData(nameof(LooksAndSpeeds))]
    public void No_place_on_the_lane_flashes(string id, int beatsAMinute)
    {
        foreach (var startsAt in new[] { 0.0, 0.3, 0.6, 0.9 })
        {
            var moments = Play(new PowerClock(true), 7, time => startsAt + time * beatsAMinute / 60, _ => beatsAMinute / 60.0, onFor: 6);
            CheckFlashes(id, moments);
        }
    }

    [Theory]
    [MemberData(nameof(Looks))]
    public void It_does_not_flash_either_when_the_song_changes_its_speed(string id) =>
        CheckFlashes(id, Play(new PowerClock(true), 20, time => 3.5 * time - 2.5 * Math.Cos(time), time => 3.5 + 2.5 * Math.Sin(time), onFor: 20));

    [Theory]
    [MemberData(nameof(Looks))]
    public void It_is_never_near_white(string id)
    {
        foreach (var moment in Play(new PowerClock(true), 6, time => time * 2, _ => 2, onFor: 5).Where((_, i) => i % 5 == 0))
        {
            var lights = Places().Select(place => PowerArt.At(id, place.Across, place.Ahead, moment).On(Floor)).ToList();
            Assert.All(lights, light => Assert.InRange((light.Red + light.Green + light.Blue) / 3, 0, 165)); // the cap of a note has about 200
            Assert.InRange(lights.Average(light => (light.Red + light.Green + light.Blue) / 3), 0, 90);
        }
    }

    [Theory]
    [MemberData(nameof(Looks))]
    public void It_can_be_seen_from_the_first_moment_to_the_last(string id)
    {
        var moments = Play(new PowerClock(true), 6, time => time * 2, _ => 2, onFor: 5);
        var everywhere = (from ahead in Enumerable.Range(0, 12) from across in Enumerable.Range(-24, 49) select (Across: across * 0.1, Ahead: -2 + ahead * 1.9)).ToList(); // also between the usual places, for thin lines
        Assert.All(moments.Skip(20).Take(270), moment => Assert.InRange(everywhere.Max(place => Brightness(PowerArt.At(id, place.Across, place.Ahead, moment).On(Floor))), 0.12, 1)); // the floor has 0.02
        Assert.All(Places(), place => Assert.Equal(0, PowerArt.At(id, place.Across, place.Ahead, moments[^1]).Strength));
    }

    [Theory]
    [MemberData(nameof(Looks))]
    public void Nothing_moves_for_players_who_do_not_want_that(string id)
    {
        var moments = Play(new PowerClock(false), 6, time => time * 2, _ => 2, onFor: 6).Skip(30).ToList();
        foreach (var place in Places())
        {
            var first = PowerArt.At(id, place.Across, place.Ahead, moments[0]);
            Assert.All(moments.Where((_, i) => i % 7 == 0), moment => Assert.Equal(first, PowerArt.At(id, place.Across, place.Ahead, moment)));
        }

        Assert.Contains(Places(), place => Brightness(PowerArt.At(id, place.Across, place.Ahead, moments[0]).On(Floor)) > 0.08);
    }

    [Theory]
    [MemberData(nameof(Looks))]
    public void The_picture_has_the_light_of_each_place(string id)
    {
        var moment = new PowerMoment(1, 3, 6.2, false);
        var pixels = new byte[PowerArt.Width * PowerArt.Height * 4];
        PowerArt.Draw(id, moment, pixels);
        foreach (var (column, row) in new[] { (0, 0), (64, 60), (30, 200), (127, 511) })
        {
            var glow = PowerArt.At(id, ((column + 0.5) / PowerArt.Width * 2 - 1) * PowerArt.HalfWidth, PowerArt.From + (row + 0.5) / PowerArt.Height * (PowerArt.To - PowerArt.From), moment);
            var at = (row * PowerArt.Width + column) * 4;
            Assert.InRange(Math.Abs(pixels[at + 2] - glow.Color.Blue), 0, 0.51);
            Assert.InRange(Math.Abs(pixels[at + 3] - 255 * glow.Strength), 0, 0.51);
        }
    }

    [Theory]
    [MemberData(nameof(Looks))]
    public void It_can_leave_out_the_frets(string id)
    {
        var (whole, spared) = (new byte[PowerArt.Width * PowerArt.Height * 4], new byte[PowerArt.Width * PowerArt.Height * 4]);
        var before = -1.0;
        PowerArt.Draw(id, new PowerMoment(1, 3, 6, false), whole);
        PowerArt.Draw(id, new PowerMoment(1, 3, 6, false), spared, sparesFrets: true);
        for (var row = 0; row < PowerArt.Height; row++)
        {
            var ahead = PowerArt.From + (row + 0.5) / PowerArt.Height * (PowerArt.To - PowerArt.From);
            var strengths = Enumerable.Range(0, PowerArt.Width).Select(column => (row * PowerArt.Width + column) * 4 + 3).Where(at => whole[at] > 0).ToList();
            var part = strengths.Count == 0 ? 1 : strengths.Average(at => (double)spared[at] / whole[at]);
            if (Math.Abs(ahead) <= PowerArt.FretRow) Assert.Equal(0, part); // the frets have their own colours
            if (Math.Abs(ahead) > 1) Assert.Equal(1, part, 2); // and the rest is as always
            if (before >= 0) Assert.InRange(Math.Abs(part - before), 0, 0.3); // without a hard edge
            before = part;
        }
    }

    [Fact]
    public void The_signal_reaches_the_frets_on_the_beat()
    {
        double LightAt(double pulses) => Brightness(PowerArt.At("power.signal", 0, 0, new PowerMoment(1, 5, pulses, false)).On(Floor));
        Assert.True(LightAt(4) > 2 * LightAt(4.5));
        Assert.True(LightAt(4) > LightAt(3.85) && LightAt(4) > LightAt(4.15));
    }

    /// <summary>In a battle, light and lightning at the edges of a highway tell the player something.</summary>
    [Fact]
    public void Feedback_stays_in_the_middle()
    {
        foreach (var moment in Play(new PowerClock(true), 5, time => time * 2, _ => 2, onFor: 5).Where((_, i) => i % 5 == 0))
        {
            for (var ahead = -3.0; ahead < 28; ahead += 0.7) Assert.All(new[] { -2.4, 2.4 }, side => Assert.InRange(Brightness(PowerArt.At("power.feedback", side, ahead, moment).On(Floor)), 0, 0.03));
        }
    }

    [Fact]
    public void The_signal_starts_at_the_frets_and_goes_to_the_far_end()
    {
        double StrengthAt(double ahead, double since) => PowerArt.At("power.signal", 0, ahead, new PowerMoment(1, since, 0.2, false)).Strength;
        Assert.True(StrengthAt(0, 0.2) > 0.5);
        Assert.Equal(0, StrengthAt(25, 0.2));
        Assert.True(StrengthAt(25, 0.8) > 0.5);
    }

    [Fact]
    public void A_shop_can_show_it_over_the_small_picture_of_a_lane()
    {
        var frames = Enumerable.Range(0, 4).Select(i => PowerArt.DrawSmall("power.signal", PowerMoment.Shown(3 + i * 0.2, 1.2, isCalm: false))).ToList();
        Assert.All(frames, frame => Assert.Equal(LaneArt.DrawSmall("lane.garage").Width * 512 * 4, frame.Length));
        Assert.Equal(4, frames.Select(Convert.ToHexString).Distinct().Count());
        Assert.Equal(PowerArt.DrawSmall("power.signal", PowerMoment.Shown(3, 1.2, true)), PowerArt.DrawSmall("power.signal", PowerMoment.Shown(4, 1.2, true)));
    }

    [Fact]
    public void What_a_shop_shows_does_not_flash_either()
    {
        foreach (var id in PowerArt.Ids) CheckFlashes(id, Enumerable.Range(0, 1100).Select(i => PowerMoment.Shown(i * Frame, 1.2, isCalm: false)).ToList());
    }

    /// <summary>It is on the pages of the mod too, and those must not change.</summary>
    [Fact]
    public void The_signal_of_the_pages_is_as_it_was()
    {
        const double place = 0.4, time = 1.7;
        var waves = 0.5 * Math.Sin(place * 23 + time * 7) + 0.3 * Math.Sin(place * 57 - time * 11) + 0.2 * Math.Sin(place * 91 + time * 17);
        Assert.Equal(Math.Pow(Math.Sin(place * Math.PI), 2) * (0.35 + 0.65 * Math.Abs(waves)), SignalWave.Height(place, time), 9);
    }

    /// <summary>At once would be a flash, and too long would lie under notes that have their own colours again.</summary>
    [Fact]
    public void It_comes_and_goes_quickly_but_not_at_once()
    {
        var strengths = Play(new PowerClock(true), 3, time => time, _ => 1, onFor: 2).Select(moment => moment.Strength).ToList();
        Assert.All(strengths.Zip(strengths.Skip(1)), pair => Assert.InRange(Math.Abs(pair.Second - pair.First), 0, 0.2));
        var end = strengths.FindLastIndex(strength => strength == 1);
        Assert.InRange(strengths.FindIndex(strength => strength == 1), 5, 15);
        Assert.InRange(strengths.FindIndex(end, strength => strength == 0) - end, 8, 15); // a quarter of a second at most
    }

    /// <summary>Sparks that fly too fast are a flicker, also where they are too small to count as a flash.</summary>
    [Fact]
    public void Sparks_of_the_fire_stay_in_a_place_for_a_moment()
    {
        var (sparks, brief) = (0, 0);
        for (var ahead = 10.2; ahead < 13; ahead += 0.31) // above the flames
        for (var across = -2.4; across < 2.4; across += 0.13)
        {
            var frames = 0;
            var between = Enumerable.Range(0, 40).Min(i => PowerArt.At("power.bluefire", -2.4 + i * 0.12, ahead, new PowerMoment(1, 3, 0.5, false)).Strength);
            for (var i = 0; i < 600; i++)
            {
                var isLit = PowerArt.At("power.bluefire", across, ahead, new PowerMoment(1, 3 + i * Frame, 0.5, false)) .Strength > between + 0.01;
                if (isLit) frames++;
                else if (frames > 0)
                {
                    (sparks, brief, frames) = (sparks + 1, brief + (frames < 3 ? 1 : 0), 0);
                }
            }
        }

        Assert.True(sparks > 100, $"There are only {sparks} sparks.");
        Assert.InRange((double)brief / sparks, 0, 0.1);
    }

    [Fact]
    public void The_signal_leaves_the_far_beats_clear()
    {
        double LightAt(double ahead) => Enumerable.Range(0, 40).Max(i => Brightness(PowerArt.At("power.signal", 0, ahead, new PowerMoment(1, 5, 4 + i / 40.0, false)).On(Floor)));
        Assert.True(LightAt(22) < 0.6 * LightAt(1.1));
        Assert.True(LightAt(22) > 0.08); // but it is still there
    }

    [Fact]
    public void The_clock_finds_the_beat_again_after_a_jump()
    {
        var clock = new PowerClock(true);
        for (var i = 0; i < 600; i++) clock.Update(true, i * Frame + (i < 60 ? 0 : 0.4), 1, Frame);
        var off = clock.Now.Pulses - (599 * Frame + 0.4);
        Assert.InRange(Math.Abs(off - Math.Round(off)), 0, 0.05);
    }

    private static List<PowerMoment> Play(PowerClock clock, double seconds, Func<double, double> beat, Func<double, double> speed, double onFor)
    {
        var moments = new List<PowerMoment>();
        for (var time = 0.0; time < seconds; time += Frame)
        {
            clock.Update(time < onFor, beat(time), speed(time), Frame);
            moments.Add(clock.Now);
        }

        return moments;
    }

    private static IEnumerable<(double Across, double Ahead)> Places() =>
        from ahead in Enumerable.Range(0, 24) from across in new[] { -2.35, -1.7, -0.9, 0, 1.3, 2.1 } select (across, -2.5 + ahead * 1.27);

    private static void CheckFlashes(string id, IReadOnlyList<PowerMoment> moments)
    {
        foreach (var place in Places())
        {
            var tops = Flashes(moments.Select(moment => Brightness(PowerArt.At(id, place.Across, place.Ahead, moment).On(Floor))).ToList());
            for (var i = 2; i < tops.Count; i++) Assert.True(tops[i] - tops[i - 2] >= 1, $"Three flashes in {tops[i] - tops[i - 2]:0.00} seconds at {place}, from {tops[i - 2]:0.00}.");
        }
    }

    /// <summary>When it got brighter and then darker again, by at least half of what counts as a flash in the rules for web pages, in seconds.</summary>
    private static List<double> Flashes(IReadOnlyList<double> lights)
    {
        const double Counts = 0.05;
        var tops = new List<double>();
        var (low, high, at, isUp) = (lights[0], lights[0], 0, false);
        for (var i = 1; i < lights.Count; i++)
        {
            if (isUp)
            {
                if (lights[i] > high) (high, at) = (lights[i], i);
                else if (lights[i] < high - Counts)
                {
                    tops.Add(at * Frame);
                    (isUp, low) = (false, lights[i]);
                }
            }
            else if (lights[i] < low) low = lights[i];
            else if (lights[i] > low + Counts) (isUp, high, at) = (true, lights[i], i);
        }

        return tops;
    }

    /// <summary>How bright a colour is to the eye, from 0 to 1.</summary>
    private static double Brightness(Paint color) => 0.2126 * LaneArt.ToLight(color.Red) + 0.7152 * LaneArt.ToLight(color.Green) + 0.0722 * LaneArt.ToLight(color.Blue);
}
