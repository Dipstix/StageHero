namespace StageHero.Achievements;

/// <summary>Something that only the end of a song, a battle or a setlist can say, because no file remembers it.</summary>
public enum Feat { NoMiss, NoMissOnExpert, FirstTry, OldRival, Setlist }

/// <summary>Something to go for in Stage Hero. It has nothing to do with the achievements of Stage Tour or Steam.</summary>
/// <param name="Id">Its name in the player's file, which stays as it is.</param>
/// <param name="Group">What kind of thing it is.</param>
/// <param name="About">What to do for it.</param>
/// <param name="Goal">How much of something it takes.</param>
/// <param name="Now">How much of that the player has.</param>
/// <param name="Feat">Or what has to happen once.</param>
public sealed record Achievement(string Id, string Group, string Name, string About, int Goal, Func<PlayerRecord, int> Now, Feat? Feat = null)
{
    /// <summary>Or which song has to be passed or failed once, or null if it is not about that.</summary>
    public Func<SongPlayed, bool>? When { get; init; }

    /// <summary>What the player has, up to the goal.</summary>
    public int Progress(PlayerRecord record) => Math.Clamp(Now(record), 0, Goal);

    public bool IsReached(PlayerRecord record) => Feat is null && When is null && Now(record) >= Goal;
}
