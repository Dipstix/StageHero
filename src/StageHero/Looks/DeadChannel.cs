using static StageHero.Looks.Marks;
using static StageHero.Looks.Roughness;

namespace StageHero.Looks;

/// <summary>
/// A television that has lost its picture. The noise is long and soft on purpose: the lane moves past quickly, and fine dots would flicker.
/// </summary>
internal static class DeadChannel
{
    private const double Length = LaneArt.Length;

    // The usual bars of a test picture, but as dull as an old screen shows them.
    private static readonly Paint[] Bars = { new(84, 86, 88), new(84, 80, 50), new(48, 78, 84), new(50, 76, 54), new(80, 52, 82), new(84, 50, 52), new(46, 50, 86) };

    public static Paint At(double across, double along)
    {
        across += Tear(along);
        var picture = new Paint(44, 53, 68);
        picture = picture.Under(BarsAt(across), 0.8 * Between(along, 20.5, 30.5));
        picture = picture.Lighter(13 * Math.Sin(2 * Math.PI * along / Length * 3 + 0.9)); // broad bands that roll through the picture
        var noise = (Spots(across, along, 0.09, 0.55, Length, 81) - 0.5) * 42 + (Spots(across, along, 0.3, 1.1, Length, 82) - 0.5) * 26;
        picture = picture.Lighter(noise);

        // The message is in a box, and also torn. It hangs at a slant, or the feet of its letters would be a line across like a beat.
        var (x, y) = (across, Around(along - 6.5) + 0.13 * across);
        var box = Step(2.16, 2.12, Math.Abs(x)) * Step(2.5, 2.46, Math.Abs(y));
        if (box <= 0) return picture;
        picture = picture.Under(new Paint(17, 23, 46).Lighter(noise * 0.18), 0.94 * box);
        return picture.Under(new Paint(118, 124, 128).Lighter(noise * 0.12), Word("NO", x, y - 0.25, (0.62, 1.75, 0.92), 0.17) + Word("SIGNAL", x, y + 1.95, (0.46, 1.75, 0.66), 0.15));
    }

    private static Paint BarsAt(double across)
    {
        var place = (across + LaneArt.HalfWidth) / (2 * LaneArt.HalfWidth) * Bars.Length;
        var number = (int)Math.Clamp(Math.Floor(place), 0, Bars.Length - 1);
        var next = Math.Min(number + 1, Bars.Length - 1);
        return Bars[number].Under(Bars[next], Step(0.94, 1, place - number));
    }

    /// <summary>How far the picture is pushed aside. It leans over more and more, and then jumps back.</summary>
    private static double Tear(double along)
    {
        var push = 0.05 * Math.Sin(2 * Math.PI * along / Length * 4);
        foreach (var (place, size, far) in new[] { (8.75, 0.55, 0.4), (3.4, 0.9, -0.5), (13.2, 2.4, -0.9), (24.5, 1.6, 0.8), (28.2, 0.9, -0.6), (34, 2.2, 0.7) })
        {
            var y = Around(along - place);
            if (Math.Abs(y) < size) push += far * Step(-size, size * 0.8, y) * Step(size, size * 0.86, y);
        }

        return push;
    }

    private static double Between(double along, double from, double to) => Step(from - 0.15, from + 0.15, along) * Step(to + 0.15, to - 0.15, along);
}
