using StageHero.Audio;
using StageHero.Careers;
using StageHero.Play;
using Xunit;

namespace StageHero.Tests;

public sealed class BigMomentTests
{
    private static IEnumerable<MomentEffect> Made => Enum.GetValues<MomentEffect>().Where(effect => StoryEffects.Of(effect) is null);

    public static IEnumerable<object[]> Sounds => Made.Select(effect => new object[] { effect });

    [Theory]
    [MemberData(nameof(Sounds))]
    public void Every_sound_is_quieter_than_the_music_and_has_no_click_at_its_ends(MomentEffect effect)
    {
        var tape = MomentSynth.Of(effect);
        var samples = tape.Left.Concat(tape.Right).ToList();
        Assert.All(samples, sample => Assert.True(double.IsFinite(sample)));
        Assert.InRange(samples.Max(Math.Abs), 0.02, 0.61);
        Assert.InRange(tape.Left.Average(), -0.002, 0.002);
        Assert.InRange(20 * Math.Log10(tape.Loudness()), -33, -17);
        Assert.InRange(tape.Length / (double)Tape.Rate, 0.2, 6);
        Assert.All(new[] { tape.Left[0], tape.Right[0], tape.Left[^1], tape.Right[^1] }, end => Assert.InRange(Math.Abs(end), 0, 0.0005));
        Assert.InRange(tape.Left.Take(20).Max(Math.Abs), 0, 0.3);
        Assert.Equal(MomentSynth.Wav(effect), MomentSynth.Wav(effect));
    }

    [Fact]
    public void Stars_tips_and_trophies_are_the_recordings_of_the_rewards()
    {
        var recorded = Enum.GetValues<MomentEffect>().Except(Made).ToList();
        Assert.Equal(new[] { MomentEffect.Star, MomentEffect.LastStar, MomentEffect.Coins, MomentEffect.Trophy }, recorded);
        Assert.All(recorded, effect =>
        {
            Assert.Contains(StoryEffects.Of(effect)!.Value, StoryEffects.Rewards);
            Assert.False(StoryEffects.Loops(StoryEffects.Of(effect)!.Value)); // nobody would stop it
            Assert.Throws<ArgumentOutOfRangeException>(() => MomentSynth.Of(effect));
        });
    }

    [Fact]
    public void The_heartbeat_is_the_quietest_of_them_and_has_nothing_high_in_it()
    {
        var heart = MomentSynth.Of(MomentEffect.Heartbeat);
        Assert.All(Made, effect => Assert.True(MomentSynth.Of(effect).Loudness() >= heart.Loudness()));
        Assert.InRange(Power(heart.Left.High(300)) / Power(heart.Left), 0, 0.01);

        static double Power(double[] sound) => sound.Sum(sample => sample * sample);
    }

    [Fact]
    public void The_heart_beats_faster_and_faster_but_never_twice_a_second()
    {
        var starts = Starts(isClose: true);
        var pauses = starts.Zip(starts.Skip(1), (first, second) => first - second).ToList();
        Assert.InRange(pauses.Min(), 0.6, 0.8);
        Assert.InRange(pauses.Max(), 1.1, 1.3);
        Assert.All(pauses.Zip(pauses.Skip(1)), pair => Assert.True(pair.Second < pair.First + 0.002)); // so it cannot have the beat of the song
    }

    [Fact]
    public void It_is_seen_in_the_last_30_seconds_if_it_is_close_and_else_only_while_it_is_heard()
    {
        Assert.InRange(Starts(isClose: true)[0], 28, 30);
        Assert.InRange(Starts(isClose: false)[0], 9, 10);
        Assert.Equal(new[] { 0f, 0f, 0f }, new[] { LastSeconds.Pulse(31, true), LastSeconds.Pulse(15, false), LastSeconds.Pulse(0, true) });
        Assert.Equal(new[] { true, true, false, false }, new[] { 0.5, 0.36, 0.3, 0.7 }.Select(LastSeconds.IsClose));
    }

