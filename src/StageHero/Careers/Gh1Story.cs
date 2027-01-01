namespace StageHero.Careers;

using StageHero.Songs; // in here because the game has a namespace called Song, which would win over ours

/// <summary>The tiers of the first Guitar Hero. The names and the order are the game's, and what is said about them is ours. It has no encores and no bosses.</summary>
public static class Gh1Story
{
    public static readonly IReadOnlyList<StageStory> Tiers = new[]
    {
        Tier("Opening Licks", "Somebody's basement. Mind the washing machine.", venue: 1),
        Tier("Axe-Grinders", "A small bar, and a sound engineer who has seen it all.", venue: 3),
        Tier("Thrash and Burn", "The first night that people came just for you.", venue: 2),
        Tier("Return of the Shred", "A real theatre. It even has a dressing room.", venue: 5),
        Tier("Fret-Burners", "They have stopped asking who you are.", venue: 6),
        Tier("Face-Melters", "The biggest night of your life. Play like it.", venue: 7),
    };

    /// <summary>On the harder levels all five songs, as in the original. It says that the lower ones take three or four.</summary>
    /// <param name="songs">How many the tier has. The second game can have only four, and then that is all of them.</param>
    public static int SongsToGoOn(Level level, int songs) => level switch { Level.Easy => 3, Level.Medium => 4, _ => 5 };

    private static StageStory Tier(string title, string about, int venue) => new(title, null, about, null, null, "", Venue: venue);
}
