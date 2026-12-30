using static StageHero.Looks.Marks;
using static StageHero.Looks.Roughness;

namespace StageHero.Looks;

/// <summary>Where the band began: a light slab with a big oil stain, an extension cable under bits of tape, and a guitar that somebody drew with chalk.</summary>
internal static class GarageFloor
{
    private const double Length = LaneArt.Length;

    // The middle, half the size and the seed of each, in the measures of the highway.
    private static readonly (double Across, double Along, double Wide, double Long, int Seed)[] Oil =
    {
        (-1.0, 5.2, 1.35, 3.0, 11), (0.1, 23.4, 0.8, 1.7, 13),
    };

    /// <summary>How far along each strip over the cable is, and its slant.</summary>
    private static readonly (double Along, double Slant)[] Tape = { (1.6, 0.35), (10.4, -0.5), (19.7, 0.6), (28.4, -0.3) };

    /// <summary>One side of the guitar, from the bottom of its body to the end of its neck.</summary>
    private static readonly (double X, double Y)[] Side =
    {
        (0, 0), (0.55, 0.08), (0.98, 0.5), (1.1, 1.15), (0.95, 1.8), (0.66, 2.35), (0.64, 2.75), (0.8, 3.3), (0.74, 3.85), (0.45, 4.2), (0.17, 4.3), (0.17, 7.2), (0.34, 7.45), (0.3, 8.3), (0, 8.4),
    };

    public static Paint At(double across, double along)
    {
        var light = 68 + (Stains(across, along, 2.4, 3.6, Length, 1) - 0.5) * 34 + (Spots(across, along, 0.07, 0.2, Length, 2) - 0.5) * 8;
        var floor = new Paint(light * 0.98, light, light * 1.04);
        floor = floor.Under(Paint.Grey(30), 0.8 * Crack(across, along));
        floor = floor.Under(new Paint(36, 35, 38), 0.62 * Tyres(across, along));
        foreach (var oil in Oil) floor = floor.Under(new Paint(17, 16, 20).Lighter((Stains(across, along, 0.6, 0.8, Length, 3) - 0.5) * 16), 0.93 * Puddle(across, along, oil));
        floor = floor.Under(new Paint(124, 125, 122), Chalk(across, along));
        return UnderCable(floor, across, along);
    }

    private static double Puddle(double across, double along, (double Across, double Along, double Wide, double Long, int Seed) oil)
    {
        var (x, y) = ((across - oil.Across) / oil.Wide, Around(along - oil.Along) / oil.Long);
        var away = Math.Sqrt(x * x + y * y);
        if (away > 1.9) return 0;
        var ragged = away + (Stains(across, along, 0.9, 1.3, Length, oil.Seed) - 0.5) * 1.35; // so that none of them is round
        return Step(1.05, 0.62, ragged);
    }

    private static double Crack(double across, double along)
    {
        var place = 0.4 + (Stains(0.5, along, 1, 4.5, Length, 21) - 0.5) * 3.6;
        var wide = 0.02 + 0.04 * Spots(0.5, along, 1, 1.6, Length, 22);
        return Step(wide + 0.02, wide * 0.4, Math.Abs(across - place)) * Step(0.4, 0.55, Spots(0.5, along, 1, 5, Length, 23)); // it comes and goes
    }

    /// <summary>Two marks of a car that left in a hurry.</summary>
    private static double Tyres(double across, double along)
    {
        var from = Around(along - 30.2);
        if (Math.Abs(from) > 5.6) return 0;
        var turn = across + 0.6 - 0.035 * (from + 4) * (from + 4) * 0.45;
        var tyre = Math.Max(Line(Math.Abs(turn + 0.75), 0.46, 0.05), Line(Math.Abs(turn - 0.75), 0.46, 0.05));
        return tyre * Step(5.6, 3.6, Math.Abs(from)) * (0.6 + 0.4 * Spots(across, along, 0.07, 3, Length, 41));
    }

    private static double Chalk(double across, double along)
    {
        var (x, y) = (across + 0.85, Around(along - 11.4));
        if (y is < -0.3 or > 8.8) return 0;
        x -= 0.09 * (y - 4); // it lies at a slant
        var guitar = Math.Min(Away(Math.Abs(x), y, Side), Math.Abs(Math.Sqrt(x * x + (y - 2.95) * (y - 2.95)) - 0.33) + 0.02);
        var hand = 0.85 + 0.3 * Spots(across, along, 0.3, 0.5, Length, 51);
        return 0.92 * Line(guitar, 0.1 * hand, 0.035) * (0.55 + 0.45 * Step(0.25, 0.5, Spots(across, along, 0.05, 0.09, Length, 52)));
    }

    /// <summary>The cable runs along the right all the way, so there is no end of it that comes by again and again.</summary>
    private static Paint UnderCable(Paint floor, double across, double along)
    {
        const double Thick = 0.21;
        var turn = 2 * Math.PI * along / Length;
        var side = across - (1.4 + 0.45 * Math.Sin(turn * 2 + 0.6) + 0.22 * Math.Sin(turn * 5 + 2.1));
        floor = floor.Under(Paint.Grey(18), 0.7 * Step(0.32, 0.08, Math.Abs(side + 0.07))); // its shadow
        var round = Math.Clamp(1 - Math.Abs(side - 0.02) / (Thick / 2), 0, 1);
        floor = floor.Under(new Paint(50, 28, 15).Under(new Paint(114, 72, 42), round), Line(Math.Abs(side), Thick));

        foreach (var (place, slant) in Tape)
        {
            var (a, b) = (side, Around(along - place) - side * slant);
            var torn = (Spots(b, along, 0.05, 0.05, Length, 31) - 0.5) * 0.12; // the ends are torn off by hand
            var cover = Step(0.82, 0.78, Math.Abs(a) + torn) * Step(0.36, 0.33, Math.Abs(b));
            if (cover <= 0) continue;
            var tape = new Paint(106, 103, 94).Lighter((Stains(across, along, 0.5, 0.2, Length, 32) - 0.5) * 24 + 8 * Step(0.14, 0.02, Math.Abs(side - 0.04)));
            floor = floor.Under(tape, cover * (0.8 + 0.2 * Spots(across, along, 0.3, 0.3, Length, 33)));
        }

        return floor;
    }
}
