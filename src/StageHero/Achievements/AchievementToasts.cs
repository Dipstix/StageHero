namespace StageHero.Achievements;

/// <summary>What one small message at the top of the screen says.</summary>
/// <param name="Kind">The small line above the name.</param>
public sealed record Toast(string Kind, string Name, string About);

/// <summary>
/// Shows new achievements one after another. They wait while the player has notes to hit, so they never lie over a song that is
/// being played, and nothing is missed if the game stands still for a moment.
/// </summary>
public sealed class AchievementToasts
{
    /// <summary>How long one takes to come, and to go.</summary>
    public const double SlideSeconds = 0.35;

    /// <summary>If there are more at once, the last one sums up the rest.</summary>
    public const int MostAtOnce = 3;

    private const double Seconds = 4.5, SecondsIfMoreWait = 3.2, Gap = 0.2;
    private const double LongestStep = 0.1; // while the game loads, a frame can take seconds that nobody sees

    private readonly Queue<Toast> _waiting = new();
    private double _wait;
    private double _length; // of the one on the screen

    /// <summary>The one on the screen, or null.</summary>
    public Toast? Now { get; private set; }

    /// <summary>For how many seconds it has been there.</summary>
    public double Age { get; private set; }

    public bool IsEmpty => Now is null && _waiting.Count == 0;

    /// <summary>How much of it has come in, from 0 to 1. At the end it goes back to 0.</summary>
    public double Shown => Now is null ? 0 : Math.Clamp(Math.Min(Age, _length - Age) / SlideSeconds, 0, 1);

    /// <param name="after">How many seconds something else still needs the player's eyes.</param>
    public void Add(IReadOnlyList<Achievement> fresh, double after = 0)
    {
        if (fresh.Count == 0) return;
        _wait = Math.Max(_wait, after);
        var alone = fresh.Count > MostAtOnce ? MostAtOnce - 1 : fresh.Count;
        foreach (var each in fresh.Take(alone)) _waiting.Enqueue(new Toast("Achievement unlocked", each.Name, each.About));
        if (fresh.Count > alone) _waiting.Enqueue(new Toast("Achievements unlocked", $"And {fresh.Count - alone} more", "See them all on the page with your achievements."));
    }

    /// <summary>Call this every frame.</summary>
    /// <param name="step">Seconds since the last one.</param>
    /// <param name="mayCome">False while the player is busy. One that is there already stays until its end.</param>
    /// <returns>True if one has just come.</returns>
    public bool Update(double step, bool mayCome)
    {
        step = Math.Min(step, LongestStep);
        if (Now is not null)
        {
            Age += step;
            if (Age < _length) return false;
            (Now, _wait) = (null, Math.Max(_wait, Gap));
            return false;
        }

        if (!mayCome || _waiting.Count == 0) return false;
        _wait -= step;
        if (_wait > 0) return false;
        (Now, Age, _wait) = (_waiting.Dequeue(), 0, 0);
        _length = _waiting.Count > 0 ? SecondsIfMoreWait : Seconds;
        return true;
    }
}
