using StageHero.Guitar;
using Xunit;

namespace StageHero.Tests;

public class GuitarTestTests
{
    private readonly List<string> _log = new();

    [Fact]
    public void The_finished_result_stays_up_briefly_then_hides()
    {
        var test = StartWithGuitar();
        Press(test, GuitarControls.All, now: 10);

        test.Tick(10 + GuitarTest.FinishedSeconds - 0.1);
        Assert.True(test.Visible);
        test.Tick(10 + GuitarTest.FinishedSeconds);
        Assert.False(test.Visible);
        Assert.Contains("Guitar test finished: all nine controls work.", _log);
    }

    [Fact]
    public void A_broken_control_cannot_keep_the_panel_up_and_is_named_in_the_log()
    {
        var test = StartWithGuitar();
        Press(test, GuitarControls.All & ~GuitarControls.Tilt, now: 10);

        test.Tick(10 + GuitarTest.IdleSeconds - 0.1);
        Assert.True(test.Visible);
        for (var i = 0; i < 3; i++) test.Tick(10 + GuitarTest.IdleSeconds + i);
        test.LogMissing();
        Assert.False(test.Visible);
        Assert.Single(_log, line => line == "Not seen working yet on First: Tilt.");
    }

    [Fact]
    public void Each_new_control_restarts_the_countdown_but_repeats_do_not()
    {
        var test = StartWithGuitar();
        Press(test, GuitarControls.Green, now: 50);
        Press(test, GuitarControls.Green, now: 100);

        test.Tick(50 + GuitarTest.IdleSeconds);
        Assert.False(test.Visible);
    }

    [Fact]
    public void Trading_strums_on_two_guitars_keeps_both_results_and_does_not_flood_the_log()
    {
        var test = StartWithGuitar();
        Press(test, GuitarControls.Green, now: 1);
        test.UseGuitar(2, "Second", "B", 2);
        Press(test, GuitarControls.Red, now: 2);
        var lines = _log.Count;

        for (var i = 0; i < 100; i++)
        {
            test.UseGuitar(1, "First", "A", 3);
            Press(test, GuitarControls.Green, now: 3);
            Assert.Equal(GuitarControls.Green, test.Seen);
            test.UseGuitar(2, "Second", "B", 3);
            Press(test, GuitarControls.Red, now: 3);
            Assert.Equal(GuitarControls.Red, test.Seen);
        }

        Assert.Equal(lines, _log.Count);
    }

    [Fact]
    public void Switching_guitar_cancels_the_finished_countdown()
    {
        var test = StartWithGuitar();
        Press(test, GuitarControls.All, now: 10);
        test.UseGuitar(2, "Second", "B", 11);

        test.Tick(10 + GuitarTest.FinishedSeconds + 5);
        Assert.True(test.Visible);
        Assert.Equal(GuitarControls.All, test.Missing);
    }

    [Fact]
    public void Switching_guitar_clears_what_the_last_one_was_holding()
    {
        var test = StartWithGuitar();
        Press(test, GuitarControls.Green, now: 1);
        test.Add(GuitarCheckTests.Using(GuitarControls.Green), 1);
        Assert.Equal(GuitarControls.Green, test.Reading.Held);

        test.UseGuitar(2, "Second", "B", 2);
        Assert.Equal(GuitarControls.None, test.Reading.Held);
    }

    [Fact]
    public void Trading_strums_on_two_guitars_does_not_keep_the_panel_up()
    {
        var test = StartWithGuitar();
        test.UseGuitar(2, "Second", "B", 10);

        for (var now = 11; now < 10 + GuitarTest.IdleSeconds; now++) test.UseGuitar(now % 2 + 1, "Either", "A", now);
        Assert.True(test.Visible);
        test.Tick(10 + GuitarTest.IdleSeconds);
        Assert.False(test.Visible);
    }

    [Fact]
    public void A_song_starting_hides_the_panel_and_logs_what_was_missing()
    {
        var test = StartWithGuitar();
        Press(test, GuitarControls.All & ~GuitarControls.Whammy, now: 1);

        test.SetInSong(true);
        Assert.False(test.Visible);
        Assert.Single(_log, line => line == "Not seen working yet on First: Whammy.");
    }

    [Fact]
    public void The_key_still_shows_the_panel_during_a_song()
    {
        var test = StartWithGuitar();
        test.SetInSong(true);
        test.Toggle(5);
        test.SetInSong(true);

        Assert.True(test.Visible);
    }

    [Fact]
    public void A_first_guitar_during_a_song_does_not_show_the_panel()
    {
        var test = new GuitarTest(showOnStart: true, now: 0, _log.Add);
        test.SetInSong(true);
        test.UseGuitar(1, "First", "A", 5);

        Assert.False(test.Visible);
    }

