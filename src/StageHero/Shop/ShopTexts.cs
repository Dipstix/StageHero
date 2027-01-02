using StageHero.Characters;

namespace StageHero.Shop;

/// <summary>What the shop says.</summary>
public static class ShopTexts
{
    /// <summary>What pays and what shows the looks.</summary>
    public const string OnlyCareers = "Career songs show your looks and fill the tip jar. New stars, requests and bosses pay, and later stages pay more.";

    /// <summary>The character page has a guitar for each career too. This one goes first.</summary>
    public const string HowGuitarsWork = "In career songs, this guitar takes the place of the one from the character page. A boss brings their own.";

    /// <summary>When there is something to see of a fire.</summary>
    public const string HowFireWorks = "With a fire, 25 notes in a row set your character's fingers and your frets on fire in career songs. The colour changes at 60 and at 120.";

    public const string Closed = "The shop does not work now. See BepInEx\\LogOutput.log.";

    public const string Empty = "The shelves are empty. Your tips stay in the jar.";

    public const string PictureComes = "The picture is on its way";

    /// <summary>The short text at the end of a line.</summary>
    public static string Tag(ShopPage page, ShopItem item) => page.StateOf(item) switch
    {
        ItemState.Worn => "On stage",
        ItemState.Owned when item.IsRandom => "",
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
            ItemState.Worn when item.IsRandom => $"On in career songs, with another one of your {page.Yours.Count} each time. Take it off, and you have {page.Kind.Usual} again.",
            ItemState.Owned when item.IsRandom => $"Each career song gets another one of the {page.Yours.Count} that you have here, and never the same one twice in a row.",
            ItemState.Worn => $"On stage in career songs. Take it off, and you have {page.Kind.Usual} again.",
            ItemState.Owned => $"{(item.Boss is null ? "It is yours" : page.BossOf(item) is { } boss ? $"Your trophy for beating {boss.Name}" : "This trophy is yours")}. Put it on for your career songs.",
            ItemState.Locked => $"Beat {page.BossOf(item)!.Name} in {page.BossOf(item)!.Career}, on any difficulty, and this trophy is yours.",
            ItemState.TooDear => $"{Tips.Money(item.Price)}. You need {Tips.Money(item.Price - money)} more.",
            _ => $"{Tips.Money(item.Price)}. Then {Tips.Money(money - item.Price)} is left in the tip jar.",
        };
    }

    /// <summary>The line below the page.</summary>
    public static string Hint(ShopPage page, bool venuesAreOff)
    {
        if (page.IsAsking) return $"Buy {page.Item.Name} for {Tips.Money(page.Item.Price)}? Press green again, or red for no.";
        if (page.Kind.Id == ShopCatalogue.IdOf(Looks.LookKind.Fire)) return HowFireWorks;
        if (page.Kind.Id != ShopCatalogue.Guitar) return OnlyCareers;
        return venuesAreOff ? CharacterTexts.VenuesAreOff : HowGuitarsWork;
    }

    /// <param name="step">What green did.</param>
    /// <param name="item">The one that it was about.</param>
    /// <returns>What to tell the player, or null for nothing.</returns>
    public static string? After(ShopStep step, ShopItem item, ShopKind kind) => step switch
    {
        ShopStep.Bought => item.Sold ?? $"{item.Name} is yours.", // that it is on stage now is above its name
        ShopStep.PutOn when item.IsRandom => "From now on, every career song has another one of yours.",
        ShopStep.PutOn => $"On stage from your next career song: {item.Name}.",
        ShopStep.TookOff => $"Back to {kind.Usual}.",
        _ => null,
    };

    /// <summary>Said once for each thing, on the page of a career.</summary>
    public static string WithinReach(ShopItem item) => $"Enough in the jar for {item.Name}!";

    /// <summary>For what the player did when that paid less.</summary>
    public static string PaidUp(int money) => $"The crowds pay better now, also for what you have played: +{Tips.Money(money)} in the tip jar.";

    /// <summary>The first time that there is a tip jar.</summary>
    public static string Welcome(int money) => $"New: a tip jar! Your songs so far have put {Tips.Money(money)} in it. The shop is next to the setlists.";
}
