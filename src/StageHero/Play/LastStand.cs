using StageHero.Careers;
using StageHero.Songs;

namespace StageHero.Play;

/// <summary>
/// The way back for a player who has nothing left in a boss battle: enough hits before too many mistakes, and they are up again.
/// It has no clock, so a part of the song without notes takes nothing away.
/// </summary>
public sealed class LastStand
{
    /// <summary>How many mistakes end it.</summary>
    public const int MostSlips = 10;

    /// <summary>Mistakes do not count for this long, because the player has only just got their frets back.</summary>
    public const double BreathSeconds = 1;

    /// <summary>The boss leaves the player alone for this long after it.</summary>
    public const double CalmSeconds = 3;

    /// <summary>Whoever gets back to here may have another one.</summary>
    public const double EarnedAt = 0.5;

    private static readonly ByLevel Hits = new(5, 6, 8, 10);

    private readonly double _from;
    private int _slips;

    public LastStand(Level level, double time)
    {
        _from = time;
        Needed = (int)Hits[level];
    }

    public int Needed { get; }

    public int Done { get; private set; }

    /// <summary>How many mistakes they can still make, and one more ends it.</summary>
    public int Left => MostSlips - _slips - 1;

    /// <summary>What is said when it begins.</summary>
    public string Rule => $"Hit {Needed} notes to get back up!";

    /// <summary>What was played since last time. A hit counts before a mistake.</summary>
    /// <returns>True if they are up again, false if it is over, or null if it goes on.</returns>
    public bool? Follow(int hits, int slips, double time)
    {
        Done = Math.Min(Needed, Done + Math.Max(0, hits));
        if (Done == Needed) return true;
        if (time - _from >= BreathSeconds) _slips = Math.Min(MostSlips, _slips + Math.Max(0, slips));
        return _slips == MostSlips ? false : null;
    }
}
