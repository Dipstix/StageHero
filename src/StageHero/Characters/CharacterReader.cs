using RebirthClient.Common;
using RebirthClient.Common.Cosmetics;
using RebirthClient.Common.Cosmetics.Templates;

namespace StageHero.Characters;

/// <summary>The characters and guitars that the player has in Stage Tour. This only looks at them, and never unlocks or changes anything.</summary>
internal static class CharacterReader
{
    private static CosmeticsConfig All => GlobalVariables.Cosmetics.Config;

    public static IReadOnlyList<CharacterCosmetic> Characters
    {
        get
        {
            var all = All._characters;
            var owned = new List<CharacterCosmetic>();
            for (var i = 0; i < all.Count; i++) if (all[i] is { } one && one.IsAvailable()) owned.Add(one);
            return owned;
        }
    }

    public static IReadOnlyList<GuitarCosmetic> Guitars
    {
        get
        {
            var all = All._guitars;
            var owned = new List<GuitarCosmetic>();
            for (var i = 0; i < all.Count; i++) if (all[i] is { } one && one.IsAvailable()) owned.Add(one);
            return owned;
        }
    }

    /// <summary>Gives null if the player does not have it. The game's own methods for this give something else then.</summary>
    public static CharacterCosmetic? Character(string id) => Characters.FirstOrDefault(character => character.Id == id);

    /// <inheritdoc cref="Character"/>
    public static GuitarCosmetic? Guitar(string id) => Guitars.FirstOrDefault(guitar => guitar.Id == id);

    /// <summary>Everything the player has, with the names that the game shows.</summary>
    public static Closet Read()
    {
        var usual = GlobalVariables.Players.GetFirstValidPlayer().Profile.Persona;
        return new Closet(
            Characters.GroupBy(GroupOf).Select(outfits => PersonIn(outfits.OrderBy(outfit => outfit.Rarity).ToList())).ToList(),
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

    /// <summary>The same for all outfits of one person, or for all versions of one guitar.</summary>
    public static string GroupOf(Cosmetic cosmetic) => cosmetic.VariantGroup is { } group && group != null ? group.FullId : cosmetic.Id;

    private static string NameOfGroup(Cosmetic cosmetic) => cosmetic.VariantGroup is { } group && group != null ? group.ToLocalizedName() : cosmetic.ToLocalizedName();

    private static Person PersonIn(IReadOnlyList<CharacterCosmetic> outfits)
    {
        var name = NameOfGroup(outfits[0]);
        return new Person(name, outfits.Select(outfit => new Outfit(outfit.Id, CharacterTexts.OutfitName(name, outfit.ToLocalizedName()), AboutOf(outfit))).ToList());
    }

    /// <summary>The game gives the text of the whole group here if its outfits share one.</summary>
    private static string AboutOf(CharacterCosmetic outfit)
    {
        var about = outfit.ToLocalizedDescription();
        return about.Contains(' ') ? about : ""; // without a text the game gives the name of what is missing
    }
}
