namespace StageHero.Careers;

/// <summary>How much the end of a song means.</summary>
public enum MomentSize { Song, Boss, Career }

/// <summary>What the player sees on stage right after their last note.</summary>
/// <param name="Title">The big words.</param>
/// <param name="Detail">A smaller line under them.</param>
public sealed record EndMoment(bool Passed, string Title, string Detail, MomentSize Size = MomentSize.Song)
{
    /// <summary>What else the song brought, such as money in the tip jar, or null.</summary>
    public string? Extra { get; init; }

    /// <summary>How much of that is money, which is counted up. 0 if the song brought none.</summary>
    public int Tips { get; init; }

    /// <summary>How many of the five stars the game gave for this song, or null if they do not matter.</summary>
    public int? Stars { get; init; }

    /// <summary>The score was high enough for the game to make them gold.</summary>
    public bool HasGoldStars { get; init; }

    /// <summary>Every note was hit, and there was no strum too many.</summary>
    public bool IsFullCombo { get; init; }

    /// <summary>The player has just won against a boss. An encore is as big, but nobody lost it.</summary>
    public bool IsBossWin { get; init; }

    /// <summary>The career has just been completed, for the first time on this difficulty.</summary>
    public bool EndsCareer { get; init; }

    /// <summary>The crowd had asked for this song, and got what it wanted.</summary>
    public bool IsRequest => RequestPay > 0;

    /// <summary>What it pays for that, or 0 if it had not asked.</summary>
    public int RequestPay { get; init; }

    /// <summary>The title in one line, or for a boss in two that are about as long, so that the words can be bigger.</summary>
    public IReadOnlyList<string> TitleLines
    {
        get
        {
            var words = Title.Split(' ');
            if (Size != MomentSize.Boss || words.Length < 2) return new[] { Title };
            return Enumerable.Range(1, words.Length - 1)
                .Select(first => new[] { string.Join(' ', words.Take(first)), string.Join(' ', words.Skip(first)) })
                .MinBy(lines => Math.Max(lines[0].Length, lines[1].Length))!;
        }
    }

    /// <summary>How many seconds after the title the smaller line comes.</summary>
    public static double DetailAfter(MomentSize size) => size switch { MomentSize.Career => 1.5, MomentSize.Boss => 0.8, _ => 0 };

    /// <summary>How long it stays up.</summary>
    public double Seconds => Size switch { MomentSize.Career => 8, MomentSize.Boss => 6, _ => 4 };
}
