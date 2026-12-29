using StageHero.Play;
using Xunit;

namespace StageHero.Tests;

public class SpotlightTests
{
    private static readonly IntPtr Player = new(1), Rival = new(2);
    private readonly Spotlight _spotlight = new();

    [Fact]
    public void The_player_never_becomes_the_boss()
    {
        _spotlight.Begin("keith", Player);
        Assert.Null(_spotlight.FigureFor(Player));
        Assert.Equal("keith", _spotlight.FigureFor(null));
        Assert.Null(_spotlight.FigureFor(Player));
    }

    [Fact]
    public void Only_the_first_of_the_others_becomes_the_boss()
    {
        _spotlight.Begin("chopula", Player);
        Assert.Equal("chopula", _spotlight.FigureFor(Rival)); // who can come before the player
        Assert.Null(_spotlight.FigureFor(null));

        _spotlight.Begin("chopula", Player); // the song starts again
        Assert.Equal("chopula", _spotlight.FigureFor(Rival));
    }

    [Fact]
    public void Without_a_boss_everyone_stays_who_they_are()
    {
        _spotlight.Begin("keith", Player);
        _spotlight.Begin(null, Player);
        Assert.Null(_spotlight.FigureFor(null));
        Assert.False(_spotlight.TakesNextShot(isBeaten: false));
    }

    [Fact]
    public void Two_out_of_three_shots_are_of_the_boss_until_they_are_beaten()
    {
        _spotlight.Begin("fyre", Player);
        Assert.False(_spotlight.TakesNextShot(isBeaten: false)); // nobody is there yet
        _spotlight.FigureFor(Rival);
        Assert.Equal(new[] { true, true, false, true, true, false }, Enumerable.Range(0, 6).Select(_ => _spotlight.TakesNextShot(isBeaten: false)));
        Assert.All(Enumerable.Range(0, 4), _ => Assert.True(_spotlight.TakesNextShot(isBeaten: false, isClimax: true)));
        Assert.Equal(new[] { false, false }, Enumerable.Range(0, 2).Select(_ => _spotlight.TakesNextShot(isBeaten: true)));
    }

    [Theory]
    [InlineData(0, 1)]
    [InlineData(0.49, 1)]
    [InlineData(0.5, 2)]
    [InlineData(1, 2)]
    public void A_shot_of_the_other_guitarist_becomes_one_of_the_boss_but_not_the_one_that_is_on(double chance, int expected) =>
        Assert.Equal(expected, Spotlight.Instead(new IntPtr[] { new(7), new(8), new(9) }, new IntPtr(7), chance));

    [Fact]
    public void The_shot_of_the_boss_stays_on_if_they_have_no_other()
    {
        Assert.Equal(0, Spotlight.Instead(new IntPtr[] { new(7) }, new IntPtr(7), 0.5));
        Assert.Null(Spotlight.Instead(Array.Empty<IntPtr>(), new IntPtr(7), 0.5));
    }
}
