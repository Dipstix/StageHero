using StageHero.Play;
using Xunit;

namespace StageHero.Tests;

public class DefeatTests
{
    private const double Length = 10;

    [Fact]
    public void A_beaten_boss_falls_by_themselves_and_then_stays_down()
    {
        Assert.Null(Defeat.PartAt(0, Length));
        Assert.Null(Defeat.PartAt(3.6, Length));
        for (var time = 3.8; time < 300; time += 0.1) Assert.InRange(Defeat.PartAt(time, Length)!.Value, 0.42f, 0.48f); // where they kneel with their face up
    }

    [Fact]
    public void They_never_jump()
    {
        double Where(double time) => Defeat.PartAt(time, Length) ?? Defeat.From + time / Length;
        for (var time = 0.0; time < 60; time += 0.02) Assert.InRange(Math.Abs(Where(time + 0.02) - Where(time)), 0, 0.0025);
    }
}
