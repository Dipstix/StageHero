using StageHero.Careers;
using Xunit;

namespace StageHero.Tests;

public class PlayedPartTests
{
    private static readonly PlayedPart Player = new(IsLeadGuitar: true, IsAtChosenLevel: true);
    private static readonly PlayedPart Boss = new(IsLeadGuitar: true, IsAtChosenLevel: true, IsBoss: true);

    [Fact]
    public void A_song_is_for_one_player_on_lead_guitar_at_the_chosen_difficulty()
    {
        Assert.True(IsAsChosen(withBoss: false, Player));
        Assert.False(IsAsChosen(withBoss: false));
        Assert.False(IsAsChosen(withBoss: false, Player with { IsLeadGuitar = false }));
        Assert.False(IsAsChosen(withBoss: false, Player with { IsAtChosenLevel = false }));
        Assert.False(IsAsChosen(withBoss: false, Player, Boss)); // a second player who is not our boss
    }

    [Fact]
    public void A_battle_is_with_the_boss_and_nobody_else()
    {
        Assert.True(IsAsChosen(withBoss: true, Player, Boss));
        Assert.True(IsAsChosen(withBoss: true, Boss, Player));
        Assert.False(IsAsChosen(withBoss: true, Player));
        Assert.False(IsAsChosen(withBoss: true, Player, Player));
        Assert.False(IsAsChosen(withBoss: true, Player, Boss, Boss));
        Assert.False(IsAsChosen(withBoss: true, Player with { IsAtChosenLevel = false }, Boss));
    }

    [Fact]
    public void Who_won_the_battle_decides_and_gives_the_stars()
    {
        var end = new SongEnd(Failed: false, Practice: false, Bot: false, AsChosen: true, SpeedPercentage: 100, Stars: 1);

        Assert.Equal(end with { Stars = 4 }, end.AfterBattle(isWon: true, stars: 4));
        Assert.True(PassCheck.OnlyFailed(end.AfterBattle(isWon: false, stars: 0)));
        Assert.True((end with { Failed = true }).AfterBattle(isWon: true, stars: 4).Failed); // they lost before, and carried on
    }

    private static bool IsAsChosen(bool withBoss, params PlayedPart[] parts) => PassCheck.IsAsChosen(parts, withBoss);
}

public class PlayedSongTests
{
    private static readonly PlayedPart Player = new(IsLeadGuitar: true, IsAtChosenLevel: true), Boss = new(IsLeadGuitar: true, IsAtChosenLevel: true, IsBoss: true);
    private static readonly PlayedSong Good = new(new[] { Player }, HasFailed: false, HasFailedBefore: false, IsPractice: false, IsByBot: false, SpeedPercentage: 100, Stars: 3);
    private static readonly PlayedSong Battle = Good with { Parts = new[] { Player, Boss }, WithBoss = true, Battle = (IsWon: true, Stars: 5) };

    [Fact]
    public void A_song_that_went_well_counts()
    {
        var end = Good.ToEnd(() => true);

        Assert.Null(PassCheck.FindProblem(end));
        Assert.Equal(3, end.Stars);
    }

    [Fact]
    public void Failing_counts_whenever_it_happened()
    {
        Assert.True(PassCheck.OnlyFailed((Good with { HasFailed = true }).ToEnd(() => true)));
        Assert.True(PassCheck.OnlyFailed((Good with { HasFailedBefore = true }).ToEnd(() => true))); // and carried on
        Assert.True(PassCheck.OnlyFailed((Battle with { HasLostBattle = true }).ToEnd(() => true)));
    }

    [Fact]
    public void Practice_a_bot_and_a_slower_song_do_not_count()
    {
        Assert.Contains("Practice", ProblemOf(Good with { IsPractice = true }));
        Assert.Contains("a bot", ProblemOf(Good with { IsByBot = true }));
        Assert.Contains("full speed", ProblemOf(Good with { SpeedPercentage = 90 }));

        static string? ProblemOf(PlayedSong song) => PassCheck.FindProblem(song.ToEnd(() => true));
    }

    [Fact]
    public void The_notes_of_a_boss_have_to_be_played()
    {
        Assert.False(Good.ToEnd(() => false).AsChosen);
        Assert.False((Good with { Parts = new[] { Player, Player } }).ToEnd(() => throw new InvalidOperationException("There is not one player to ask about.")).AsChosen);
    }

    [Theory]
    [InlineData(100, 0, 0, true, false, true)]
    [InlineData(100, 0, 1, true, false, true)] // a strum before the first note
    [InlineData(99, 1, 0, false, false, false)]
    [InlineData(100, 0, 1, false, false, false)]
    [InlineData(40, 0, 0, true, true, false)] // a battle that was won early
    [InlineData(0, 0, 0, true, false, false)] // nothing was played
    [InlineData(0, 0, 0, false, false, false)] // it could not be read
    public void A_full_combo_is_one_streak_through_the_whole_song(int hit, int missed, int overstrums, bool isOneStreak, bool hasNotesLeft, bool expected) =>
        Assert.Equal(expected, new SongNumbers(9000, 100, hit, missed, overstrums, 0, false) { HasNotesLeft = hasNotesLeft, IsOneStreak = isOneStreak }.IsFullCombo);

    [Fact]
    public void A_battle_has_its_own_stars_and_has_to_be_won()
    {
        Assert.Equal(5, Battle.ToEnd(() => true).Stars);
        Assert.Null(PassCheck.FindProblem(Battle.ToEnd(() => true)));
        Assert.True(PassCheck.OnlyFailed((Battle with { Battle = (IsWon: false, Stars: 0) }).ToEnd(() => true)));
    }
}
