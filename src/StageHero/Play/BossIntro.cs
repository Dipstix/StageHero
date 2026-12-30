using StageHero.Careers;

namespace StageHero.Play;

/// <summary>What the player is told about a boss before the song.</summary>
/// <param name="Line">What the boss says, or who they are if they say nothing.</param>
/// <param name="Rule">What makes this battle different.</param>
/// <param name="Trick">What the boss does, for the sound that goes with it.</param>
public sealed record IntroCard(string Place, string Boss, string Line, string RuleName, string Rule, Trick? Trick = null)
{
    /// <param name="rematch">What the boss says to somebody they have met, or null for their first dare.</param>
    public static IntroCard? For(int stage, string word, StageStory story, string? rematch = null)
    {
        if (story.BossName is not { } boss || (story.Contender is null && story.Rival is null)) return null;
        var line = (rematch ?? story.Taunt) is { } words ? BossLines.Quote(words) : story.About;
        var (name, rule) = story.Gimmick is { } gimmick ? (gimmick.Name, gimmick.Rule) : ("Guitar battle", "Stage Power phrases give attacks. Tilt to send them!");
        return new(story.Title == "" ? $"{word} {stage}" : $"{word} {stage}: {story.Title}", boss, line, name, rule, story.Gimmick?.Trick);
    }
}

/// <summary>
/// The boss is introduced before the song: first the room, then the boss, what they say and what they do. The game lets every song
/// begin two seconds before its music, and for this it begins earlier.
/// </summary>
public sealed class BossIntro
{
    /// <summary>When the game begins a song, in seconds of the song. From then on everything is as always.</summary>
    public const double UsualStart = -2;

    public const double Seconds = 6.5;

    /// <summary>When the intro begins, in seconds of the song.</summary>
    public const double Start = UsualStart - Seconds;

    /// <summary>When the boss comes into the picture, and what is said about them after that, in seconds of the intro.</summary>
    public const double NameAt = 1.2, LineAt = 2.1, RuleAt = 3.2;

    /// <summary>When they look the player in the eye, because it is about to begin.</summary>
    public const double DareAt = 5.1;

    /// <summary>How far the game goes back after a pause, and a little more. So the song can be at a time before the intro.</summary>
    private const double Rewind = 4;

    private IntroCard? _introduced;
    private bool _isSkipped;

    /// <summary>Who is introduced, or null if this song has no intro.</summary>
    public IntroCard? Card { get; private set; }

    /// <summary>A song is about to be set up. Whoever tries again has already met the boss.</summary>
    /// <returns>Whether the song has to begin earlier.</returns>
    public bool Begin(IntroCard? card)
    {
        Card = ReferenceEquals(card, _introduced) ? null : card;
        _introduced = card;
        _isSkipped = false;
        return Card is not null;
    }

    /// <summary>Another song is chosen, or the same one again from the list.</summary>
    public void Forget() => (Card, _introduced) = (null, null);

    public void Skip() => _isSkipped = true;

    /// <summary>For how many seconds the intro has been on, or null if it is not.</summary>
    /// <param name="time">In seconds of the song.</param>
    public double? AgeAt(double time) => Card is not null && !_isSkipped && time is >= Start - Rewind and < UsualStart ? Math.Max(0, time - Start) : null;
}
