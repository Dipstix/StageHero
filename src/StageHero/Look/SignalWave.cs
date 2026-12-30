namespace StageHero.Look;

/// <summary>The form of the mod's radio signal, for everything that draws it.</summary>
public static class SignalWave
{
    /// <summary>How tall a bar of the moving signal is, from 0 to 1.</summary>
    /// <param name="place">Where the bar is, from 0 at one end to 1 at the other.</param>
    public static double Height(double place, double time)
    {
        var middle = Math.Sin(place * Math.PI); // strongest in the middle, nothing at the ends
        return middle * middle * Swing(place, time);
    }

    /// <summary>The same for a signal without ends. It is never less than 0.35.</summary>
    public static double Swing(double place, double time)
    {
        var waves = 0.5 * Math.Sin(place * 23 + time * 7) + 0.3 * Math.Sin(place * 57 - time * 11) + 0.2 * Math.Sin(place * 91 + time * 17);
        return 0.35 + 0.65 * Math.Abs(waves);
    }
}
