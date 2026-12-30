using System.Globalization;

namespace StageHero.Shop;

/// <summary>What the crowd pays for career songs. This has nothing to do with the cash of the band in the story.</summary>
public static class Tips
{
    /// <summary>For each star that a song did not have yet on that difficulty.</summary>
    public const int PerStar = 10;

    /// <summary>For each boss, the first time that they are beaten on any difficulty.</summary>
    public const int PerBoss = 100;

    /// <summary>What that was at first. Who was paid this gets the rest later, as a gift.</summary>
    public const int PerBossAtFirst = 50;

    /// <summary>For each request of the crowd that the player has played.</summary>
    public const int PerRequest = 30;

    private const int MostStars = 5;

    /// <summary>What everything that the player did in one campaign is worth.</summary>
    /// <param name="stars">The most stars of each song, on all difficulties.</param>
    public static int For(IEnumerable<int> stars, int beatenBosses, int perBoss = PerBoss) => stars.Sum(each => Math.Clamp(each, 0, MostStars)) * PerStar + beatenBosses * perBoss;

    /// <summary>Such as "$1,250".</summary>
    public static string Money(int dollars) => string.Format(CultureInfo.InvariantCulture, "${0:N0}", dollars);

    /// <summary>What the player reads on stage after a song, or null if it brought nothing.</summary>
    /// <param name="trophies">The names of the ones that they won.</param>
    /// <param name="isRequest">The crowd had asked for the song.</param>
    public static string? Added(int dollars, IEnumerable<string> trophies, bool isRequest = false)
    {
        var names = trophies.ToList();
        var parts = new List<string>();
        if (dollars > 0) parts.Add($"+{Money(dollars)} in the tip jar");
        if (dollars > 0 && isRequest) parts.Add("Request played!");
        if (names.Count > 0) parts.Add($"New {(names.Count == 1 ? "trophy" : "trophies")}: {string.Join(", ", names)}");
        return parts.Count == 0 ? null : string.Join("  |  ", parts);
    }

    /// <summary>What is in it, for the top of a page.</summary>
    /// <param name="added">How much of that is from the last song.</param>
    public static string InJar(int dollars, int added) => $"Tip jar: {Money(dollars)}{(added > 0 ? $" (+{Money(added)})" : "")}";
}
