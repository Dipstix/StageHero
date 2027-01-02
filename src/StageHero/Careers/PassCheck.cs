namespace StageHero.Careers;

/// <summary>How the player played a song, in numbers. Only achievements and the sign of a full combo ask for these, so they are all 0 if they could not be read.</summary>
/// <param name="StarPowers">How often they used Star Power.</param>
/// <param name="IsLefty">Lefty Flip was on.</param>
public readonly record struct SongNumbers(int Score, int LongestStreak, int NotesHit, int NotesMissed, int Overstrums, int StarPowers, bool IsLefty)
{
    /// <summary>Every note was hit, and there was no strum too many.</summary>
    public bool IsFlawless => this is { NotesHit: > 0, NotesMissed: 0, Overstrums: 0 };

    /// <summary>A battle can be won before the last note has come.</summary>
    public bool HasNotesLeft { get; init; } = false;

    /// <summary>The game says that all notes so far were one streak. A strum before the first note breaks none.</summary>
    public bool IsOneStreak { get; init; } = false;

    /// <summary>The full combo of the game's own lists, up to the last note of the song.</summary>
    public bool IsFullCombo => IsOneStreak && NotesHit > 0 && !HasNotesLeft;
}

/// <summary>How a song went that was played to its end.</summary>
/// <param name="Failed">The crowd gave up on the player at some point, even if they carried on after that.</param>
/// <param name="AsChosen">It was played by one player, on lead guitar, at the difficulty they chose in the list.</param>
public readonly record struct SongEnd(bool Failed, bool Practice, bool Bot, bool AsChosen, int SpeedPercentage, int Stars)
{
    public SongNumbers Numbers { get; init; } = default;

    /// <summary>A cheat made it easier.</summary>
    public bool HadHelp { get; init; } = false;

    /// <summary>Stage Tour's No Fail was on, so the player saw no fail menu.</summary>
    public bool HadNoFail { get; init; } = false;

    /// <summary>In a guitar battle, winning it is what counts, however the crowd felt. The stars are for how it was won.</summary>
    public SongEnd AfterBattle(bool isWon, int stars) => this with { Failed = Failed || !isWon, Stars = stars };
}

/// <summary>What one player in the results played.</summary>
/// <param name="IsBoss">It is the boss of a battle, who can be on lead guitar too.</param>
public readonly record struct PlayedPart(bool IsLeadGuitar, bool IsAtChosenLevel, bool IsBoss = false);

/// <summary>What the game says about a song after it was played.</summary>
/// <param name="HasFailedBefore">The crowd gave up, and the player carried on.</param>
public sealed record PlayedSong(IReadOnlyList<PlayedPart> Parts, bool HasFailed, bool HasFailedBefore, bool IsPractice, bool IsByBot, int SpeedPercentage, int Stars)
{
    /// <summary>The boss of a battle is there too.</summary>
    public bool WithBoss { get; init; }

    public bool HasLostBattle { get; init; }

    public SongNumbers Numbers { get; init; }

    public bool HadHelp { get; init; }

    public bool HadNoFail { get; init; }

    /// <summary>How the guitar battle went, if there was one.</summary>
    public (bool IsWon, int Stars)? Battle { get; init; }

    /// <param name="hadBossNotes">Says whether the player had the notes a boss had changed. Only asked if one player played as chosen.</param>
    public SongEnd ToEnd(Func<bool> hadBossNotes)
    {
        var asChosen = PassCheck.IsAsChosen(Parts, WithBoss) && hadBossNotes();
        var end = new SongEnd(HasFailed || HasFailedBefore || HasLostBattle, Practice: IsPractice, Bot: IsByBot, asChosen, SpeedPercentage, Stars) { Numbers = Numbers, HadHelp = HadHelp, HadNoFail = HadNoFail };
        return Battle is var (isWon, stars) ? end.AfterBattle(isWon, stars) : end;
    }
}

public static class PassCheck
{
    /// <summary>Why this does not count as passing the song, or null if it does.</summary>
    /// <param name="end">How the song went, or null if that could not be read.</param>
    public static string? FindProblem(SongEnd? end) => end switch
    {
        null => "Stage Hero could not read how that song went, so it does not count. See BepInEx\\LogOutput.log.",
        { Practice: true } => "Practice does not count towards your career.",
        { Bot: true } => "Not passed: a bot played this song.",
        { AsChosen: false } => "Not passed: it has to be one player on lead guitar, at the difficulty you chose.",
        { SpeedPercentage: < 100 } => "Not passed: the song has to be at full speed.",
        { HadHelp: true } => "Not passed: Easy Expert was on. You can turn it off in Options, under Cheats.",
        { Failed: true, HadNoFail: true } => "Not passed: the crowd gave up, and No Fail played on. You can turn it off in Options, under Cheats.",
        { Failed: true } => "Not passed: you failed during the song.",
        _ => null,
    };

    /// <summary>
    /// A second player can join in practice, and another device can take over from a guitar that drops out. With two players
    /// the game only counts a song as failed if both failed.
    /// </summary>
    /// <param name="withBoss">The boss of a battle has to be there too, and nobody else.</param>
    public static bool IsAsChosen(IReadOnlyList<PlayedPart> parts, bool withBoss) =>
        parts.Count(part => part.IsBoss) == (withBoss ? 1 : 0) && parts.Count(part => !part.IsBoss) == 1 && parts.Any(part => part is { IsBoss: false, IsLeadGuitar: true, IsAtChosenLevel: true });

    /// <summary>The player failed, and nothing else was in the way of a pass.</summary>
    public static bool OnlyFailed(SongEnd? end) => end is { Failed: true } played && FindProblem(played with { Failed = false }) is null;
}
