using StageHero.Careers;
using StageHero.Play;
using Xunit;

namespace StageHero.Tests;

public sealed class FinaleTests
{
    private static readonly EndMoment Moment = new(true, "Title", "Detail");

    private readonly Finale _finale = new();

    [Fact]
    public void It_shows_for_four_seconds_from_the_last_note()
    {
        Assert.False(_finale.IsShowing(10));

        _finale.Begin(Moment, 10);

        Assert.True(_finale.HasBegun);
        Assert.True(_finale.IsShowing(10));
        Assert.True(_finale.IsShowing(13.9));
        Assert.False(_finale.IsShowing(14));
    }

    [Fact]
    public void A_bigger_ending_takes_longer()
    {
        _finale.Begin(Moment with { Size = MomentSize.Boss }, 10);
        Assert.True(_finale.IsShowing(15.9));
        Assert.False(_finale.IsShowing(16));

        _finale.Begin(Moment with { Size = MomentSize.Career }, 10);
        Assert.True(_finale.IsShowing(17.9));
    }

    [Fact]
    public void Green_shows_the_rest_and_then_goes_on_but_not_while_the_song_plays()
    {
        var moment = Moment with { Stars = 5, Tips = 50 };
        _finale.Begin(moment, 10);
        _finale.Hurry(11);
        Assert.Equal(1, _finale.Age(11), 6); // it may be for the last seconds of the song

        Assert.False(_finale.MayFinish(11));
        _finale.Hurry(11);
        Assert.Equal(EndSteps.AllThereAt(moment), _finale.Age(11), 6);
        Assert.False(_finale.LetsGameGoOn(11));

        _finale.Hurry(11.5);
        Assert.False(_finale.LetsGameGoOn(11.5));
        _finale.Hurry(11.6); // a third time makes it no longer
        Assert.True(_finale.LetsGameGoOn(11.5 + Finale.FadeSeconds + 0.01));
    }

    [Fact]
    public void Someone_who_still_plays_when_the_battle_is_lost_does_not_skip_what_it_says()
    {
        _finale.Begin(Moment with { Passed = false }, 10);
        _finale.MayFinish(10);
        _finale.Hurry(11.5);
        Assert.Equal(1.5, _finale.Age(11.5), 6);
        _finale.Hurry(12.5);
        Assert.True(_finale.LetsGameGoOn(13));
    }

    [Fact]
    public void A_long_last_note_that_is_hit_early_is_not_over_yet()
    {
        Assert.False(_finale.LastNoteIsOver(false, 59.9));
        Assert.False(_finale.LastNoteIsOver(true, 60.0)); // hit, but the game does not count it yet
        Assert.False(_finale.LastNoteIsOver(true, 60.1));
        Assert.False(_finale.LastNoteIsOver(false, 60.2)); // being held
        Assert.False(_finale.LastNoteIsOver(false, 64));
        Assert.False(_finale.LastNoteIsOver(true, 64.1)); // let go
        Assert.False(_finale.LastNoteIsOver(true, 64.1)); // paused
        Assert.True(_finale.LastNoteIsOver(true, 64.4));
    }

    [Fact]
    public void Another_go_starts_from_nothing()
    {
        _finale.LastNoteIsOver(true, 60);
        _finale.Reset();
        Assert.False(_finale.LastNoteIsOver(true, 61));
    }

    [Fact]
    public void The_games_own_menu_means_nothing_until_the_results()
    {
        _finale.Begin(Moment, 10);
        Assert.False(_finale.GameIsLeaving(11)); // the song goes on, so it can still be paused

        _finale.MayFinish(12);
        Assert.True(_finale.GameIsLeaving(12));
        Assert.True(_finale.GameIsLeaving(15));
        Assert.False(_finale.GameIsLeaving(20)); // the game is stuck, so give its menu back
    }

    [Fact]
    public void If_it_cannot_be_shown_the_game_does_not_wait()
    {
        _finale.Begin(Moment, 10);
        _finale.MayFinish(11);
        _finale.TurnOff();
        Assert.True(_finale.LetsGameGoOn(11.1));

        _finale.Reset();
        _finale.Begin(Moment, 100);
        Assert.True(_finale.MayFinish(100));
    }

    [Fact]
    public void The_results_wait_for_it_even_if_the_game_asks_every_frame()
    {
        _finale.Begin(Moment, 10);

        Assert.False(_finale.MayFinish(11));
        Assert.True(_finale.GameIsWaiting);
        Assert.False(_finale.LetsGameGoOn(11));
        Assert.False(_finale.MayFinish(13));

        Assert.True(_finale.LetsGameGoOn(14));
        Assert.False(_finale.LetsGameGoOn(14.1)); // once is enough
        Assert.True(_finale.MayFinish(14.1));
        Assert.False(_finale.GameIsWaiting);
    }

    [Fact]
    public void It_stands_still_while_the_player_pauses()
    {
        _finale.Begin(Moment, 10);
        _finale.Tick(11, paused: false);
        _finale.Tick(12, paused: true);
        _finale.Tick(60, paused: true);
        Assert.Equal(1, _finale.Age(60));

        _finale.Tick(61, paused: false);
        Assert.True(_finale.IsShowing(62.9));
        Assert.False(_finale.IsShowing(63));
    }

    [Fact]
    public void After_giving_up_it_goes_on_although_the_game_is_paused()
    {
        _finale.Begin(Moment, 10);
        _finale.MayFinish(10);
        _finale.Tick(12, paused: true);
        _finale.Tick(14, paused: true);

        Assert.True(_finale.LetsGameGoOn(14));
    }

    [Fact]
    public void A_long_outro_does_not_make_the_game_wait()
    {
        _finale.Begin(Moment, 10);

        Assert.True(_finale.MayFinish(30));
        Assert.False(_finale.LetsGameGoOn(30));
    }

    [Fact]
    public void With_nothing_to_say_the_game_goes_straight_on()
    {
        _finale.Begin(null, 10);

        Assert.True(_finale.HasBegun);
        Assert.False(_finale.IsShowing(10));
        Assert.True(_finale.MayFinish(10));
    }

    [Fact]
    public void A_restart_clears_it()
    {
        _finale.Begin(Moment, 10);
        _finale.MayFinish(11);

        _finale.Reset();

        Assert.False(_finale.HasBegun);
        Assert.False(_finale.GameIsWaiting);
        Assert.False(_finale.IsShowing(11));
        Assert.False(_finale.LetsGameGoOn(20));
    }
}
