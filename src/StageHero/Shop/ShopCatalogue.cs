using StageHero.Looks;

namespace StageHero.Shop;

/// <summary>Everything in the shop. For now that is the looks. What else there will be, such as guitars, only needs a kind and its items here.</summary>
public static class ShopCatalogue
{
    /// <summary>In the order of the page.</summary>
    public static readonly IReadOnlyList<ShopKind> Kinds = new[]
    {
        new ShopKind(IdOf(LookKind.Lane), "Lanes", "Stage Tour's own lane"),
        new ShopKind(IdOf(LookKind.Notes), "Notes", "Stage Tour's own notes"),
        new ShopKind(IdOf(LookKind.Power), "Stage Power", "Stage Tour's own Stage Power"),
    };

    /// <summary>Those that can be shown. For each kind the cheapest is the first, and the trophies are the last.</summary>
    public static IReadOnlyList<ShopItem> Items { get; } = From(LookCatalogue.Ready);

    /// <summary>The Ids of the lanes among them.</summary>
    public static IEnumerable<string> Lanes => Items.Where(item => item.Kind == IdOf(LookKind.Lane)).Select(item => item.Id);

    public static IReadOnlyList<ShopItem> From(IEnumerable<Looks.Look> looks) => looks
        .OrderBy(look => look.TrophyOf is not null).ThenBy(look => look.Price)
        .Select(look => new ShopItem(look.Id, IdOf(look.Kind), look.Name, look.About, look.Price ?? 0, look.TrophyOf)).ToList();

    /// <summary>What the player's file calls a kind.</summary>
    public static string IdOf(LookKind kind) => kind switch { LookKind.Lane => "lane", LookKind.Notes => "notes", _ => "power" };
}
