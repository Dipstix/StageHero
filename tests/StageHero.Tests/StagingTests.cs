using StageHero.Loader;
using Xunit;

namespace StageHero.Tests;

public class StagingTests
{
    private const long Second = 1_000_000;

    [Theory]
    [InlineData(60)]
    [InlineData(95)]
    [InlineData(130)]
    [InlineData(200)]
    public void The_camera_cuts_on_a_beat_every_few_seconds(int beatsPerMinute)
    {
        var beats = Beats(beatsPerMinute, 180);
        var cuts = new Staging(beats, new[] { (0L, "Intro"), (31 * Second, "Verse 1") }, 180 * Second).Cuts;

        Assert.All(cuts, cut => Assert.Contains(beats, beat => beat.Time == cut));
        Assert.All(cuts.Zip(cuts.Skip(1), (first, second) => (second - first) / 1e6), length => Assert.InRange(length, 0.9, 5));
        Assert.InRange(cuts.Count, 55, 110);
        Assert.InRange(cuts[^1], 174 * Second, 180 * Second);
    }

    [Fact]
    public void There_is_a_cut_at_every_new_section()
    {
        var beats = Beats(120, 60);
        var sections = new[] { (0L, "Intro"), (7 * Second, "Verse 1"), (23 * Second, "Chorus 1"), (41 * Second, "Solo") };

        var cuts = new Staging(beats, sections, 60 * Second).Cuts;

        Assert.All(sections, section => Assert.Contains(section.Item1, cuts));
    }

    [Fact]
    public void The_band_and_the_lights_follow_the_sections()
    {
        var staging = new Staging(Beats(120, 60), new[] { (0L, "Verse 1"), (20 * Second, "Guitar solo 1"), (40 * Second, "Chorus 2") }, 60 * Second);

        Assert.Equal(new[] { Feeling.Light, Feeling.Powerful, Feeling.Excited }, staging.Feelings.Select(feeling => feeling.Feeling));
        Assert.Equal(new[] { 0L, 20 * Second, 40 * Second }, staging.Lights.Select(light => light.Time));
        Assert.Equal(new[] { (0L, 0), (20 * Second, 1), (40 * Second, 0) }, staging.InFocus);
    }

    [Fact]
    public void A_song_without_sections_changes_too()
    {
        var staging = new Staging(Beats(120, 90), Array.Empty<(long, string)>(), 90 * Second);

        Assert.Equal(5, staging.Feelings.Count);
        Assert.NotEmpty(staging.Cuts);
    }

    [Fact]
    public void A_song_without_beats_has_no_cuts() => Assert.Empty(new Staging(Array.Empty<(long, bool)>(), Array.Empty<(long, string)>(), Second).Cuts);

    private static List<(long Time, bool IsBar)> Beats(int perMinute, int seconds) =>
        Enumerable.Range(0, seconds * perMinute / 60).Select(beat => (beat * 60 * Second / perMinute, beat % 4 == 0)).ToList();
}
