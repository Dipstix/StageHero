using StageHero.Play;
using Xunit;

namespace StageHero.Tests;

public class PreviewTimerTests
{
    private readonly PreviewTimer _timer = new();

    [Fact]
    public void A_song_is_heard_once_the_player_stays_on_it()
    {
        Assert.Null(_timer.Update("a", 10));
        Assert.Null(_timer.Update("a", 10 + PreviewTimer.Wait / 2));
        Assert.Equal("a", _timer.Update("a", 10 + PreviewTimer.Wait));
        Assert.Equal("a", _timer.Update("a", 100));
    }

    [Fact]
    public void Scrolling_past_songs_plays_none_of_them()
    {
        for (var i = 0; i < 50; i++) Assert.Null(_timer.Update($"song {i}", 10 + i * PreviewTimer.Wait / 2));
    }

    [Fact]
    public void Another_song_ends_the_last_one_at_once()
    {
        _timer.Update("a", 10);
        Assert.Equal("a", _timer.Update("a", 11));
        Assert.Null(_timer.Update("b", 11.01));
        Assert.Null(_timer.Update("a", 11.02)); // and back again starts over
        Assert.Equal("a", _timer.Update("a", 12));
    }

    [Fact]
    public void Nothing_is_heard_without_a_song()
    {
        Assert.Null(_timer.Update(null, 10));
        Assert.Null(_timer.Update(null, 20));
        _timer.Update("a", 20);
        Assert.Equal("a", _timer.Update("a", 21));
        Assert.Null(_timer.Update(null, 21.01));
    }
}
