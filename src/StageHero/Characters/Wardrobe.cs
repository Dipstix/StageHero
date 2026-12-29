using RebirthClient.Common;
using RebirthClient.Common.Cosmetics;

namespace StageHero.Characters;

/// <summary>The characters and guitars that the player has in Stage Tour. This only looks at them, and never unlocks or changes anything.</summary>
internal static class Wardrobe
{
    private static CosmeticsConfig All => GlobalVariables.Cosmetics.Config;

    public static IEnumerable<CharacterCosmetic> Characters => Owned(All._characters);

    public static IEnumerable<GuitarCosmetic> Guitars => Owned(All._guitars);

    /// <summary>Gives null if the player does not have it. The game's own methods for this give something else then.</summary>
    public static CharacterCosmetic? Character(string id) => Characters.FirstOrDefault(character => character.Id == id);

    /// <inheritdoc cref="Character"/>
    public static GuitarCosmetic? Guitar(string id) => Guitars.FirstOrDefault(guitar => guitar.Id == id);

    /// <summary>The same for all looks of one person, or for all versions of one guitar.</summary>
    public static string GroupOf(Cosmetic cosmetic) => cosmetic.VariantGroup is { } group && group != null ? group.FullId : cosmetic.Id;

    private static IEnumerable<T> Owned<T>(Il2CppSystem.Collections.Generic.List<T> all) where T : Cosmetic
    {
        for (var i = 0; i < all.Count; i++) if (all[i] is { } one && one.IsAvailable()) yield return one;
    }
}
