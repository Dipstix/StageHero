using StageHero.Careers;

namespace StageHero.Characters;

/// <summary>What the pages say about the characters.</summary>
public static class CharacterTexts
{
    public const string AsInStageTour = "Same as in Stage Tour";

    private const int ManyGuitars = 12;

    /// <summary>The game calls an outfit "Name - Outfit", and the first one of each person only by their name.</summary>
    public static string OutfitName(string person, string name)
    {
        if (!name.StartsWith(person, StringComparison.OrdinalIgnoreCase)) return name;
        var outfit = name[person.Length..].Trim(' ', '-', ',', ':');
        return outfit == "" ? "Original outfit" : outfit;
    }

    /// <summary>Who plays in this campaign, for the page where the player chooses one.</summary>
    /// <param name="nameOf">The name of a character that the player does not have, or null if the game does not know it.</param>
    public static string OnStage(Campaign campaign, Pick? pick, Closet closet, Func<string, string?> nameOf)
    {
        var where = $"On stage in {campaign.Name}: ";
        if (pick?.Character is not { } id) return $"{where}your usual character.";
        if (closet.Find(id) is not var (person, place)) return $"{where}your usual character, because {nameOf(id) ?? "your pick"} is no longer unlocked.";
        var outfit = person.Outfits.Count > 1 ? $", {person.Outfits[place].Name}" : "";
        return $"{where}{person.Name}{outfit}{(HasGuitar(pick, closet) ? "" : ", with your usual guitar, because your pick is no longer unlocked")}.";
    }

    /// <summary>What to tell a player who goes to a campaign where their pick cannot play, or null if everything is fine.</summary>
    /// <param name="nameOf">As in <see cref="OnStage"/>.</param>
    public static string? Missing(Pick? pick, Closet closet, Func<string, string?> nameOf) =>
        Gone(pick, closet, nameOf) is var (name, what) ? $"{name} is no longer unlocked, so you have your usual {what}. Go back and press yellow to change it." : null;

    /// <summary>The same for the page where they can pick another.</summary>
    /// <param name="nameOf">As in <see cref="OnStage"/>.</param>
    public static string? Kept(Pick? pick, Closet closet, Func<string, string?> nameOf) =>
        Gone(pick, closet, nameOf) is var (name, _) ? $"{name} is no longer unlocked. Press red to keep your pick for later, or choose another." : null;

    /// <summary>What the page says about the selected row.</summary>
    public static string About(CharacterPage page) => page.Outfit?.About ?? "Your usual character and guitar. If you change them in Stage Tour, they change here too.";

    /// <summary>Where the pick counts.</summary>
    public static string Follows(CharacterPage page) => $"This is who plays in every {page.Campaign.Word} of {page.Campaign.Name}, on every difficulty.";

    /// <summary>The line below the page, with what matters most.</summary>
    /// <param name="kept">What <see cref="Kept"/> gave.</param>
    public static string Hint(CharacterPage page, string? kept, bool venuesAreOff)
    {
        if (kept is not null) return kept;
        if (venuesAreOff) return "Venues are off in the game's settings, so you do not see anyone on stage.";
        if (page.IsFirstTime) return "You can change this at any time: press yellow on the first page.";
        return page.Person is not null && page.GuitarCount > ManyGuitars + 1 ? "Hold orange and press yellow to go to the next kind of guitar." : ""; // one is for the player's own
    }

    private static (string Name, string What)? Gone(Pick? pick, Closet closet, Func<string, string?> nameOf)
    {
        if (pick?.Character is not { } id) return null;
        if (closet.Find(id) is null) return (nameOf(id) ?? "The character you picked", "character");
        return HasGuitar(pick, closet) ? null : ("The guitar you picked", "guitar");
    }

    private static bool HasGuitar(Pick pick, Closet closet) => pick.Guitar is null || closet.FindGuitar(pick.Guitar) is not null;
}
