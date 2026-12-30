namespace StageHero.Shop;

/// <summary>What a boss leaves to the player who has beaten them.</summary>
/// <param name="Boss">Their Id.</param>
/// <param name="Items">At least one.</param>
public sealed record Trophy(string Boss, string BossName, IReadOnlyList<ShopItem> Items)
{
    /// <summary>The guitar, because that is what they play against the player. If this version has none of them, something else.</summary>
    public ShopItem Best => Items.FirstOrDefault(item => item.Kind == ShopCatalogue.Guitar) ?? Items[0];
}

/// <summary>The trophies that the player has not seen yet.</summary>
/// <param name="Dollars">What the last song has put in the tip jar.</param>
public sealed record NewTrophies(IReadOnlyList<Trophy> All, int Dollars);
