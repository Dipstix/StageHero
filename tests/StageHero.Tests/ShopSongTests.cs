using StageHero.Looks;
using StageHero.Shop;
using Xunit;

namespace StageHero.Tests;

public class ShopSongTests
{
    private const double Frame = 1 / 60.0;

    [Fact]
    public void Notes_come_closer_at_an_even_pace_and_are_hit_at_the_frets()
    {
        var song = Begin();
        for (var frame = 0; frame < 60 * 30; frame++)
        {
            var before = song.Coming.ToArray();
            song.Move(Frame);
            var after = song.Coming.ToArray();
            var gone = before[0].Away - after[0].Away < 0 ? 1 : 0; // the first one was hit
            for (var i = 0; i + gone < before.Length; i++) Assert.Equal((before[i + gone].Fret, before[i + gone].Away - ShopSong.Speed * Frame), (after[i].Fret, after[i].Away), new Near());
            Assert.All(after, note => Assert.InRange(note.Away, -ShopSong.Speed * Frame, 50));
            if (gone == 1 && before[0].Fret >= 0) Assert.Contains(Enumerable.Range(0, EffectShape.Hits), hit => song.Mood.Hits[hit * 4 + 1] == 0 && song.Mood.Hits[hit * 4] == before[0].Fret - 2);
        }
    }

    [Fact]
    public void All_that_a_look_can_do_is_seen_within_twenty_seconds()
    {
        var song = Begin();
        var (power, begins, most, least) = (0.0, 0.0, 0.0, 1.0);
        for (var frame = 0; frame < 60 * 20; frame++)
        {
            song.Move(Frame);
            if (song.IsPowerOn) power += Frame;
            if (power == 0) begins += Frame;
            most = Math.Max(most, song.Mood.Streak);
            if (power > 0) least = Math.Min(least, song.Mood.Streak);
        }

        Assert.InRange(begins, 0, 0.1); // the best comes first
        Assert.InRange(power, 4, 9);
        Assert.InRange(most, 0.95, 1);
        Assert.InRange(least, 0, 0.3); // somebody missed one
        Assert.InRange(song.Mood.Streak, 0.9, 1); // and all is well again before it begins again
    }

    [Fact]
    public void Someone_who_looks_at_a_Stage_Power_does_not_have_to_wait()
    {
        var song = Begin(LookKind.Power);
        var seconds = 0.0;
        for (; !song.IsPowerOn; seconds += Frame) song.Move(Frame);
        Assert.InRange(seconds, 0.5, 1.5);
        Assert.Equal(0, song.Mood.Since, 1);
    }

    [Fact]
    public void It_begins_again_for_each_look_and_makes_nothing_new_in_a_frame()
    {
        var song = Begin();
        for (var frame = 0; frame < 900; frame++) song.Move(Frame);
        song.Begin(LookKind.Notes);
        Assert.Equal((0, 0), (song.Mood.Scroll, song.Mood.Streak));
        song.Begin(LookKind.Lane);
        Assert.True(song.IsPowerOn);
        Assert.InRange(song.Mood.Streak, 0.7, 1);
        song.Move(Frame);
        var before = GC.GetAllocatedBytesForCurrentThread();
        for (var frame = 0; frame < 600; frame++) song.Move(Frame);
        Assert.Equal(before, GC.GetAllocatedBytesForCurrentThread());
    }

    [Fact]
    public void Notes_are_hit_in_slow_motion_every_two_seconds()
    {
        var song = Begin(LookKind.Notes);
        var (hits, slow) = (new List<double>(), new List<double>()); // when, in seconds of the player
        var wasSlow = false;
        for (var frame = 1; frame < 60 * 20; frame++)
        {
            var before = song.Coming.ToArray();
            song.Move(Frame);
            var after = song.Coming.ToArray();
            var isHit = after[0].Away > before[0].Away;
            var speed = (isHit ? before[1].Away - after[0].Away : before[0].Away - after[0].Away) / Frame / ShopSong.NearSpeed;
            Assert.InRange(speed, ShopSong.Slow * 0.99, 1.3);
            if (isHit) hits.Add(frame * Frame);
            var isSlow = speed < 0.3;
            if (isSlow && !wasSlow) slow.Add(frame * Frame);
            wasSlow = isSlow;
        }

        Assert.All(slow.Zip(slow.Skip(1)), pair => Assert.InRange(pair.Second - pair.First, 1.6, 2.4));
        Assert.All(slow, from => Assert.Contains(hits, hit => hit - from is > -0.05 and < 0.3)); // it is slow already when the note is there
        Assert.InRange(hits.Count, 1.7 * slow.Count, 2.3 * slow.Count);
    }

    [Theory]
    [InlineData(LookKind.Lane)]
    [InlineData(LookKind.Power)]
    [InlineData(LookKind.Notes)]
    [InlineData(LookKind.Fire)]
    [InlineData(null)]
    public void A_still_can_be_taken_at_any_time_of_the_song(LookKind? kind)
    {
        var song = new ShopSong(pulses: true);
        song.Begin(kind);
        song.Skip(4.6);
        Assert.InRange(song.Mood.Clock, 4.59, 4.61);
        Assert.InRange(song.Mood.Streak, kind == LookKind.Fire ? 0.7 : 0.95, 1);
        Assert.Contains(Enumerable.Range(0, EffectShape.Hits), hit => song.Mood.Hits[hit * 4 + 3] > 0);
    }

    [Fact]
    public void A_fire_goes_through_its_colours_while_its_fingers_hold_the_notes()
    {
        var song = Begin(LookKind.Fire);
        var (colors, last) = (new List<int>(), 0);
        for (var seconds = 0.0; seconds < 12.4; seconds += Frame)
        {
            song.Move(Frame);
            Assert.False(song.IsPowerOn);
            if ((int)song.Mood.Fire.Heat is var color && color != last) colors.Add(last = color);
            if (song.Mood.Fire.Heat > 1.1 && song.Coming[0] is { Fret: >= 0 } next && next.Away < 0.3) Assert.InRange(song.Mood.Fire.Fingers[next.Fret * 4], 0.3, 1);
        }

        Assert.Equal(new[] { 1, 2, 3 }, colors);
        for (var frame = 0; frame < 60; frame++) song.Move(Frame);
        Assert.Equal(0, song.Mood.Fire.Heat); // somebody missed a note

        song.Begin(LookKind.Fire, isForPower: true); // just bought
        Assert.InRange(song.Mood.Fire.Heat, 2.9, 3.5);
    }

    private static ShopSong Begin(LookKind kind = LookKind.Lane)
    {
        var song = new ShopSong(pulses: true);
        song.Begin(kind);
        return song;
    }

    private sealed class Near : IEqualityComparer<(int Fret, double Away)>
    {
        public bool Equals((int Fret, double Away) a, (int Fret, double Away) b) => a.Fret == b.Fret && Math.Abs(a.Away - b.Away) < 1e-6;
        public int GetHashCode((int Fret, double Away) note) => note.Fret;
    }
}
