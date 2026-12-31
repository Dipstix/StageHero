using StageHero.Play;
using Xunit;

namespace StageHero.Tests;

public sealed class TiltSwitchTests
{
    private const double Frame = 1 / 60.0;

    private readonly TiltSwitch _tilt = new();
    private double _time;

    /// <summary>How often the guitar was raised in this time.</summary>
    private int Hold(bool game, float? tilt, double seconds)
    {
        var count = 0;
        for (var end = _time + seconds; _time < end; _time += Frame) if (_tilt.IsRaised(game, tilt, _time)) count++;
        return count;
    }

    [Fact]
    public void Quick_tilts_count_although_the_game_takes_the_guitar_for_raised()
    {
        Assert.Equal(0, Hold(false, 0, 1));
        Assert.Equal(1, Hold(true, 0.9f, 0.3));
        for (var i = 0; i < 5; i++)
        {
            Assert.Equal(0, Hold(true, 0.1f, 0.3)); // down, but the game has not noticed
            Assert.Equal(1, Hold(true, 0.9f, 0.3));
        }
    }

    [Fact]
    public void Slow_tilts_count_once()
    {
        for (var i = 0; i < 3; i++)
        {
            Assert.Equal(0, Hold(false, 0.1f, 1));
            Assert.Equal(1, Hold(true, 0.4f, 0.4)); // the game can be earlier than half of the way
            Assert.Equal(0, Hold(true, 0.9f, 1));
        }
    }

    [Theory]
    [InlineData(0.35f, 0.7f)] // always held a little high, so it never comes below a fixed height
    [InlineData(0.1f, 0.45f)] // not up far enough for the game
    [InlineData(0.6f, 0.95f)]
    [InlineData(0.75f, 1f)] // hardly any room left above it
    public void It_counts_from_where_the_guitar_usually_is(float usual, float raised)
    {
        Hold(false, usual, 5);
        for (var i = 0; i < 5; i++)
        {
            Assert.Equal(1, Hold(false, raised, 0.3));
            Assert.Equal(0, Hold(false, usual, 0.3));
        }
    }

    [Fact]
    public void Moving_about_while_playing_does_not_count()
    {
        Hold(false, 0.3f, 2);
        for (var i = 0; i < 50; i++) Assert.Equal(0, Hold(false, 0.35f + 0.14f * MathF.Sin(i), 0.2));
    }

    [Fact]
    public void Another_way_to_sit_becomes_the_usual_one()
    {
        Hold(false, 0f, 2);
        for (var tilt = 0f; tilt < 0.5f; tilt += 0.01f) Assert.Equal(0, Hold(false, tilt, 0.1));
        Assert.Equal(1, Hold(false, 0.9f, 0.3));
    }

    [Theory]
    [InlineData(0.1f, 0.45f, 0.3f)]
    [InlineData(0.35f, 0.7f, 0.55f)]
    public void A_guitar_that_stays_a_little_up_can_be_tilted_again(float usual, float raised, float after)
    {
        Hold(false, usual, 2);
        Assert.Equal(1, Hold(false, raised, 0.3));
        Assert.Equal(0, Hold(false, after, 5));
        Assert.Equal(1, Hold(true, 0.95f, 0.3));
    }

    [Fact]
    public void A_guitar_that_is_held_up_for_long_counts_once()
    {
        Hold(false, 0.1f, 1);
        Assert.Equal(1, Hold(true, 0.9f, 1));
        for (var i = 0; i < 50; i++) Assert.Equal(0, Hold(true, 0.9f + 0.07f * MathF.Sin(i), 0.2));
    }

    [Fact]
    public void A_jump_of_the_sensor_does_not_count()
    {
        Hold(false, 0.3f, 1);
        for (var i = 0; i < 20; i++) Assert.Equal(0, Hold(false, 0.8f, Frame / 2) + Hold(false, 0.3f, 0.3));
    }

    [Fact]
    public void A_guitar_that_shakes_counts_once()
    {
        Hold(false, 0.1f, 1);
        Assert.Equal(1, Hold(true, 0.6f, 0.1));
        for (var i = 0; i < 20; i++) Assert.Equal(0, Hold(true, 0.2f, 0.05) + Hold(true, 0.7f, 0.05));
    }

    [Fact]
    public void Without_a_word_from_the_guitar_it_is_what_the_game_says()
    {
        Assert.Equal(1, Hold(true, null, 1));
        Assert.Equal(0, Hold(false, null, 1));
        Assert.Equal(1, Hold(true, null, 1));
    }

    [Fact]
    public void A_guitar_that_is_raised_while_the_game_hangs_counts_too()
    {
        var tilt = new TiltSwitch();
        for (var i = 0; i < 60; i++) Assert.False(tilt.IsRaised(false, 0.3f, i / 60.0));
        tilt.IsRaised(false, 0.66f, 3);
        Assert.True(tilt.IsRaised(false, 0.66f, 3.05));
    }

    [Theory]
    [InlineData(0.3f, 0.65f, false)]
    [InlineData(0.1f, 0.45f, false)]
    [InlineData(0.3f, 0.8f, true)]
    public void Another_way_to_sit_after_a_pause_is_not_a_tilt_but_the_next_one_is(float before, float after, bool isUp)
    {
        var tilt = new TiltSwitch();
        for (var i = 0; i < 60; i++) Assert.False(tilt.IsRaised(false, before, i / 60.0));
        tilt.Forget();
        for (var i = 0; i < 60; i++) Assert.False(tilt.IsRaised(isUp, after, 5 + i / 60.0));
        for (var i = 0; i < 30; i++) Assert.False(tilt.IsRaised(false, 0.2f, 6 + i / 60.0));
        Assert.Contains(true, Enumerable.Range(0, 10).Select(i => tilt.IsRaised(false, 0.6f, 6.5 + i / 60.0)).ToList());
    }
}
