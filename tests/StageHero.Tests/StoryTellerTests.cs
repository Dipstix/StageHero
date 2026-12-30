using StageHero.Careers;
using StageHero.Play;
using Xunit;

namespace StageHero.Tests;

public class StoryTellerTests
{
    private readonly GreenGuard _guard = new();
    private readonly List<string> _log = new();
    private readonly StoryTeller _teller;

    public StoryTellerTests() => _teller = new StoryTeller(_guard, tellsByItself: true);

    [Fact]
    public void Without_a_new_scene_things_go_on_at_once()
    {
        Tell(null);
        Assert.Null(_teller.Run);
        Assert.Equal(new[] { "afterwards" }, _log); // and nothing was seen
    }

    [Fact]
    public void A_scene_holds_up_what_comes_after_it_until_green_has_gone_on()
    {
        Tell(Page(0));
        Assert.Empty(_log);
        Assert.True(Press(MenuButton.Green, 101)); // the rest of the lines
        Assert.Empty(_log);
        Assert.True(Press(MenuButton.Green, 103));
        Assert.Equal(new[] { "seen", "afterwards" }, _log);
        Assert.Null(_teller.Run);
    }

    [Fact]
    public void A_double_tap_never_does_two_things()
    {
        Tell(Page(0));
        Assert.True(Press(MenuButton.Green, 101));
        Assert.False(Press(MenuButton.Green, 101.1));
        Assert.NotNull(_teller.Run);

        Assert.True(Press(MenuButton.Green, 103));
        Assert.False(_guard.Allows(103.1)); // it would start a song on the page underneath
    }

    [Theory]
    [InlineData(MenuButton.Green, 2)]
    [InlineData(MenuButton.Red, 1)]
    public void An_impatient_player_gets_through_it_too(MenuButton button, int presses)
    {
        Tell(Page(0));
        var (counted, now) = (0, 100.0);
        while (_teller.Run is not null)
        {
            now += 0.3;
            if (Press(button, now)) counted++;
        }

        Assert.Equal(presses, counted);
        Assert.InRange(now, 102, 100 + presses * 2.5);
    }

    [Theory]
    [InlineData(MenuButton.Green)]
    [InlineData(MenuButton.Red)]
    public void What_the_player_was_still_pressing_when_the_scene_came_does_not_count(MenuButton button)
    {
        Tell(Page(0));
        Assert.False(Press(button, 100.3));
        Assert.Empty(_log);
        Assert.NotNull(_teller.Run);
    }

    [Fact]
    public void Red_skips_the_scene_and_the_news_still_comes()
    {
        Tell(Page(0));
        Assert.True(Press(MenuButton.Red, 101));
        Assert.Equal(new[] { "seen", "afterwards" }, _log);
    }

    [Fact]
    public void A_second_tap_on_red_does_not_close_the_page_too()
    {
        Assert.False(_teller.IsSecondTap(MenuButton.Red, MenuPhase.Press, 90));
        Tell(Page(0));
        Assert.False(_teller.IsSecondTap(MenuButton.Red, MenuPhase.Press, 101)); // it is for the scene
        Press(MenuButton.Red, 101);
        Assert.True(_teller.IsSecondTap(MenuButton.Red, MenuPhase.Press, 101.2));
        Assert.False(_teller.IsSecondTap(MenuButton.Green, MenuPhase.Press, 101.2));
        Assert.False(_teller.IsSecondTap(MenuButton.Red, MenuPhase.Press, 102));
    }

    [Fact]
    public void Red_does_not_start_the_song_that_the_scene_was_in_front_of()
    {
        Tell(Page(0), isBeforeSong: true);
        Assert.True(_teller.IsBeforeSong);
        Press(MenuButton.Red, 101);
        Assert.Equal(new[] { "seen" }, _log);
        Assert.False(_teller.IsBeforeSong);
    }

    [Fact]
    public void Green_does_start_it()
    {
        Tell(Page(0), isBeforeSong: true);
        Press(MenuButton.Green, 101);
        Press(MenuButton.Green, 103);
        Assert.Equal(new[] { "seen", "afterwards" }, _log);
    }

    [Fact]
    public void Other_buttons_and_held_ones_do_nothing()
    {
        Assert.False(Press(MenuButton.Green, 90)); // no scene
        Tell(Page(0));
        Assert.False(Press(MenuButton.Down, 101));
        Assert.False(_teller.Press(MenuButton.Green, MenuPhase.Hold, 101));
        Assert.False(_teller.Press(MenuButton.Red, MenuPhase.Release, 101));
        Assert.Empty(_log);
    }

    [Fact]
    public void Closing_the_page_counts_as_seen_but_does_not_go_on()
    {
        Tell(Page(0));
        _teller.Close();
        _teller.Close(); // the page can also close without a scene
        Assert.Equal(new[] { "seen" }, _log);
        Assert.Null(_teller.Run);
    }

    [Fact]
    public void A_scene_stays_where_it_is_while_the_game_asks_something()
    {
        Tell(Page(0));
        var run = _teller.Run;
        Tell(Page(1)); // the page opens again
        Assert.Same(run, _teller.Run);
        Assert.Empty(_log);
    }

    [Fact]
    public void A_scene_whose_page_never_came_back_was_not_seen()
    {
        Tell(Page(0));
        _teller.Forget();
        Assert.Null(_teller.Run);
        Assert.Empty(_log);
    }

    [Fact]
    public void A_scene_that_cannot_be_drawn_is_not_seen_and_holds_nothing_up()
    {
        Tell(Page(0));
        _teller.Fail();
        Assert.Equal(new[] { "afterwards" }, _log);
        _teller.Fail();
        Assert.Single(_log);
    }

    [Fact]
    public void What_comes_after_a_scene_may_be_another_one()
    {
        _teller.Tell(Page(0), 100, () => { }, () => Tell(Page(1)));
        Press(MenuButton.Red, 101);
        Assert.Equal(Page(1).Scene, _teller.Run!.Page.Scene);
    }

    [Fact]
    public void Old_scenes_come_when_asked_for_also_if_new_ones_do_not_come_by_themselves()
    {
        var teller = new StoryTeller(_guard, tellsByItself: false);
        teller.Tell(Page(0), 100, () => _log.Add("seen"), () => _log.Add("afterwards"));
        Assert.Null(teller.Run);
        Assert.Equal(new[] { "afterwards" }, _log);

        Assert.False(teller.TellAgain(Array.Empty<ScenePage>(), 110));
        Assert.True(teller.TellAgain(new[] { Page(6), Page(7) }, 110));
        Assert.False(teller.TellAgain(new[] { Page(0) }, 110));
        foreach (var now in new[] { 112, 114, 116, 118 })
        {
            Assert.NotNull(teller.Run);
            Assert.True(teller.Press(MenuButton.Green, MenuPhase.Press, now));
        }

        Assert.Null(teller.Run);
        Assert.Single(_log);
    }

    private void Tell(ScenePage? page, bool isBeforeSong = false) => _teller.Tell(page, 100, () => _log.Add("seen"), () => _log.Add("afterwards"), isBeforeSong);

    private bool Press(MenuButton button, double now) => _teller.Press(button, MenuPhase.Press, now);

    private static ScenePage Page(int scene) => new(LastSignalScenes.All[scene], null, null, scene, 7);
}
