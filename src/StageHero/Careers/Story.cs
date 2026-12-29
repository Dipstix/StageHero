using StageHero.Play;

namespace StageHero.Careers;

/// <summary>What the story gives a stage.</summary>
/// <param name="BossName">Or null if the stage has no boss, only an encore.</param>
/// <param name="About">Who the boss is, in one line. Without a boss it is about the stage.</param>
/// <param name="Taunt">What the boss says when their song is open.</param>
/// <param name="Gimmick">What the boss does to the player, or null if their song is played like any other.</param>
/// <param name="Contender">How the boss plays on their own lane, if the player has to do better than them.</param>
/// <param name="WinLine">The big words on stage when the player beats this boss.</param>
/// <param name="AboutBeaten">Who the boss is after that, if it changes them.</param>
/// <param name="Venue">The number of its venue, or null for the one with the same number as the stage.</param>
/// <param name="Rival">The boss as a guitarist, if their song is a guitar battle.</param>
/// <param name="Figure">The files with what the boss looks like on stage, or null for one who is not there.</param>
public sealed record StageStory(string Title, string? BossName, string About, string? Taunt, Gimmick? Gimmick, string WinLine, string? AboutBeaten = null, int? Venue = null, Rival? Rival = null, string? Figure = null, Contender? Contender = null)
{
    /// <summary>The same stage, with a boss who does not change what the player has to play.</summary>
    public StageStory KeepingNotes() => this with { Gimmick = Gimmick?.Instead ?? Gimmick, Contender = Contender?.KeepingNotes(), Rival = Rival is null ? null : Rival with { KeepsNotes = true } };
}

public static class Story
{
    public const string PassLine = "Loud and clear!";
    public const string FailLine = "Signal lost";

    /// <summary>The Last Signal, from the first garage gig to the show that decides everything.</summary>
    public static readonly IReadOnlyList<StageStory> TheLastSignal = new StageStory[]
    {
        new("Turn It Down!", "Noise-Complaint Keith", "Lives next door. Owns a decibel meter.", "That's it. I'm pulling the plug!",
            new(Trick.LightsOut, "Short Circuit", "When the highway glows, the lights go out."), "Noise complaint dismissed!", Figure: "keith", Contender: new(0.175, Attack.AmpOverload, "Power surge: notes flicker")),
        new("Dropping In", "Kid Kickflip", "Lands every trick, and tells you about it.", "Try to keep up, old-timer!",
            new(Trick.FastTaps, "Speed Run", "No strumming: all taps, and yours come in fast.") { Instead = new(Trick.FastTaps, "Speed Run", "Your notes come in fast.") { KeepsNotes = true } }, "Kickflip wipes out!", Figure: "kickflip", Contender: new(0.17, new BossAttack[] { new(Attack.LeftyFlip, "Kickflip: frets flipped") { Instead = new(Attack.BrokenString, "Loose wheel") } }) { SlipsKeepingNotes = 0.75 }),
        new("Last Orders", "Last Call Lorraine", "Rings the bell the moment you plug in.", "Drink up. You're done here!",
            new(Trick.LastCall, "Last Call", "When the bell rings, send an attack or lose half."), "Last call cancelled!", Figure: "lorraine", Contender: new(0.123, Attack.BrokenString, "Sticky fret") { Beginner = 1.05 }),
        new("Heavy Lifting", "The Foreman", "Never took a shortcut. Never lets you take one.", "Nobody clocks out early on my site!",
            new(Trick.AllStrums, "Overtime", "All strums. In overtime, every mistake costs double.") { Instead = new(Trick.AllStrums, "Overtime", "In overtime, every mistake costs double.") { KeepsNotes = true } }, "The Foreman clocks out!", Figure: "foreman", Contender: new(0.113, Attack.WhammyBar, "Jammed machine") { Beginner = 1.12 }),
        new("Preaching to the Choir", "The Choirmaster", "Sixty voices, and not one of them on your side.", "Sixty against one. Let us pray.",
            new(Trick.ExtraNotes, "Full Choir", "The choir piles on: your notes come in twos and threes.") { Instead = new(Trick.LastCall, "Church Bell", "When the bell tolls, send an attack or lose half.") }, "The choir is yours!", Figure: "choirmaster", Contender: new(0.113, new BossAttack[] { new(Attack.AmpOverload, "Organ blast: notes flicker"), new(Attack.WhammyBar, "Held breath") }, Beginner: 1.12)),
        new("Selling Out", "Goldie Platinum", "Bought the arena. Wants your place on the broadcast.", "Everyone has a price. I paid it.",
            new(Trick.PaidCrowd, "Paid Crowd", "The crowd is paid to boo. Hits in a row win them over."), "Goldie goes bust!", Figure: "goldie", Contender: new(0.215, new BossAttack[] { new(Attack.LeftyFlip, "Bribed crew: frets flipped") { Instead = new(Attack.WhammyBar, "Frozen assets") }, new(Attack.BrokenString, "Bought string") }, Beginner: 0.8) { SlipsKeepingNotes = 0.74 }),
        new("The Last Signal", "The Headliner", "Every world it outplayed has gone silent.", "Your world is loud. Let us fix that.",
            new(Trick.Rounds, "Final Broadcast", "Three rounds you know. Then one nobody survived."), "They heard you", "Every world it outplayed went silent. Not yours.", Figure: "headliner", Contender: new(0.155, new BossAttack[] { new(Attack.BrokenString, "Dead air"), new(Attack.LeftyFlip, "Crossed signal: frets flipped"), new(Attack.AmpOverload, "Static: notes flicker"), new(Attack.WhammyBar, "Lost signal") }, CalmAtEnd: 48, Beginner: 0.88) { SlipsKeepingNotes = 0.94 }),
    };

    /// <summary>The third round of the last boss, where the lights go out as well.</summary>
    public static readonly Gimmick CrowdInTheDark = new(Trick.PaidCrowd, "Paid Crowd", "Hits in a row win the crowd. The lights cut out too!");

    /// <summary>What only the last boss does.</summary>
    public static readonly Gimmick LastStand = new(Trick.Silence, "Silence", "It all goes dark. Only a long streak brings back the light.");

    public static Gimmick GimmickOf(Trick trick) => TheLastSignal.Select(stage => stage.Gimmick!).First(gimmick => gimmick.Trick == trick);
}
