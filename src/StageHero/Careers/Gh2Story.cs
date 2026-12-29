namespace StageHero.Careers;

/// <summary>The tiers of Guitar Hero II, on both consoles. The names and the order are the game's, and what is said about them is ours. Each ends with an encore, and it has no bosses.</summary>
public static class Gh2Story
{
    public static readonly IReadOnlyList<StageStory> Tiers = new[]
    {
        Tier("Opening Licks", "A school gym. The teachers have earplugs.", venue: 1),
        Tier("Amp-Warmers", "The cellar is damp, and so is the crowd.", venue: 3),
        Tier("String-Snappers", "Bring spare strings. You will need them.", venue: 4),
        Tier("Thrash and Burn", "The first club with your name on the door.", venue: 5),
        Tier("Return of the Shred", "A theatre with a balcony, and it is full.", venue: 6),
        Tier("Relentless Riffs", "A summer of festivals, out in the sun.", venue: 2),
        Tier("Furious Fretwork", "An arena. You can hardly see the last row.", venue: 6),
        Tier("Face-Melters", "One last show, under the open sky.", venue: 7),
    };

    private static StageStory Tier(string title, string about, int venue) => new(title, null, about, null, null, "", Venue: venue);
}
