using StageHero.Play;

namespace StageHero.Careers;

/// <summary>What the story gives a stage.</summary>
/// <param name="BossName">Or null if the stage has no boss, only an encore.</param>
/// <param name="About">Who the boss is, in one line. Without a boss it is about the stage.</param>
/// <param name="Taunt">What the boss says when their song is open, and before the first battle.</param>
/// <param name="Gimmick">What the boss does to the player, or null if their song is played like any other.</param>
/// <param name="Contender">How the boss plays on their own lane, if the player has to do better than them.</param>
/// <param name="WinLine">The big words on stage when the player beats this boss.</param>
/// <param name="AboutBeaten">Who the boss is after that, if it changes them.</param>
/// <param name="Venue">The number of its venue, or null for the one with the same number as the stage.</param>
/// <param name="Rival">The boss as a guitarist, if their song is a guitar battle.</param>
/// <param name="Figure">The files with what the boss looks like on stage, or null for one who is not there.</param>
public sealed record StageStory(string Title, string? BossName, string About, string? Taunt, Gimmick? Gimmick, string WinLine, string? AboutBeaten = null, int? Venue = null, Rival? Rival = null, string? Figure = null, Contender? Contender = null)
{
    /// <summary>What the boss does to a player who wants every note as it was written, or null if that is the same.</summary>
    public Gimmick? GimmickKeepingNotes { get; init; }

    /// <summary>How the boss plays then, and what they send. These numbers make them about as hard as usual on each difficulty.</summary>
    public Contender? ContenderKeepingNotes { get; init; }

    /// <summary>What the boss says after the first dare, or null for nothing.</summary>
    public BossLines? Lines { get; init; }

    /// <summary>The same stage, with a boss who does not change what the player has to play.</summary>
    public StageStory KeepingNotes() => this with { Gimmick = GimmickKeepingNotes ?? Gimmick, Contender = ContenderKeepingNotes ?? Contender, Rival = Rival is null ? null : Rival with { KeepsNotes = true } };
}

public static class Story
{
    public const string PassLine = "Loud and clear!";
    public const string FailLine = "Signal lost";

    private static readonly BossAttack[] FromTheChoir = { new(Attack.AmpOverload, "Organ blast: notes flicker"), new(Attack.WhammyBar, "Held breath") }; // before the stages, which use it