    [Fact]
    public void Each_beat_is_heard_once_also_after_a_pause()
    {
        var (heart, battle) = (new Heartbeat(), new object());
        var heard = new List<double>();
        for (var left = 40.0; left > -1; left -= 0.01)
        {
            if (heart.IsDue(battle, left)) heard.Add(left);
            if (Math.Abs(left - 5) < 0.005) for (var again = 6.5; again > 5; again -= 0.01) Assert.False(heart.IsDue(battle, again)); // the game goes back a little
        }

        Assert.InRange(heard.Count, 11, 14);
        Assert.InRange(heard[0], 9, 10);
        Assert.False(heart.IsDue(null, 5));
        Assert.True(heart.IsDue(new object(), 5)); // another battle
    }

    public static IEnumerable<object[]> Ends => Enum.GetValues<MomentSize>().SelectMany(size => Enumerable.Range(0, 6).Select(stars => new object[] { size, stars }));

    [Theory]
    [MemberData(nameof(Ends))]
    public void Stars_and_tips_are_all_there_well_before_the_moment_goes(MomentSize size, int stars)
    {
        var moment = new EndMoment(true, "Title", "Detail", size) { Stars = stars, Tips = 100, Extra = "+$100" };
        Assert.InRange(EndSteps.AllThereAt(moment), 0.5, moment.Seconds - Finale.FadeSeconds - 0.7);
        Assert.Equal((0, 50, 100), (EndSteps.TipsNow(moment, EndSteps.TipsAt(moment)), EndSteps.TipsNow(moment, EndSteps.TipsAt(moment) + 0.4), EndSteps.TipsNow(moment, 20)));
    }

    [Theory]
    [MemberData(nameof(Ends))]
    public void The_sign_of_a_full_combo_lands_between_the_stars_and_the_tips(MomentSize size, int stars)
    {
        var moment = new EndMoment(true, "Title", "Detail", size) { Stars = stars, Tips = 100, Extra = "+$100", IsFullCombo = true };
        Assert.InRange(EndSteps.AllThereAt(moment), 0.5, moment.Seconds - Finale.FadeSeconds - 0.4);
        var heard = new List<EndCue>();
        for (var i = 1; i < 1000; i++) heard.AddRange(EndSteps.Between(moment, (i - 1) / 100.0, i / 100.0));
        Assert.Equal(Enumerable.Repeat(EndCueKind.Star, stars).Append(EndCueKind.FullCombo).Append(EndCueKind.Tips), heard.Select(cue => cue.Kind));
        Assert.Equal(SongVerdict.EveryNote, SongVerdict.Words(stars, 5, isFullCombo: true));
    }

    [Fact]
    public void Each_star_is_heard_once_and_then_the_tips()
    {
        var moment = new EndMoment(true, "Title", "Detail") { Stars = 3, Tips = 30 };
        var heard = new List<EndCue>();
        for (var i = 1; i < 400; i++) heard.AddRange(EndSteps.Between(moment, (i - 1) / 100.0, i / 100.0));
        Assert.Equal(new EndCue[] { new(EndCueKind.Star, 0), new(EndCueKind.Star, 1), new(EndCueKind.Star, 2), new(EndCueKind.Tips, 0) }, heard);
        Assert.Empty(EndSteps.Between(moment, 0.1, EndSteps.AllThereAt(moment))); // green
        Assert.Empty(EndSteps.Between(new EndMoment(false, "Title", "Detail"), 0, 4));
    }

    [Theory]
    [InlineData(5, null, SongVerdict.AllStars)]
    [InlineData(5, 5, SongVerdict.AllStars)]
    [InlineData(4, 3, SongVerdict.Better)]
    [InlineData(2, 1, SongVerdict.Better)]
    [InlineData(1, null, SongVerdict.Close)]
    [InlineData(1, 3, SongVerdict.Close)]
    [InlineData(4, 4, null)]
    [InlineData(3, null, null)]
    [InlineData(3, 5, null)]
    public void The_words_fit_how_it_was_played(int stars, int? before, string? words) => Assert.Equal(words, SongVerdict.Words(stars, before));

    /// <summary>When a beat is strongest, in seconds that are left.</summary>
    private static List<double> Starts(bool isClose)
    {
        var starts = new List<double>();
        for (var i = 31000; i > 0; i--)
            if (LastSeconds.Pulse(i / 1000.0, isClose) is var now && now > 0.99 && (starts.Count == 0 || starts[^1] - i / 1000.0 > 0.3)) starts.Add(i / 1000.0);
        return starts;
    }
}
