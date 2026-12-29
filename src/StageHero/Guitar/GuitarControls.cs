namespace StageHero.Guitar;

/// <summary>The guitar controls the test covers. The five frets use the same bits as the game's own fret mask.</summary>
[Flags]
public enum GuitarControls
{
    None = 0,
    Green = 1,
    Red = 2,
    Yellow = 4,
    Blue = 8,
    Orange = 16,
    StrumUp = 32,
    StrumDown = 64,
    Whammy = 128,
    Tilt = 256,
    All = 511,
}

/// <summary>What the guitar reads at one moment: the frets and strum directions held, and the two moving parts.</summary>
public readonly record struct GuitarReading(GuitarControls Held, float Whammy, float Tilt);

public static class GuitarControlNames
{
    private static readonly (GuitarControls Control, string Name)[] Names =
    {
        (GuitarControls.Green, "Green"),
        (GuitarControls.Red, "Red"),
        (GuitarControls.Yellow, "Yellow"),
        (GuitarControls.Blue, "Blue"),
        (GuitarControls.Orange, "Orange"),
        (GuitarControls.StrumUp, "Strum up"),
        (GuitarControls.StrumDown, "Strum down"),
        (GuitarControls.Whammy, "Whammy"),
        (GuitarControls.Tilt, "Tilt"),
    };

    /// <summary>For example "Orange, Tilt".</summary>
    public static string List(GuitarControls controls) =>
        string.Join(", ", Names.Where(entry => controls.HasFlag(entry.Control)).Select(entry => entry.Name));
}
