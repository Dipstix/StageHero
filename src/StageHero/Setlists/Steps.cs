namespace StageHero.Setlists;

/// <summary>Moving through a list with the strum bar.</summary>
internal static class Steps
{
    /// <summary>A fresh strum goes round from one end to the other. Holding the strum bar stops at the end.</summary>
    public static int Move(int place, int step, int count, bool isPress)
    {
        var target = place + step;
        if (target >= 0 && target < count) return target;
        return isPress ? (target + count) % count : place;
    }
}
