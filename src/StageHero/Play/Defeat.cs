namespace StageHero.Play;

/// <summary>
/// How a beaten boss stays down. The game's own move for it ends on their feet, and starts again and again while the results are open.
/// So they fall once, and then look up at the crowd from their knees.
/// </summary>
public static class Defeat
{
    /// <summary>Where the move begins, as a part of its length.</summary>
    public const float From = 0.08f;

    /// <summary>They are down, and their face can be seen.</summary>
    private const float LooksUpAt = 0.45f;

    private const float Sway = 0.03f; // with more, their head goes down
    private const double SwaySeconds = 7;

    /// <param name="since">In seconds, since the move began.</param>
    /// <param name="length">Of the move, in seconds.</param>
    /// <returns>Where they are in the move, or null while it can go on by itself.</returns>
    public static float? PartAt(double since, double length)
    {
        var down = since - (LooksUpAt - From) * length;
        return down < 0 ? null : LooksUpAt + Sway * (float)Math.Sin(down * 2 * Math.PI / SwaySeconds);
    }
}
