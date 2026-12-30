using StageHero.Careers;

namespace StageHero.Characters;

/// <summary>What the pages say about the characters.</summary>
public static class CharacterTexts
{
    public const string AsInStageTour = "Same as in Stage Tour";

    /// <summary>Next to what the first row has.</summary>
    public const string AsUsual = "From Stage Tour";

    /// <summary>What a boss has. The player cannot change it.</summary>
    public const string OwnOutfit = "Original outfit";
    public const string OwnGuitar = "Their own. A boss plays nothing else.";
    public const string OnlyThis = "Only this one";
    public const string LockedBoss = "Beat this boss to unlock";

    /// <summary>In the window, when it cannot show this boss. They can still be picked.</summary>
    public const string NoPicture = "No picture of them now";

    public const string VenuesAreOff = "Venues are off in the game's settings, so you do not see anyone on stage.";

    private const string NotUnlocked = "no longer unlocked", Locked = "locked"; // the second is for where a guitar has to fit in too
    private const string NotHere = "not available now"; // their career is not there, such as in the other version of the mod

    private const int ManyGuitars = 12;

    /// <summary>The game calls an outfit "Name - Outfit", and the first one of each person only by their name.</summary>
    public static string OutfitName(string person, string name)
    {
        if (!name.StartsWith(person, StringComparison.OrdinalIgnoreCase)) return name;
        var outfit = name[person.Length..].Trim(' ', '-', ',', ':');
        return outfit == "" ? OwnOutfit : outfit;
    }

    /// <summary>Who plays in this campaign, for the page where the player chooses one.</summary>
    /// <param name="nameOf">The name of a character that the player does not have, or null if the game does not know it.</param>
    /// <param name="fromShop">The name of the guitar that the player has from the shop, or null. It goes before the one that they picked here, but a boss plays only their own.</param>
    public static string OnStage(Campaign campaign, Pick? pick, Closet closet, Func<string, string?> nameOf, string? fromShop = null)
    {
        var where = $"On stage in {campaign.Name}: ";
        var guitar = fromShop is null ? "" : $" Guitar: {fromShop}.";
        if (pick?.Boss is { } boss) return closet.FindBoss(boss) is { } beaten ? $"{where}{beaten.Name}." : $"{where}your usual character, because {(NameOf(boss, closet) is { } name ? $"{name} is {Locked}" : $"the boss you picked is {NotHere}")}.{guitar}";
        if (pick?.Character is not { } id) return $"{where}your usual character.{guitar}";
        if (closet.Find(id) is not var (person, place)) return $"{where}your usual character, because {nameOf(id) ?? "your pick"} is {Locked}.{guitar}";
        var outfit = person.Outfits.Count > 1 ? $", {person.Outfits[place].Name}" : "";
        return $"{where}{person.Name}{outfit}{(fromShop is not null || HasGuitar(pick, closet) ? "" : $", with your usual guitar, because your pick is {Locked}")}.{guitar}";
    }

    /// <summary>Only who it is, with the outfit if there are more.</summary>
    public static string Who(Pick? pick, Closet closet)
    {
        if (pick?.Boss is { } boss) return closet.FindBoss(boss)?.Name ?? "Your usual character";
        if (pick?.Character is not { } id || closet.Find(id) is not var (person, place)) return "Your usual character";
        return person.Outfits.Count > 1 ? $"{person.Name}, {person.Outfits[place].Name}" : person.Name;
    }

    /// <summary>What to tell a player who goes to a campaign where their pick cannot play, or null if everything is fine.</summary>
    /// <param name="nameOf">As in <see cref="OnStage"/>.</param>
    /// <param name="fromShop">As in <see cref="OnStage"/>. With one, it does not matter that the guitar they picked is gone.</param>
    public static string? Missing(Pick? pick, Closet closet, Func<string, string?> nameOf, string? fromShop = null) =>
        Gone(pick is not null && fromShop is not null ? pick with { Guitar = null } : pick, closet, nameOf) is var (name, why, what) ? $"{name} is {why}, so you have your usual {what}. Orange and blue change it." : null;

