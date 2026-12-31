using StageHero.Careers;
using StageHero.Play;
using Xunit;

namespace StageHero.Tests;

public class CheatTests
{
    private static readonly SongEnd Passed = new(Failed: false, Practice: false, Bot: false, AsChosen: true, SpeedPercentage: 100, Stars: 5);

    [Fact]
    public void Without_cheats_nothing_changes()
    {
        Assert.Equal((1, 1, false), (Cheats.None.Speed, Cheats.None.HitWindow, Cheats.None.HelpsPlayer));
        Assert.Null(Cheats.Warning(noFail: false, Cheats.None));
    }

    [Theory]
    [InlineData(-3, 1)]
    [InlineData(1, 1.2)]
    [InlineData(5, 2)]
    [InlineData(99, 2)] // somebody has changed the settings file
    public void Hyperspeed_goes_up_to_twice_as_fast(int step, double speed) => Assert.Equal(speed, new Cheats(Hyperspeed: step).Speed, 6);

    [Fact]
    public void Only_a_cheat_that_makes_a_song_easier_helps()
    {
        Assert.True(new Cheats(IsEasy: true) is { HelpsPlayer: true, HitWindow: > 1 });
        Assert.True(new Cheats(IsPrecise: true, IsEasy: true) is { HelpsPlayer: false, HitWindow: < 1 }); // the harder one wins
        Assert.False(new Cheats(Hyperspeed: 5, IsPrecise: true, HidesNotes: true, HidesGuitar: true).HelpsPlayer);
    }

    [Fact]
    public void A_song_with_help_does_not_count_and_the_player_hears_why()
    {
        Assert.Null(PassCheck.FindProblem(Passed));
        Assert.Contains("Easy Expert", PassCheck.FindProblem(Passed with { HadHelp = true }));
        Assert.False(PassCheck.OnlyFailed(Passed with { HadHelp = true, Failed = true })); // so a boss does not remember it as a loss
    }

    [Fact]
    public void No_Fail_only_matters_when_the_crowd_has_given_up()
    {
        Assert.Null(PassCheck.FindProblem(Passed with { HadNoFail = true }));
        Assert.Contains("No Fail", PassCheck.FindProblem(Passed with { HadNoFail = true, Failed = true }));
        Assert.DoesNotContain("No Fail", PassCheck.FindProblem(Passed with { Failed = true }));
        Assert.True(PassCheck.OnlyFailed(Passed with { HadNoFail = true, Failed = true }));
    }

    [Fact]
    public void What_the_game_says_reaches_the_check()
    {
        var song = new PlayedSong(new[] { new PlayedPart(true, true) }, HasFailed: false, HasFailedBefore: true, IsPractice: false, IsByBot: false, SpeedPercentage: 100, Stars: 3) { HadNoFail = true, HadHelp = true };
        Assert.True(song.ToEnd(() => true) is { HadNoFail: true, HadHelp: true, Failed: true });
    }

    [Fact]
    public void The_player_is_warned_about_each_cheat_that_keeps_songs_from_counting()
    {
        var easy = new Cheats(IsEasy: true);
        var warnings = new[] { Cheats.Warning(true, Cheats.None), Cheats.Warning(false, easy), Cheats.Warning(true, easy) };
        Assert.Equal(3, warnings.Distinct().Count());
        Assert.All(warnings, warning => Assert.Contains("in Options, under Cheats", warning, StringComparison.OrdinalIgnoreCase));
        Assert.All(warnings, warning => Assert.InRange(warning!.Length, 1, 115)); // the line has room for no more
        Assert.Null(Cheats.Warning(false, new Cheats(Hyperspeed: 5, IsPrecise: true)));
    }

    [Fact]
    public void A_press_right_after_the_fail_menu_comes_up_is_a_stray_one()
    {
        Assert.True(StrayPress.IsOne(0) && StrayPress.IsOne(1));
        Assert.False(StrayPress.IsOne(StrayPress.Seconds));
        Assert.False(StrayPress.IsOne(60));
    }
}
