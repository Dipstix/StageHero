using StageHero.Careers;

namespace StageHero.Characters;

/// <summary>What the pages say about the characters.</summary>
public static class CharacterTexts
{
    public const string AsInStageTour = "Same as in Stage Tour";

    /// <summary>The game calls a look "Name - Look", and the first look of each person only by their name.</summary>
    public static string LookName(string person, string name)
    {
        if (!name.StartsWith(person, StringComparison.OrdinalIgnoreCase)) return name;
        var look = name[person.Length..].Trim(' ', '-', ',', ':');
        return look == "" ? "Original look" : look;
    }

    /// <summary>Who plays in this campaign, for the page where the player chooses one.</summary>
    /// <param name="nameOf">The name of a character that the player does not have, or null if the game does not know it.</param>
    public static string OnStage(Campaign campaign, Pick? pick, Closet closet, Func<string, string?> nameOf)
    {
        var where = $"On stage in {campaign.Name}: ";
        if (pick?.Character is not { } id) return $"{where}your usual character.";
        if (closet.Find(id) is not { } found) return $"{where}your usual character, because {nameOf(id) ?? "your pick"} is not unlocked now.";
        var look = found.Person.Looks.Count > 1 ? $", {found.Look.Name}" : "";
        return $"{where}{found.Person.Name}{look}{(HasGuitar(pick, closet) ? "" : ", with your usual guitar, because your pick is not unlocked now")}.";
    }

    /// <summary>What to tell a player whose pick cannot play, or null if everything is fine.</summary>
    /// <param name="nameOf">As in <see cref="OnStage"/>.</param>
    public static string? Missing(Pick? pick, Closet closet, Func<string, string?> nameOf)
    {
        const string howToChange = "Go back and press yellow to pick another.";
        if (pick?.Character is not { } id) return null;
        if (closet.Find(id) is null) return $"{nameOf(id) ?? "The character you picked"} is not unlocked now, so your usual character plays. {howToChange}";
        return HasGuitar(pick, closet) ? null : $"The guitar you picked is not unlocked now, so you play your usual one. {howToChange}";
    }

    /// <summary>What the page says about the selected row.</summary>
    public static string About(CharacterPage page) => page.Person?.About ?? "Your usual character and guitar. If you change them in Stage Tour, they change here too.";

    /// <summary>Where the pick counts.</summary>
    public static string Follows(CharacterPage page) => $"This is who plays in every {page.Campaign.Word} of {page.Campaign.Name}, on every difficulty.";

    /// <summary>The line below the page.</summary>
    public static string Hint(CharacterPage page, bool venuesAreOff)
    {
        if (venuesAreOff) return "Venues are off in the game's settings, so you do not see anyone on stage.";
        if (page.Count == 1) return "You have no other characters in Stage Tour yet.";
        if (page.IsFirstTime) return "You can change this at any time: go back to the first page and press yellow.";
        return page.Person is not null && page.GuitarCount > 1 ? "Hold orange and press yellow to go to the next kind of guitar." : "";
    }

    private static bool HasGuitar(Pick pick, Closet closet) => pick.Guitar is null || closet.FindGuitar(pick.Guitar) is not null;
}
