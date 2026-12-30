namespace StageHero.Shop;

/// <summary>What the page about a new trophy says. The shop has another line about each of them, which the player reads later.</summary>
public static class TrophyLines
{
    private static readonly Dictionary<string, string> Jokes = new()
    {
        ["keith"] = "Keith won't need them any more. Keith wants to hear the next one.",
        ["kickflip"] = "Kid Kickflip never landed a trick on it. You just did.",
        ["lorraine"] = "It comes with a bar tab. The tab is longer than the guitar.",
        ["foreman"] = "It dug a hole for your career. Now it plays lead.",
        ["choirmaster"] = "Forty-one strings short of a harp. The choir never dared to say it.",
        ["goldie"] = "Insured for more than the van. So is the strap.",
        ["headliner"] = "It gets every channel. You are on all of them.",
        ["protello"] = "Version one. Nobody was brave enough to build version two.",
        ["chopula"] = "Roomy inside. The last owner hardly ever left it.",
        ["fyre"] = "Keep a bucket of water next to the amp. And one next to you.",
    };

    public const string Later = "They were waiting for you all the time. All of them are in the shop.";

    /// <summary>For a boss that this does not know, what the shop says.</summary>
    public static string About(Trophy trophy) => Jokes.GetValueOrDefault(trophy.Boss) ?? trophy.Best.About;

    public static IEnumerable<string> All => Jokes.Values;
}
