using StageHero.Play;

namespace StageHero.Careers;

/// <summary>
/// The tiers of Guitar Hero III's solo career. The names and the order are the game's, and what is said about them is ours.
/// The bosses are our own characters, in the places of the original's. They play their half of the song in a guitar battle,
/// see <see cref="Duel"/>. Their numbers are the original's, except where it says so.
/// </summary>
public static class Gh3Story
{
    private static readonly Attack[] FirstAttacks = { Attack.AmpOverload, Attack.DifficultyUp, Attack.DoubleNotes, Attack.WhammyBar };

    public static readonly Rival Protello = new(
        "Jon Protello", FirstAttacks, DrainAt: 195.2,
        Slips: new(0.55, 0.50, 0.45, 0.40), SlipsOnBrokenString: new(0.25, 0.20, 0.20, 0.15),
        PushSeconds: new(1.1, 0.8, 0.5, 0.35), TapSeconds: new(1.2, 0.95, 0.7, 0.45),
        Gain: new(0.008, 0.007, 0.0055, 0.004), Loss: new(0.0525, 0.03, 0.0275, 0.0225), CanBeSkipped: true);

    public static readonly Rival Chopula = new(
        "Count Chopula", FirstAttacks.Append(Attack.BrokenString).ToArray(), DrainAt: 226.5,
        Slips: new(0.45, 0.42, 0.35, 0.30), SlipsOnBrokenString: new(0.24, 0.17, 0.14, 0.115),
        PushSeconds: new(1.15, 0.9, 0.5, 0.35), TapSeconds: new(1.15, 0.85, 0.65, 0.4), // the original says 11.5 on Easy, which must be a slip of the pen
        Gain: new(0.008, 0.0035, 0.00275, 0.002), // from Medium on half of the original's, with which even a player who hits nearly everything mostly lost here
        Loss: new(0.05, 0.0275, 0.025, 0.02), CanBeSkipped: true);

    public static readonly Rival Fyre = new(
        "Hal Fyre", Chopula.Attacks.Append(Attack.LeftyFlip).ToArray(), DrainAt: 321.5,
        Slips: new(0.45, 0.425, 0.30, 0.30), SlipsOnBrokenString: new(0.225, 0.20, 0.125, 0.10),
        PushSeconds: new(1.05, 0.8, 0.5, 0.35), TapSeconds: new(1.1, 0.95, 0.6, 0.35),
        Gain: new(0.0075, 0.0065, 0.0035, 0.0035), Loss: new(0.05, 0.03, 0.0225, 0.02), LastPartAt: 333); // two seconds before what the song file calls "You beat him", and almost four before the first note

    public static readonly IReadOnlyList<StageStory> Tiers = new[]
    {
        Tier("Starting Out Small", "One borrowed amp, and the whole street can hear it.", venue: 1),
        Boss("Your First Real Gig", Protello, "The prototype: half amp, half television, all solo.", "Protello is unplugged!", venue: 3, figure: "protello",
            "Stay tuned. You won't.", "Half amp, half television. Shows your reruns.", GhVoices.Protello),
        Tier("Making the Video", "Third take. This time, look dangerous.", venue: 2),
        Tier("European Invasion", "New crowds, small vans, no sleep.", venue: 7),
        Boss("Bighouse Blues", Chopula, "Eight hundred years of practice, all of it at night.", "Chopula is toast!", venue: 4, figure: "chopula",
            "Be quick. The sun is not a fan of mine.", "Practices by day now. Very thick curtains.", GhVoices.Chopula),
        Tier("The Hottest Band on Earth", "Forty degrees in the shade, and there is no shade.", venue: 7),
        Tier("Live in Japan", "The biggest room you have ever tried to fill.", venue: 6),
        Boss("Battle for Your Soul", Fyre, "Your manager. You should have read the contract.", "Contract torn up!", venue: 5, figure: "fyre",
            "Page nine: you lose. You signed page nine.", "Your former manager. Still sends invoices.", GhVoices.Fyre),
    };

    private static StageStory Tier(string title, string about, int venue) => new(title, null, about, null, null, "", Venue: venue);

    private static StageStory Boss(string title, Rival rival, string about, string winLine, int venue, string figure, string dare, string aboutBeaten, BossLines lines) =>
        new(title, rival.Name, about, dare, null, winLine, aboutBeaten, venue, rival, figure) { Lines = lines };
}
