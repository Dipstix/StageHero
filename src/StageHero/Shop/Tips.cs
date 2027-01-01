using System.Globalization;
using StageHero.Careers;

namespace StageHero.Shop;

/// <summary>What the crowd pays for career songs. This has nothing to do with the cash of the band in the story.</summary>
/// <remarks>
/// All money here and in the player's file counts in hundreds of dollars, so that what a file from before the large amounts has is still right.
/// What a song pays only depends on what is saved about it, so it can be counted again at any time. No amount is ever below what it was
/// in an older version, or a player would get nothing for their next stars.
/// </remarks>
public static class Tips
{
    /// <summary>The number for the pay of this version, for the player's file. It was what a boss paid until there was more to it: 50, and then 100.</summary>
    public const int Rates = 101;

    /// <summary>For the first win against the first boss, on any difficulty. The last one pays two and a half times as much.</summary>
    public const int PerBoss = 100;

    /// <summary>For a request in the first stage that any pass will do for.</summary>
    public const int PerRequest = 30;

    private const int HundredDollars = 100;
    private const int MostStars = 5;

    /// <summary>For each star in the first stage. The last two are the hard ones.</summary>
    private static readonly int[] PerStar = { 10, 10, 10, 12, 14 };

    // What every star, and every boss before and after the first change, paid in older versions.
    private const int PerStarBefore = 10, PerBossAtFirst = 50, PerBossBefore = 100;

    /// <summary>What a song has paid with this many stars. The places get bigger, so the last stage pays half as much again as the first. And no two crowds are alike: some songs bring up to a fifth more.</summary>
    /// <param name="stages">How many the career has.</param>
    public static int ForSong(PaidSong song, int stages)
    {
        var good = song.Kind switch { SlotKind.Encore => 1.25, SlotKind.Secret => 1.1, _ => 1 };
        var crowd = PlaceOf(song.Stage, stages) * (1 + LuckOf(song.Id) / 100.0) * good;
        return (int)Math.Round(PerStar.Take(Math.Clamp(song.Stars, 0, MostStars)).Sum() * crowd);
    }

    /// <param name="stage">The one of the boss, from 1.</param>
    public static int ForBoss(int stage, int stages) => (int)Math.Round(PerBoss * (1 + 1.5 * Math.Pow(PartOf(stage, stages), 1.5)) / 10) * 10;

    /// <param name="stars">How many they ask for, or 0 for any pass.</param>
    public static int ForRequest(int stage, int stages, int stars) => (int)Math.Round((PerRequest + 3 * stars) * PlaceOf(stage, stages));

    /// <summary>What it was all worth in an older version.</summary>
    /// <param name="rates">The number that the player's file has for it, or 0 if it has none.</param>
    public static int Before(IEnumerable<PaidSong> songs, int beatenBosses, int rates) =>
        songs.Sum(song => Math.Clamp(song.Stars, 0, MostStars)) * PerStarBefore + beatenBosses * (rates < PerBossBefore ? PerBossAtFirst : PerBossBefore);

    /// <summary>Such as "$12,500".</summary>
    /// <param name="hundreds">In hundreds of dollars, like all money here.</param>
    public static string Money(int hundreds) => string.Format(CultureInfo.InvariantCulture, "${0:N0}", (long)hundreds * HundredDollars);

    /// <summary>How much more a bigger place pays: from 1 for the first stage to 1.5 for the last.</summary>
    private static double PlaceOf(int stage, int stages) => 1 + PartOf(stage, stages) / 2;

    /// <summary>From 0 for the first stage to 1 for the last.</summary>
    private static double PartOf(int stage, int stages) => stages < 2 ? 0 : Math.Clamp((stage - 1.0) / (stages - 1), 0, 1);

    /// <summary>From 0 to 20, and always the same for a song. The hash of .NET is another one each time the game starts.</summary>
    private static int LuckOf(string song) => (int)(song.Aggregate(2166136261u, (hash, letter) => unchecked((hash ^ letter) * 16777619u)) % 21);

    /// <summary>What the player reads on stage after a song, or null if it brought nothing.</summary>
    /// <param name="trophies">The names of the ones that they won.</param>
    /// <param name="isRequest">The crowd had asked for the song.</param>
    public static string? Added(int money, IEnumerable<string> trophies, bool isRequest = false)
    {
        var names = trophies.ToList();
        var parts = new List<string>();
        if (money > 0) parts.Add($"+{Money(money)} in the tip jar");
        if (money > 0 && isRequest) parts.Add("Request played!");
        if (names.Count > 0) parts.Add($"New {(names.Count == 1 ? "trophy" : "trophies")}: {string.Join(", ", names)}");
        return parts.Count == 0 ? null : string.Join("  |  ", parts);
    }

    /// <summary>What is in it, for the top of a page.</summary>
    /// <param name="added">How much of that is from the last song.</param>
    public static string InJar(int money, int added) => $"Tip jar: {Money(money)}{(added > 0 ? $" (+{Money(added)})" : "")}";
}
