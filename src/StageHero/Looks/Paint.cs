namespace StageHero.Looks;

/// <summary>A colour to paint with. Each part goes from 0 to 255, as in a picture.</summary>
public readonly record struct Paint(double Red, double Green, double Blue)
{
    public static Paint Grey(double light) => new(light, light, light);

    /// <param name="part">How much of the other colour covers this one, from 0 to 1.</param>
    public Paint Under(Paint other, double part) =>
        new(Red + (other.Red - Red) * part, Green + (other.Green - Green) * part, Blue + (other.Blue - Blue) * part);

    public Paint Lighter(double by) => new(Red + by, Green + by, Blue + by);
}
