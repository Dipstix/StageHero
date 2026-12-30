namespace StageHero.Songs;

/// <summary>The difficulties a career can be played on.</summary>
public enum Level { Easy, Medium, Hard, Expert }

/// <summary>
/// One song, with the game's own rating of its lead guitar part at each difficulty. Higher is harder, and null means
/// there is no guitar part to play at that difficulty.
/// </summary>
public sealed record Song(string Id, string Title, string Artist, double Seconds, float? Easy, float? Medium, float? Hard, float? Expert)
{
    /// <summary>What the Ids of the songs that Stage Hero adds to the game start with.</summary>
    public const string OurPrefix = "stagehero_";

    /// <summary>The song is not the game's own but was added by Stage Hero or another mod. The song loaders for Stage Tour give their songs an Id that starts with "custom_".</summary>
    public static bool IsCustom(string id) => id.StartsWith("custom_", StringComparison.Ordinal) || id.StartsWith(OurPrefix, StringComparison.Ordinal);

    /// <summary>Stage Hero added it to the game. These never count in Stage Tour.</summary>
    public bool IsOurs => Id.StartsWith(OurPrefix, StringComparison.Ordinal);

    public float? Rating(Level level) => level switch
    {
        Level.Easy => Easy,
        Level.Medium => Medium,
        Level.Hard => Hard,
        Level.Expert => Expert,
        _ => throw new ArgumentOutOfRangeException(nameof(level)),
    };
}