    /// <summary>The same for the page where they can pick another.</summary>
    /// <param name="nameOf">As in <see cref="OnStage"/>.</param>
    public static string? Kept(Pick? pick, Closet closet, Func<string, string?> nameOf) =>
        Gone(pick, closet, nameOf) is var (name, why, _) ? $"{name} is {why}. Press red to keep your pick for later, or choose another." : null;

    /// <summary>The guitar for the selected row: its name, where it is from, and below that what the player picked if they do not play that now.</summary>
    /// <param name="fromShop">As in <see cref="OnStage"/>.</param>
    public static (string Name, string Note, string? Pick) Guitar(CharacterPage page, string? fromShop)
    {
        if (page.Boss is not null) return (OwnGuitar, OnlyThis, null);
        var picked = page.Names.Guitar;
        if (fromShop is not null) return (fromShop, "From the shop", page.Person is null ? null : $"Your pick: {picked}");
        return (picked, page.Person is null ? AsUsual : page.Guitar is null ? "Your usual one" : $"{page.GuitarNumber} of {page.GuitarCount}", null);
    }

    /// <summary>What the page says about the selected row.</summary>
    public static string About(CharacterPage page) => page.Boss?.About ?? page.Outfit?.About ?? "Your usual character and guitar. If you change them in Stage Tour, they change here too.";

    /// <summary>Where the pick counts, or how to unlock it.</summary>
    public static string Follows(CharacterPage page) => page is { IsLocked: true, Boss: { } boss } ? $"Beat them in {boss.Career}, on any difficulty. Then they can play for you in every career." : $"This is who plays in every {page.Campaign.Word} of {page.Campaign.Name}, on every difficulty.";

    /// <summary>The line below the page, with what matters most.</summary>
    /// <param name="kept">What <see cref="Kept"/> gave.</param>
    /// <param name="fromShop">As in <see cref="OnStage"/>.</param>
    public static string Hint(CharacterPage page, string? kept, bool venuesAreOff, string? fromShop = null)
    {
        if (page is { IsLocked: true, Boss: { } boss }) return $"Beat {boss.Name} to play as them.";
        if (kept is not null) return kept;
        if (venuesAreOff) return VenuesAreOff;
        if (fromShop is not null && page.Boss is null) return $"You play \"{fromShop}\" from the shop{(page.Person is null ? "" : ", not the guitar you pick here")}. To change that, take it off in the shop.";
        if (page.IsFirstTime) return "You can change this at any time: hold orange and press blue on the career page.";
        return page.Person is not null && page.GuitarCount > ManyGuitars + 1 ? "Hold orange and press yellow to go to the next kind of guitar." : ""; // one is for the player's own
    }

    /// <summary>What the campaign page says when a boss is beaten for the first time.</summary>
    /// <param name="news">What it says about the career, which often names them already. It can end with a title, and then there is no full stop.</param>
    public static string WithNewBoss(string news, string boss) => $"{news}{(char.IsLetterOrDigit(news[^1]) ? "." : "")} {(news.Contains(boss, StringComparison.Ordinal) ? "This boss can play for you now." : $"You can play as {boss} now.")}";

    private static string? NameOf(string boss, Closet closet) => closet.Bosses.FirstOrDefault(each => each.Id == boss)?.Name;

    private static (string Name, string Why, string What)? Gone(Pick? pick, Closet closet, Func<string, string?> nameOf)
    {
        if (pick?.Boss is { } boss) return closet.FindBoss(boss) is not null ? null : NameOf(boss, closet) is { } name ? (name, NotUnlocked, "character") : ("The boss you picked", NotHere, "character");
        if (pick?.Character is not { } id) return null;
        if (closet.Find(id) is null) return (nameOf(id) ?? "The character you picked", NotUnlocked, "character");
        return HasGuitar(pick, closet) ? null : ("The guitar you picked", NotUnlocked, "guitar");
    }

    private static bool HasGuitar(Pick pick, Closet closet) => pick.Guitar is null || closet.FindGuitar(pick.Guitar) is not null;
}