    /// <summary>The Last Signal, from the first garage gig to the show that decides everything.</summary>
    public static readonly IReadOnlyList<StageStory> TheLastSignal = new StageStory[]
    {
        new("Turn It Down!", "Noise-Complaint Keith", "Lives next door. Owns a decibel meter.", "That's it. I'm pulling the plug!",
            new(Trick.LightsOut, "Short Circuit", "When the highway glows, the lights go out."), "Noise complaint dismissed!", "Still writes it all down. With stars now.", Figure: "keith", Contender: new(0.175, Attack.AmpOverload, "Power surge: notes flicker"))
        {
            Lines = BossVoices.Keith,
        },
        new("Dropping In", "Kid Kickflip", "Lands every trick, and tells you about it.", "Try to keep up, old-timer!",
            new(Trick.FastTaps, "Speed Run", "No strumming: all taps, and yours come in fast."), "Kickflip wipes out!", "Still lands every trick. Asks if you saw it.", Figure: "kickflip", Contender: new(0.17, Attack.LeftyFlip, "Kickflip: frets flipped"))
        {
            Lines = BossVoices.Kickflip,
            GimmickKeepingNotes = new(Trick.FastNotes, "Speed Run", "Your notes come in fast."),
            ContenderKeepingNotes = new(new ByLevel(0.276, 0.196, 0.109, 0.081), new BossAttack[] { new(Attack.BrokenString, "Loose wheel") }),
        },
        new("Last Orders", "Last Call Lorraine", "Rings the bell the moment you plug in.", "Drink up. You're done here!",
            new(Trick.LastCall, "Last Call", "When the bell rings, send an attack or lose half."), "Last call cancelled!", "Keeps a stool free for you. The wobbly one.", Figure: "lorraine", Contender: new(0.123, Attack.BrokenString, "Sticky fret", beginner: 1.05))
        {
            Lines = BossVoices.Lorraine,
        },
        new("Heavy Lifting", "The Foreman", "Never took a shortcut. Never lets you take one.", "Nobody clocks out early on my site!",
            new(Trick.AllStrums, "Overtime", "All strums. In overtime, every mistake costs double."), "The Foreman clocks out!", "Took a day off to hear you. Did overtime after.", Figure: "foreman", Contender: new(0.113, Attack.WhammyBar, "Jammed machine", beginner: 1.12))
        {
            Lines = BossVoices.Foreman,
            GimmickKeepingNotes = new(Trick.Overtime, "Overtime", "In overtime, every mistake costs double."),
        },
        new("Preaching to the Choir", "The Choirmaster", "Sixty voices, and not one of them on your side.", "Sixty against one. Let us pray.",
            new(Trick.ExtraNotes, "Full Choir", "The choir piles on: notes come in twos and threes."), "The choir is yours!", "Rides along on the bus. Conducts the traffic.", Figure: "choirmaster", Contender: new(0.113, FromTheChoir, beginner: 1.12))
        {
            Lines = BossVoices.Choirmaster,
            GimmickKeepingNotes = new(Trick.LastCall, "Church Bell", "When the bell tolls, send an attack or lose half."),
            ContenderKeepingNotes = new(new ByLevel(0.23, 0.187, 0.124, 0.1), FromTheChoir),
        },
        new("Selling Out", "Goldie Platinum", "Bought the arena. Wants your place on the broadcast.", "Everyone has a price. I paid it.",
            new(Trick.PaidCrowd, "Paid Crowd", "The crowd is paid to boo. Hits in a row win them over."), "Goldie goes bust!", "Buys a ticket like everyone else. All of them.", Figure: "goldie", Contender: new(0.215, new BossAttack[] { new(Attack.LeftyFlip, "Bribed crew: frets flipped"), new(Attack.BrokenString, "Bought string") }, beginner: 0.8))
        {
            Lines = BossVoices.Goldie,
            ContenderKeepingNotes = new(new ByLevel(0.292, 0.215, 0.166, 0.137), new BossAttack[] { new(Attack.WhammyBar, "Frozen assets"), new(Attack.BrokenString, "Bought string") }),
        },
        new("The Last Signal", "The Headliner", "Every world it outplayed has gone silent.", "Your world is loud. Let us fix that.",
            new(Trick.Rounds, "Final Broadcast", "Three rounds you know. Then one nobody survived."), "They heard you", "Every world it outplayed went silent. Not yours.", Figure: "headliner", Contender: new(0.155, new BossAttack[] { new(Attack.BrokenString, "Dead air"), new(Attack.LeftyFlip, "Crossed signal: frets flipped"), new(Attack.AmpOverload, "Static: notes flicker"), new(Attack.WhammyBar, "Lost signal") }, calmAtEnd: 48, beginner: 0.88))
        {
            Lines = BossVoices.Headliner,
            ContenderKeepingNotes = new(0.15, new BossAttack[] { new(Attack.BrokenString, "Dead air"), new(Attack.AmpOverload, "Static: notes flicker"), new(Attack.WhammyBar, "Lost signal") }, calmAtEnd: 48, beginner: 0.9),
        },
    };

    /// <summary>The third round of the last boss, where the lights go out as well.</summary>
    public static readonly Gimmick CrowdInTheDark = new(Trick.PaidCrowd, "Paid Crowd", "Hits in a row win the crowd. The lights cut out too!");

    /// <summary>What only the last boss does.</summary>
    public static readonly Gimmick LastStand = new(Trick.Silence, "Silence", "It all goes dark. Only a long streak brings back the light.");

    public static Gimmick GimmickOf(Trick trick) => TheLastSignal.Select(stage => stage.Gimmick!).First(gimmick => gimmick.Trick == trick);
}
