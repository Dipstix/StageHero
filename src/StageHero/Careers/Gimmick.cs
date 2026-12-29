namespace StageHero.Careers;

/// <summary>What a boss does to the player during their song.</summary>
public enum Trick
{
    /// <summary>Now and then the notes are dark until they are close.</summary>
    LightsOut,

    /// <summary>Every note is a tap, and they come in faster.</summary>
    FastTaps,

    /// <summary>A bell rings, and then the player has to use Stage Power or lose half of it.</summary>
    LastCall,

    /// <summary>Every note has to be strummed, and now and then everything counts double for the crowd.</summary>
    AllStrums,

    /// <summary>Notes get another one next to them, so there are more chords.</summary>
    ExtraNotes,

    /// <summary>The crowd turns against the player until they hit enough notes in a row. It happens again and again.</summary>
    PaidCrowd,

    /// <summary>Several of the others in rounds, and then <see cref="Silence"/>.</summary>
    Rounds,

    /// <summary>The notes stay dark until the player hits enough of them in a row.</summary>
    Silence,
}

/// <param name="Name">What the boss calls it.</param>
/// <param name="Rule">What the player has to know, in one line.</param>
public sealed record Gimmick(Trick Trick, string Name, string Rule)
{
    /// <summary>What the boss does instead for a player who wants every note as it was written, if this trick changes them.</summary>
    public Gimmick? Instead { get; init; }

    /// <summary>The trick without what it does to the notes themselves. The rest of it stays.</summary>
    public bool KeepsNotes { get; init; }

    /// <summary>How many notes in a row it takes to win over a paid crowd the first time.</summary>
    public static readonly ByLevel NotesForCrowd = new(5, 8, 10, 10);

    /// <summary>The same once it has been paid again.</summary>
    public static readonly ByLevel NotesForPaidAgain = new(7, 11, 15, 15);

    /// <summary>How many notes in a row it takes to end a silence.</summary>
    /// <param name="share">A fair share of the notes that are left.</param>
    public static int NotesForLight(int share) => Math.Clamp(share, 10, 50);
}

/// <summary>Who the player is up against in a song.</summary>
/// <param name="Contender">How they play the song themselves, or null if only their trick is in the way.</param>
public sealed record Boss(string Name, Gimmick Gimmick, Contender? Contender = null);
