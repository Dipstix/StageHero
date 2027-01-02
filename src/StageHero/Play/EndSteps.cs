using StageHero.Careers;

namespace StageHero.Play;

/// <summary>
/// What comes when in the moment at the end of a song: after the words the stars, one by one, then the sign of a full combo, and then the tips are counted. All of it
/// is there long before the moment goes, so it never takes longer than it would without.
/// </summary>
public static class EndSteps
{
    public const int MostStars = 5;

    /// <summary>How long a star takes to land.</summary>
    public const double LandSeconds = 0.16;

    private const double TipsSeconds = 0.8;
    private const double Pause = 0.3;

    /// <summary>When a star begins to fall, in seconds after the words.</summary>
    /// <param name="star">From 0.</param>
    public static double StarAt(MomentSize size, int star) => size switch { MomentSize.Career => 2.1 + 0.32 * star, MomentSize.Boss => 1.3 + 0.27 * star, _ => 0.5 + 0.22 * star };

    /// <summary>When the sign of a full combo begins to fall, if there is one.</summary>
    public static double FullComboAt(EndMoment moment) => StarAt(moment.Size, Math.Max(0, (moment.Stars ?? 0) - 1)) + LandSeconds + 0.25;

    /// <summary>When all stars turn to gold: as the fifth one lands if the score was high enough, or else as the sign of a full combo does. Null if they stay blue.</summary>
    public static double? GoldAt(EndMoment moment) =>
        moment.HasGoldStars ? StarAt(moment.Size, MostStars - 1) + LandSeconds : moment.IsFullCombo ? FullComboAt(moment) + LandSeconds : null;

    /// <summary>When the first of the tips falls into the jar.</summary>
    public static double TipsAt(EndMoment moment) =>
        moment.IsFullCombo ? FullComboAt(moment) + LandSeconds + Pause
        : moment.Stars is { } stars ? StarAt(moment.Size, Math.Max(0, stars - 1)) + LandSeconds + Pause : EndMoment.DetailAfter(moment.Size) + Pause;

    /// <summary>How many dollars have been counted.</summary>
    public static int TipsNow(EndMoment moment, double age) => (int)Math.Round(moment.Tips * Math.Clamp((age - TipsAt(moment)) / TipsSeconds, 0, 1));

    /// <summary>Nothing more comes after this.</summary>
    public static double AllThereAt(EndMoment moment) => TipsAt(moment) + (moment.Tips > 0 ? TipsSeconds : 0);

    /// <summary>The sounds that begin between two moments. What the player has skipped stays silent.</summary>
    public static IEnumerable<EndCue> Between(EndMoment moment, double before, double age)
    {
        const double late = 0.25;
        for (var i = 0; i < Math.Min(moment.Stars ?? 0, MostStars); i++) if (Passes(StarAt(moment.Size, i) + LandSeconds)) yield return new EndCue(EndCueKind.Star, i);
        if (moment.IsFullCombo && Passes(FullComboAt(moment) + LandSeconds)) yield return new EndCue(EndCueKind.FullCombo, 0);
        if (moment.Tips > 0 && Passes(TipsAt(moment))) yield return new EndCue(EndCueKind.Tips, 0);

        bool Passes(double at) => before < at && age >= at && age - at < late;
    }
}

public enum EndCueKind { Star, FullCombo, Tips }

/// <param name="Number">Which star, from 0.</param>
public readonly record struct EndCue(EndCueKind Kind, int Number);
