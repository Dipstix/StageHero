using StageHero.Looks;

namespace StageHero.Shop;

/// <summary>Everything in the shop: the looks, and the guitars of the bosses. Anything else would also need its own picture in the shop and its own place in a song.</summary>
public static class ShopCatalogue
{
    /// <summary>The kind that the guitars are.</summary>
    public const string Guitar = "guitar";

    /// <summary>In the order of the page.</summary>
    public static readonly IReadOnlyList<ShopKind> Kinds = new[]
    {
        new ShopKind(IdOf(LookKind.Lane), "Lanes", "Stage Tour's own lane"),
        new ShopKind(IdOf(LookKind.Notes), "Notes", "Stage Tour's own notes"),
        new ShopKind(IdOf(LookKind.Power), "Stage Power", "Stage Tour's own Stage Power"),
        new ShopKind(IdOf(LookKind.Fire), "Fire", "Stage Hero's own fire", "Stage Hero's"),
        new ShopKind(Guitar, "Guitars", "your character's own guitar", "Their own"),
    };

    /// <summary>All of them are trophies, in the order in which the player meets the bosses. The last three are only in the build for the player's own songs.</summary>
    public static IReadOnlyList<ShopItem> Guitars { get; } = new[]
    {
        GuitarOf("keith", "Ear defenders", "They kept the noise out. Now they make it."),
        GuitarOf("kickflip", "Six-string deck", "A skateboard with strings. All four wheels are still on."),
        GuitarOf("lorraine", "Old blue", "It hung behind the bar, and it knows all the sad songs."),
        GuitarOf("foreman", "The shovel", "For anyone who really digs a solo."),
        GuitarOf("choirmaster", "Golden harp", "Made for angels. They never played it this loud."),
        GuitarOf("goldie", "Diamond star", "Every stone is real. So was the bill."),
        GuitarOf("headliner", "Satellite dish", "It still picks something up at night."),
        GuitarOf("protello", "The prototype", "Half guitar, half machine. The manual is lost."),
        GuitarOf("chopula", "The coffin", "Comes with handles. Best played after dark."),
        GuitarOf("fyre", "Hot coals", "Still burning. Read the contract first."),
    };

    /// <summary>The looks that can be shown. For each kind the cheapest is the first, and the trophies are the last.</summary>
    public static IReadOnlyList<ShopItem> Items { get; } = From(LookCatalogue.Ready);

    /// <summary>How many of them cost something. The others are trophies.</summary>
    public static int ForSale { get; } = Items.Count(item => item.Boss is null);

    /// <summary>The Ids of the lanes among them.</summary>
    public static IEnumerable<string> Lanes => Items.Where(item => item.Kind == IdOf(LookKind.Lane)).Select(item => item.Id);

    public static IReadOnlyList<ShopItem> From(IEnumerable<Looks.Look> looks) => looks
        .OrderBy(look => look.TrophyOf is not null).ThenBy(look => look.Price)
        .Select(look => new ShopItem(look.Id, IdOf(look.Kind), look.Name, look.About, look.Price ?? 0, look.TrophyOf, look.Sold)).ToList();

    private static ShopItem GuitarOf(string boss, string name, string about) => new($"{Guitar}.{boss}", Guitar, name, about, 0, boss);

    /// <summary>What the player's file calls a kind.</summary>
    public static string IdOf(LookKind kind) => kind switch { LookKind.Lane => "lane", LookKind.Notes => "notes", LookKind.Fire => "fire", _ => "power" };
}
