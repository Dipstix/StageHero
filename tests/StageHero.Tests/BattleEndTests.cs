using StageHero.Play;
using Xunit;

namespace StageHero.Tests;

public sealed class BattleEndTests
{
    private const double Frame = 1 / 60.0;

    /// <summary>All steps of the first five seconds.</summary>
    private static IEnumerable<BattleStep> Steps(BattleEnd end, DuelResult result) =>
        Enumerable.Range(0, 300).Select(_ => end.Next(result, Frame)).Where(step => step != BattleStep.None);

    /// <summary>Seconds until a step comes.</summary>
    private static double Until(BattleEnd end, DuelResult result, BattleStep step)
    {
        for (var frame = 1; frame < 300; frame++)
        {
            Assert.True(end.HoldsTheSong, "The song could end too early.");
            if (end.Next(result, Frame) == step) return frame * Frame;
        }

        return double.NaN;
    }

    [Fact]
    public void After_a_loss_the_song_waits_until_the_fail_menu_is_there()
    {
        var end = new BattleEnd(hasLastPart: false);
        Assert.InRange(Until(end, DuelResult.Lost, BattleStep.Fail), 1.5, 1.6);
        Assert.True(end.HoldsTheSong);
        end.Next(DuelResult.Lost, 0.5);
        for (var i = 0; i < 300; i++) end.Next(DuelResult.Lost, 0); // in the menu
        Assert.True(end.HoldsTheSong);
        end.Next(DuelResult.Lost, 0.6);
        Assert.False(end.HoldsTheSong); // the player plays on
    }

    [Fact]
    public void The_player_can_quit_in_the_fail_menu()
    {
        var end = new BattleEnd(hasLastPart: false);
        Until(end, DuelResult.Lost, BattleStep.Fail);
        end.Next(DuelResult.Lost, 0);
        end.GiveUp();
        Assert.False(end.HoldsTheSong);
        Assert.Equal(BattleStep.None, end.Next(DuelResult.Lost, 0));
        Assert.False(end.HoldsTheSong);
        Assert.True(end.IsLost);
    }

    [Theory]
    [InlineData(false, BattleStep.EndSong)]
    [InlineData(true, BattleStep.PlayLastPart)]
    public void After_a_win_the_song_waits_until_that_was_seen(bool hasLastPart, BattleStep step)
    {
        var end = new BattleEnd(hasLastPart);
        Assert.InRange(Until(end, DuelResult.Won, step), 0.8, 0.9);
        Assert.False(end.HoldsTheSong);
    }

    [Fact]
    public void Nothing_goes_on_in_a_pause()
    {
        var end = new BattleEnd(hasLastPart: false);
        end.Next(DuelResult.Lost, Frame);
        for (var i = 0; i < 300; i++) Assert.Equal(BattleStep.None, end.Next(DuelResult.Lost, 0));
        Assert.True(end.HoldsTheSong);
    }

    [Fact]
    public void Nothing_happens_during_the_battle()
    {
        var end = new BattleEnd(hasLastPart: true);
        Assert.Empty(Steps(end, DuelResult.None));
        Assert.False(end.IsLost);
        Assert.True(end.HoldsTheSong);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void A_loss_counts_at_once_and_the_fail_menu_comes_when_it_was_seen(bool hasLastPart)
    {
        var end = new BattleEnd(hasLastPart);
        Assert.Equal(BattleStep.CountLoss, end.Next(DuelResult.Lost, Frame));
        Assert.True(end.IsLost);
        Assert.Equal(new[] { BattleStep.Fail }, Steps(end, DuelResult.Lost));
        Assert.True(end.IsLost);
    }

    [Fact]
    public void A_win_ends_the_song() => Assert.Equal(new[] { BattleStep.EndSong }, Steps(new BattleEnd(hasLastPart: false), DuelResult.Won));

    [Fact]
    public void A_win_with_a_last_part_counts_before_the_player_can_quit()
    {
        var end = new BattleEnd(hasLastPart: true);
        Assert.Equal(new[] { BattleStep.CountWin, BattleStep.PlayLastPart }, Steps(end, DuelResult.Won));
        Assert.False(end.IsLost);
    }

    [Fact]
    public void A_very_slow_frame_skips_no_step()
    {
        var end = new BattleEnd(hasLastPart: true);
        Assert.Equal(new[] { BattleStep.CountWin, BattleStep.PlayLastPart, BattleStep.None }, new[] { end.Next(DuelResult.Won, 10), end.Next(DuelResult.Won, 10), end.Next(DuelResult.Won, 10) });
    }
}
