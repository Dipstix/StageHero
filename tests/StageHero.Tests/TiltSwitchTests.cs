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
}
