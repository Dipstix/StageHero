using RebirthClient.Common;
using RebirthClient.Common.Cosmetics;
using RebirthClient.Common.Cosmetics.Templates;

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

    /// <summary>Everything the player has, with the names that the game shows.</summary>
    public static Closet Read()
    {
        var usual = GlobalVariables.Players.GetFirstValidPlayer().Profile.Persona;
        return new Closet(
            Characters.GroupBy(GroupOf).Select(looks => PersonIn(looks.OrderBy(look => look.Rarity).ToList())).ToList(),
            Guitars.Select(guitar => new OwnedGuitar(guitar.Id, guitar.ToLocalizedName(), NameOfGroup(guitar))).ToList(),
            usual.Character.ToLocalizedName(), usual.GetInstrumentCosmetic(PersonaInstrument.Guitarist).ToLocalizedName());
    }

    /// <summary>The name of a character, also if the player does not have it, or null if the game does not know it.</summary>
    public static string? NameOf(string id)
    {
        var all = All._characters;
        for (var i = 0; i < all.Count; i++) if (all[i].Id == id) return all[i].ToLocalizedName();
        return null;
    }

    /// <summary>The same for all looks of one person, or for all versions of one guitar.</summary>
    public static string GroupOf(Cosmetic cosmetic) => cosmetic.VariantGroup is { } group && group != null ? group.FullId : cosmetic.Id;

    private static string NameOfGroup(Cosmetic cosmetic) => cosmetic.VariantGroup is { } group && group != null ? group.ToLocalizedName() : cosmetic.ToLocalizedName();

    private static Person PersonIn(IReadOnlyList<CharacterCosmetic> looks)
    {
        var name = NameOfGroup(looks[0]);
        var about = looks[0].ToLocalizedDescription();
        if (!about.Contains(' ')) about = ""; // without a text the game gives the name of what is missing
        return new Person(name, about, looks.Select(look => new Outfit(look.Id, CharacterTexts.LookName(name, look.ToLocalizedName()))).ToList());
    }

    private static IEnumerable<T> Owned<T>(Il2CppSystem.Collections.Generic.List<T> all) where T : Cosmetic
    {
        for (var i = 0; i < all.Count; i++) if (all[i] is { } one && one.IsAvailable()) yield return one;
    }
}
