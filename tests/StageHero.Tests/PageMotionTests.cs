using StageHero.Backdrops;
using StageHero.Play;
using Xunit;

namespace StageHero.Tests;

public class PageMotionTests
{
    private const string Amp = "amp", Curtain = "curtain";

    private readonly PageMotion _motion = new();
    private double _now = 100;

    [Fact]
    public void A_page_shows_its_painting_alone_and_then_its_lists()
    {
        Run(0.3, isSeen: false);
        Assert.Equal((0f, 1f), (_motion.Strength, _motion.Away));
        Run(0.6);
        Assert.Equal(0f, _motion.Strength);
        Run(0.4);
        Assert.InRange(_motion.Strength, 0.1f, 0.99f);
        Run(0.3);
        Assert.Equal((1f, 0f), (_motion.Strength, _motion.Away));
    }

    [Fact]
    public void A_painting_that_takes_long_does_not_hold_up_the_page()
    {
        Run(PageMotion.LongestWait + PageMotion.GlideSeconds + 0.1, isSeen: false);
        Assert.Equal(1f, _motion.Strength);
    }

    [Fact]
    public void Nothing_is_missed_while_the_game_hangs()
    {
        Run(0.05, isSeen: false);
        _now += 5;
        Run(0.1);
        Assert.Equal(0f, _motion.Strength);
        Run(PageMotion.AloneSeconds + PageMotion.GlideSeconds);
        Assert.Equal(1f, _motion.Strength);
    }

    [Fact]
    public void A_button_brings_the_lists_at_once()
    {
        Run(0.1);
        _motion.Touch();
        Run(0.15);
        Assert.Equal((1f, 0f), (_motion.Strength, _motion.Away));
    }

    [Fact]
    public void The_button_that_opened_the_page_does_not_hurry_it_while_it_is_held()
    {
        Run(0.1);
        _motion.Touch(isPress: false);
        Run(0.4);
        Assert.Equal(0f, _motion.Strength);
        Run(PageMotion.IdleSeconds + 3);
        _motion.Touch(isPress: false); // but it is somebody
        Run(0.15);
        Assert.Equal(1f, _motion.Strength);
    }

    [Fact]
    public void Another_page_with_the_same_painting_does_not_wait()
    {
        Run(3, ModPage.Start, Curtain);
        Run(PageMotion.GlideSeconds + 0.05, ModPage.Setlists, Curtain);
        Assert.Equal(1f, _motion.Strength);
        Run(0.3);
        Assert.Equal(0f, _motion.Strength);
    }

    [Fact]
    public void The_lists_step_back_when_nobody_plays_and_return_at_once()
    {
        Run(PageMotion.IdleSeconds - 0.5);
        Assert.Equal(1f, _motion.Strength);
        Run(3);
        Assert.Equal(PageMotion.FaintStrength, _motion.Strength, 3);
        Assert.Equal(0f, _motion.Away); // they stay in their place
        Run(60);
        Assert.Equal(PageMotion.FaintStrength, _motion.Strength, 3);
        _motion.Touch();
        Run(0.15);
        Assert.Equal(1f, _motion.Strength);
        Run(PageMotion.IdleSeconds - 1);
        Assert.Equal(1f, _motion.Strength);
    }

    [Fact]
    public void They_stay_while_there_is_something_to_read()
    {
        Run(30, mayRest: false);
        Assert.Equal(1f, _motion.Strength);
        Run(5);
        Assert.Equal(1f, _motion.Strength);
        Run(10);
        Assert.Equal(PageMotion.FaintStrength, _motion.Strength, 3);
    }

    [Fact]
    public void Without_a_painting_a_page_is_simply_there()
    {
        Run(0.02, painting: null);
        Assert.Equal((1f, 0f), (_motion.Strength, _motion.Away));
        Run(60, painting: null);
        Assert.Equal(1f, _motion.Strength);
        _motion.Update(null, null, false, true, _now);
        Assert.Equal(1f, _motion.Strength);
        Run(0.1);
        Assert.Equal(0f, _motion.Strength); // the page is opened again, now with one
    }

    private void Run(double seconds, ModPage page = ModPage.Campaign, string? painting = Amp, bool isSeen = true, bool mayRest = true)
    {
        for (var i = 0; i < Math.Round(seconds * 100); i++) _motion.Update(page, painting, isSeen, mayRest, _now += 0.01);
    }
}
