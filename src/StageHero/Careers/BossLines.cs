namespace StageHero.Careers;

using StageHero.Songs; // in here because the game has a namespace called Song, which would win over ours

/// <summary>What a boss says apart from their first dare, which is <see cref="StageStory.Taunt"/>.</summary>
/// <param name="Wins">When the player has lost to them.</param>
/// <param name="Loses">When the player has beaten them.</param>
/// <param name="Rematches">Instead of the first dare, once they have met the player. They take turns, so there are at least three.</param>
/// <param name="NoteFrom">Where the player finds a note of theirs, or null if they send none.</param>
/// <param name="Notes">One for after every third song of their stage, until the boss opens.</param>
public sealed record BossLines(string Wins, string Loses, IReadOnlyList<string> Rematches, string? NoteFrom = null, params string[] Notes)
{
    /// <summary>After how many songs there is another note.</summary>
    public const int SongsForNote = 3;

    /// <summary>The next of the lines for a rematch, or null if they have not met yet.</summary>
    /// <param name="timesMet">How often they have met before, on all difficulties.</param>
    public string? Rematch(int timesMet) => timesMet < 1 || Rematches.Count == 0 ? null : Rematches[(timesMet - 1) % Rematches.Count];

    /// <summary>As the player reads it.</summary>
    public static string Quote(string line) => $"\"{line}\"";
}

/// <summary>A few words that a boss sends to the player between two songs.</summary>
/// <param name="From">Where the player finds it.</param>
public sealed record BossNote(Level Level, int Stage, string From, string Text);

/// <summary>The lines of the bosses of The Last Signal. Like everybody in the story they have no pronouns.</summary>
public static class BossVoices
{
    public static readonly BossLines Keith = new(
        Wins: "Zero decibels. I'm having that framed.",
        Loses: "My foot was only tapping in protest.",
        new[] { "Back again? I've found the other plug.", "I brought earplugs. For the meter.", "I called the police. They wanted tickets." },
        "A note under your door",
        "21:04, tuning. 21:09, still tuning. I have all night.",
        "That last song was too loud. And too short.");

    public static readonly BossLines Kickflip = new(
        Wins: "Relax. I'll blur your face in the video.",
        Loses: "I meant to land like that.",
        new[] { "Take two! This time the camera's charged.", "New trick today. I call it You Losing.", "Be nice. My gran is in the front row." },
        "A message on your phone",
        "Watched your last song at double speed. Still slow!",
        "People keep asking who you are. I said my roadie.");

    public static readonly BossLines Lorraine = new(
        Wins: "Chairs up. Next on stage: the mop.",
        Loses: "One more, then. Nobody tell the bell.",
        new[] { "New bell. Same ending.", "The usual? Half a song, then home.", "Your tab is still open. So is the door." },
        "On the back of a coaster",
        "Heard you're on your way. I've oiled the bell.",
        "The regulars ask for you by name. The wrong name.");

    public static readonly BossLines Foreman = new(
        Wins: "I measured twice. You got cut once.",
        Loses: "Hm. That was up to code.",
        new[] { "Break's over. It was four minutes too long.", "I found a loose screw. It's in your solo.", "Sign in at the gate. Signing out is harder." },
        "A notice on your amp",
        "Inspected your amp. It hums unplugged. I put up a sign.",
        "Your last song finished on time. I had to sit down.");

    public static readonly BossLines Choirmaster = new(
        Wins: "And now, a minute of silence. For your amp.",
        Loses: "Traitors. Lovely harmonies, but traitors.",
        new[] { "From the top, everyone. The scary version.", "We wrote a new verse. It's about you.", "The altos had an idea. I'm sorry in advance." },
        "On a page of sheet music",
        "We rehearsed your song in whispers. It broke a window.",
        "Someone hums your songs in rehearsal. I count sixty.");

    public static readonly BossLines Goldie = new(
        Wins: "Don't clap. I pay people for that.",
        Loses: "Can I return an arena? I kept the receipt.",
        new[] { "My lawyers are here. One plays tambourine.", "New offer: the same money, but louder.", "I own the echo in here. Please don't use it." },
        "A letter with gold edges",
        "My lawyer liked your last song. I have a new lawyer.",
        "I tried to buy your fans. They said no. What is no?");

    public static readonly BossLines Headliner = new(
        Wins: "Quiet. That makes a thousand and one.",
        Loses: "In a thousand worlds, nobody ever clapped.",
        new[] { "We flew nine galaxies. There was no parking.", "We have practiced. It took four moons.", "You again. We told the stars to sit down." },
        "From your amp, which is off",
        "Testing, testing. We have tested a thousand worlds.",
        "We tried to call you. Every phone on Earth answered.");
}
