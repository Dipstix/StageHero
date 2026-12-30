using StageHero.Looks;
using StageHero.Shop;
using Xunit;

namespace StageHero.Tests;

public class SaleMomentTests
{
    [Fact]
    public void The_stamp_comes_down_and_the_jar_counts_down()
    {
        var sale = new SaleMoment(moves: true);
        Assert.Equal((false, 70), (sale.Has("a", 10), sale.Jar(70, 10)));
        sale.Begin("a", 100, 10);
        Assert.Equal((true, false), (sale.Has("a", 10), sale.Has("b", 10)));
        Assert.Equal((100, 70), (sale.Jar(70, 10), sale.Jar(70, 10 + SaleMoment.Counts)));
        var numbers = Enumerable.Range(0, 20).Select(i => sale.Jar(70, 10 + i * SaleMoment.Counts / 19)).ToList();
        Assert.Equal(numbers.OrderByDescending(number => number), numbers);
        Assert.True(sale.Size(10) > 2);
        Assert.Equal((1f, 1f), (sale.Size(10 + SaleMoment.Falls), sale.Strength(10 + SaleMoment.Falls)));
        Assert.False(sale.Has("a", 10 + SaleMoment.Lasts));
        sale.End();
        Assert.False(sale.Has("a", 10));
    }

    [Fact]
    public void What_it_cost_rises_and_the_jar_gets_larger_while_it_counts()
    {
        var sale = new SaleMoment(moves: true);
        Assert.Equal((null, false, 1f), (sale.Risen(10), sale.IsCounting(10), sale.JarSize(10)));
        sale.Begin("a", 100, 10);
        Assert.Equal((0f, 30, true), (sale.Risen(10), sale.Paid(70), sale.IsCounting(10)));
        Assert.Equal((0.5f, 1.5f), (sale.Risen(10.25), sale.JarSize(10.25)));
        Assert.Equal((null, true), (sale.Risen(10 + SaleMoment.Rises), sale.IsCounting(10 + SaleMoment.Rises)));
        Assert.Equal((false, 1f), (sale.IsCounting(10.01 + SaleMoment.Counts), sale.JarSize(10 + SaleMoment.Lasts)));
        sale.End();
        Assert.Equal((null, false, 1f), (sale.Risen(10.25), sale.IsCounting(10.25), sale.JarSize(10.25)));
    }

    [Fact]
    public void Nothing_moves_for_a_player_who_wants_it_calm()
    {
        var sale = new SaleMoment(moves: false);
        sale.Begin("a", 100, 10);
        Assert.Equal((70, 1f, 1f), (sale.Jar(70, 10), sale.Size(10), sale.Strength(10)));
        Assert.Equal((null, false, 1f), (sale.Risen(10.25), sale.IsCounting(10.25), sale.JarSize(10.25)));
    }

    /// <summary>What the player has just bought is there at its best at once.</summary>
    [Theory]
    [InlineData(LookKind.Lane)]
    [InlineData(LookKind.Notes)]
    [InlineData(LookKind.Power)]
    public void The_window_begins_in_Stage_Power_after_a_sale(LookKind kind)
    {
        var song = new ShopSong(pulses: true);
        song.Begin(kind);
        Assert.Equal(kind == LookKind.Lane, song.IsPowerOn); // a lane always begins like that
        song.Begin(kind, isForPower: true);
        Assert.True(song.IsPowerOn);
        for (var i = 0; i < 60; i++) song.Move(1 / 30.0);
        Assert.True(song.IsPowerOn);
    }
}
