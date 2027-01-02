using System.Globalization;
using StageHero.Careers;

namespace StageHero.Shop;

/// <summary>What the crowd pays for career songs. This has nothing to do with the cash of the band in the story.</summary>
/// <remarks>
/// All money here and in the player's file counts in hundreds of dollars, so that what a file from before the large amounts has is still right.
/// What a song pays only depends on what is saved about it, so it can be counted again at any time. Where an older version paid more,
/// the player keeps the difference (see <see cref="ShopBook.Earn"/>), or they would get nothing for their next stars.
/// </remarks>
public static class Tips
{
    /// <summary>The number for the pay of this version, for the player's file. It was what a boss paid until there was more to it: 50, and then 100.</summary>
    public const int Rates = 102;

    /// <summary>The pay of versions that were only used for tests. What it was is not in here any more.</summary>
    public const int RatesOfTests = 101;

    /// <summary>For the first win against a boss, on any difficulty: the first one, and how much more the last one pays.</summary>
    private const int FirstBoss = 20, MoreForLastBoss = 380;

    /// <summary>For a request in the middle of a career that any pass will do for, and how much more for each star that they ask for.</summary>
    private const int PerRequest = 24, PerWish = 3;

    /// <summary>The least that a request can pay.</summary>
    public const int LeastPerRequest = 3;

    private const int HundredDollars = 100;
    private const int MostStars = 5;

    /// <summary>For each star, before the size of the place. The last two are the hard ones.</summary>
    private static readonly int[] PerStar = { 10, 10, 10, 12, 14 };

    // What every star, and every boss before and after the first change, paid in older versions.
    private const int PerStarBefore = 10, PerBossAtFirst = 50, PerBossBefore = 100;

    /// <summary>What a song has paid with this many stars. It begins with hundreds of dollars in a garage, and the last stage pays many thousands. And no two crowds are alike: some songs bring up to a fifth more.</summary>
    /// <param name="stages">How many the career has.</param>
    public static int ForSong(PaidSong song, int stages)
    {
        var good = song.Kind switch { SlotKind.Encore => 1.25, SlotKind.Secret => 1.1, _ => 1 };
        var crowd = PlaceOf(song.Stage, stages) * (1 + LuckOf(song.Id) / 100.0) * good;
        return (int)Math.Round(PerStar.Take(Math.Clamp(song.Stars, 0, MostStars)).Sum() * crowd);
    }

    /// <param name="stage">The one of the boss, from 1.</param>
    public static int ForBoss(int stage, int stages) => (int)Math.Round((FirstBoss + MoreForLastBoss * Math.Pow(PartOf(stage, stages), 1.7)) / 10) * 10;

    /// <param name="stars">How many they ask for, or 0 for any pass.</param>
    public static int ForRequest(int stage, int stages, int stars) => Math.Max(LeastPerRequest, (int)Math.Round((PerRequest + PerWish * stars) * PlaceOf(stage, stages)));

    /// <summary>What it was all worth in an older version.</summary>
    /// <param name="rates">The number that the player's file has for it, or 0 if it has none.</param>
    public static int Before(IEnumerable<PaidSong> songs, int beatenBosses, int rates) =>
        songs.Sum(song => Math.Clamp(song.Stars, 0, MostStars)) * PerStarBefore + beatenBosses * (rates < PerBossBefore ? PerBossAtFirst : PerBossBefore);

    /// <summary>Such as "$12,500".</summary>
    /// <param name="hundreds">In hundreds of dollars, like all money here.</param>
    public static string Money(int hundreds) => string.Format(CultureInfo.InvariantCulture, "${0:N0}", (long)hundreds * HundredDollars);

    /// <summary>How well a place pays: from 0.15 for the first stage to 2.6 for the last.</summary>
    private static double PlaceOf(int stage, int stages) => 0.15 + 2.45 * Math.Pow(PartOf(stage, stages), 1.3);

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
