using StageHero.Characters;

namespace StageHero.Shop;

/// <summary>What the shop says.</summary>
public static class ShopTexts
{
    /// <summary>What shows no looks and pays nothing.</summary>
    public const string OnlyCareers = "Only career songs pay, and only they show your looks. Setlists and quickplay do neither.";

    /// <summary>The character page has a guitar for each career too. This one goes first.</summary>
    public const string HowGuitarsWork = "In career songs you play this in place of the guitar on the character page. If you play as a boss, you play theirs.";

    public const string HowToEarn = "Each new star in a career song puts $10 in the tip jar, on every difficulty. The first win against each boss puts in $50.";

    public const string Closed = "The shop does not work now. See BepInEx\\LogOutput.log.";

    public const string Empty = "There is nothing in the shop yet. What is in the tip jar stays there.";

    public const string PictureComes = "The picture is on its way";

    /// <summary>The short text at the end of a line.</summary>
    public static string Tag(ShopPage page, ShopItem item) => page.StateOf(item) switch
    {
        ItemState.Worn => "On stage",
        ItemState.Owned => item.Boss is null ? "Yours" : "Trophy",
        ItemState.Locked => $"Beat {page.BossOf(item)!.Name}",
        _ => Tips.Money(item.Price),
    };

    /// <summary>What green does, for its button.</summary>
    public static string Green(ShopPage page) => page.StateOf(page.Item) switch
    {
        ItemState.Worn => "Take off",
        ItemState.Owned => "Put on",
        ItemState.Locked => "Locked",
        _ => page.IsAsking ? "Yes, buy it" : "Buy",
    };

    /// <summary>What there is to know about the selected one, under its picture. There is room for two lines.</summary>
    public static string About(ShopPage page, int money)
    {
        var item = page.Item;
        return page.StateOf(item) switch
        {
            ItemState.Worn => $"You have this on stage in every career. Without it you have {page.Kind.Usual}.",
            ItemState.Owned => $"{(item.Boss is null ? "This is yours" : page.BossOf(item) is { } boss ? $"Your trophy for beating {boss.Name}" : "This trophy is yours")}. Put it on to see it in every career.",
            ItemState.Locked => $"Beat {page.BossOf(item)!.Name} in {page.BossOf(item)!.Career}, on any difficulty, and this trophy is yours.",
            ItemState.TooDear => $"{Tips.Money(item.Price)}. You need {Tips.Money(item.Price - money)} more.",
            _ => $"{Tips.Money(item.Price)}. Then {Tips.Money(money - item.Price)} is left in the tip jar.",
        };
    }

    /// <summary>The line below the page.</summary>
    public static string Hint(ShopPage page, bool venuesAreOff)
    {
        if (page.IsAsking) return $"Buy {page.Item.Name} for {Tips.Money(page.Item.Price)}? Press green again, or red for no.";
        if (page.Kind.Id != ShopCatalogue.Guitar) return OnlyCareers;
        return venuesAreOff ? CharacterTexts.VenuesAreOff : HowGuitarsWork;
    }

    /// <param name="step">What green did.</param>
    /// <param name="item">The one that it was about.</param>
    /// <returns>What to tell the player, or null for nothing.</returns>
    public static string? After(ShopStep step, ShopItem item, ShopKind kind) => step switch
    {
        ShopStep.Bought => $"{item.Name} is yours, and it is on stage from your next career song on.",
        ShopStep.PutOn => $"{item.Name} is on stage from your next career song on.",
        ShopStep.TookOff => $"You have {kind.Usual} again.",
        _ => null,
    };

    /// <summary>The first time that there is a tip jar.</summary>
    public static string Welcome(int money) => $"New: a tip jar! For all that you have played, there is {Tips.Money(money)} in it. Spend it in the shop, next to the setlists.";
}