    [Fact]
    public void Hiding_with_the_key_logs_what_was_missing_and_showing_does_not()
    {
        var test = StartWithGuitar();
        Press(test, GuitarControls.All & ~GuitarControls.Tilt, now: 1);
        test.Toggle(2);
        test.Toggle(3);

        Assert.Single(_log, line => line == "Not seen working yet on First: Tilt.");
    }

    [Fact]
    public void Showing_the_panel_again_does_not_show_an_old_reading()
    {
        var test = StartWithGuitar();
        test.Add(GuitarCheckTests.Using(GuitarControls.Green), 1);
        test.Toggle(2);
        test.Toggle(3);

        Assert.Equal(GuitarControls.None, test.Reading.Held);
    }

    [Fact]
    public void Nothing_is_logged_as_missing_without_a_guitar_or_once_everything_works()
    {
        var none = new GuitarTest(showOnStart: true, now: 0, _log.Add);
        none.LogMissing();
        var finished = StartWithGuitar();
        Press(finished, GuitarControls.All, now: 1);
        finished.LogMissing();

        Assert.DoesNotContain(_log, line => line.StartsWith("Not seen"));
    }

    [Fact]
    public void Unplugging_is_logged_once_and_a_guitar_that_reconnects_starts_again()
    {
        var test = StartWithGuitar();
        Press(test, GuitarControls.Green, now: 1);
        test.Add(GuitarCheckTests.Using(GuitarControls.Green), 1);
        test.NoGuitar();
        test.NoGuitar();

        Assert.Null(test.GuitarId);
        Assert.Equal(GuitarControls.None, test.Reading.Held);
        Assert.Equal(GuitarControls.None, test.Seen);
        Assert.Single(_log, line => line == "Guitar disconnected: First.");
        Assert.Single(_log, line => line.StartsWith("Not seen working yet on First: Red, "));

        test.UseGuitar(2, "First", "A", 5); // Unity gives a reconnected guitar a new id
        Assert.Equal(GuitarControls.None, test.Seen);
        Assert.Equal(GuitarControls.All, test.Missing);
    }

    [Fact]
    public void A_guitar_switched_on_after_the_panel_timed_out_brings_it_back()
    {
        var test = new GuitarTest(showOnStart: true, now: 0, _log.Add);
        test.Tick(GuitarTest.IdleSeconds);
        Assert.False(test.Visible);

        test.UseGuitar(1, "First", "A", 90);
        Assert.True(test.Visible);
    }

    [Fact]
    public void A_later_guitar_does_not_bring_the_panel_back()
    {
        var test = StartWithGuitar();
        test.Tick(GuitarTest.IdleSeconds);

        test.UseGuitar(2, "Second", "B", 200);
        Assert.False(test.Visible);
    }

    [Theory]
    [InlineData(true, true)]   // hidden with the key
    [InlineData(false, false)] // switched off in the settings
    public void The_first_guitar_does_not_override_the_player(bool showOnStart, bool pressKey)
    {
        var test = new GuitarTest(showOnStart, now: 0, _log.Add);
        if (pressKey) test.Toggle(1);

        test.UseGuitar(1, "First", "A", 2);
        Assert.False(test.Visible);
    }

    [Fact]
    public void The_key_brings_a_finished_panel_back_for_a_full_countdown()
    {
        var test = StartWithGuitar();
        Press(test, GuitarControls.All, now: 1);
        test.Tick(100);
        test.Toggle(200);

        test.Tick(200 + GuitarTest.IdleSeconds - 0.1);
        Assert.True(test.Visible);
        Assert.Equal(GuitarControls.None, test.Missing);
    }

    [Fact]
    public void The_panel_says_it_hides_soon_only_when_it_does()
    {
        var test = StartWithGuitar();
        test.Tick(1);
        Assert.False(test.HidesSoon);
        test.Tick(GuitarTest.IdleSeconds - 1);
        Assert.True(test.HidesSoon);

        Press(test, GuitarControls.All, now: 59);
        test.Tick(59);
        Assert.True(test.HidesSoon);

        test.Tick(100);
        test.Toggle(200); // a finished test, opened again to look at
        test.Tick(200);
        Assert.True(test.Visible);
        Assert.False(test.HidesSoon);
    }

    private GuitarTest StartWithGuitar()
    {
        var test = new GuitarTest(showOnStart: true, now: 0, _log.Add);
        test.UseGuitar(1, "First", "A", 0);
        return test;
    }

    private static void Press(GuitarTest test, GuitarControls controls, double now)
    {
        test.Add(GuitarCheckTests.Using(GuitarControls.None), now);
        test.Add(GuitarCheckTests.Using(controls), now);
        test.Add(GuitarCheckTests.Using(GuitarControls.None), now);
    }
}
