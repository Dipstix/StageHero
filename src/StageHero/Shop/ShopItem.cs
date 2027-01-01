namespace StageHero.Shop;

/// <summary>One group of things, such as the lanes. The player wears one of each at most.</summary>
/// <param name="Id">What the player's file calls it. This never changes.</param>
/// <param name="Name">What the page calls it, such as "Lanes".</param>
/// <param name="Usual">What the player has without one, such as "Stage Tour's own lane".</param>
/// <param name="Without">The same in short, for the list of what they wear.</param>
public sealed record ShopKind(string Id, string Name, string Usual, string Without = "Stage Tour's");

/// <summary>One thing in the shop. All of them are the mod's own, never something that the game sells or keeps locked.</summary>
/// <param name="Id">What the player's file calls it. This never changes.</param>
/// <param name="About">One line about it.</param>
/// <param name="Price">In hundreds of dollars. A trophy has none.</param>
/// <param name="Boss">The Id of the boss that it is a trophy of, or null if it is for sale.</param>
/// <param name="Sold">What the shop says when the player buys it.</param>
public sealed record ShopItem(string Id, string Kind, string Name, string About, int Price, string? Boss = null, string? Sold = null)
{
    /// <summary>Not a thing, but the wish for another one of the player's own in every song.</summary>
    public bool IsRandom => Id == RandomOf(Kind);

    /// <summary>What the player's file calls that wish. A version of the mod from before there was one shows the usual look for it.</summary>
    public static string RandomOf(string kind) => $"random.{kind}";

    public static ShopItem Random(ShopKind kind) => new(RandomOf(kind.Id), kind.Id, "Random", "Another one of yours in every career song.", 0);
}

public enum ItemState { Locked, TooDear, ForSale, Owned, Worn }
