using static StageHero.Looks.Roughness;

namespace StageHero.Looks;

/// <summary>Where the band began: a floor with oil stains, and a cable that is held down with bits of old tape.</summary>
internal static class GarageFloor
{
    private const double Length = LaneArt.Length;

    // The middle, half the size and the turn of each, in the measures of the highway.
    private static readonly (double Across, double Along, double Wide, double Long, int Seed)[] Oil =
    {
        (-1.2, 4.2, 0.75, 1.7, 11), (0.5, 15.5, 0.55, 1.2, 12), (-0.4, 25.2, 0.9, 2.1, 13), (-1.9, 33.6, 0.5, 1.3, 14),
    };

    /// <summary>How far along each strip over the cable is, and its slant.</summary>
    private static readonly (double Along, double Slant)[] Tape = { (1.6, 0.35), (7.9, -0.5), (13.3, 0.25), (19.7, 0.6), (26.8, -0.3), (31.9, 0.45) };

    public static Paint At(double across, double along)
    {
        var light = 30 + (Stains(across, along, 2.4, 3.6, Length, 1) - 0.5) * 24 + (Spots(across, along, 0.07, 0.07, Length, 2) - 0.5) * 5;
        light += 9 * Scuffs(across, along);
        var floor = new Paint(light * 0.99, light, light * 1.03);
        floor = floor.Under(Paint.Grey(13), 0.75 * Crack(across, along));
        foreach (var oil in Oil) floor = floor.Under(new Paint(12, 12, 13.5).Lighter((Stains(across, along, 0.6, 0.8, Length, 3) - 0.5) * 10), 0.68 * Puddle(across, along, oil));
        floor = floor.Under(Paint.Grey(14), 0.55 * Dots(across, along, 0.17, 0.35 * Step(0.5, 0.75, Stains(across, along, 1.6, 2.4, Length, 8)), Length, 4)); // drops
        return UnderCable(floor, across, along);
    }

    /// <summary>Where amps and cases were pushed over the floor. The marks lie along the lane, at a small slant.</summary>
    private static double Scuffs(double across, double along)
    {
        var slanted = across + 0.12 * Math.Sin(2 * Math.PI * along / Length * 3);
        var thin = Step(0.72, 0.92, Spots(slanted, along, 0.05, 2.2, Length, 5));
        return thin * Step(0.45, 0.65, Stains(across, along, 1.2, 2.6, Length, 6));
    }

    private static double Puddle(double across, double along, (double Across, double Along, double Wide, double Long, int Seed) oil)
    {
        var away = Math.Sqrt(Square((across - oil.Across) / oil.Wide) + Square(Around(along - oil.Along) / oil.Long));
        if (away > 1.9) return 0;
        var ragged = away + (Stains(across, along, 0.9, 1.3, Length, oil.Seed) - 0.5) * 2.2; // so that none of them is round
        return Step(1.05, 0.55, ragged);
    }

    private static double Crack(double across, double along)
    {
        var place = 0.9 + (Stains(0.5, along, 1, 4.5, Length, 21) - 0.5) * 3.4;
        var wide = 0.012 + 0.03 * Spots(0.5, along, 1, 1.6, Length, 22);
        return Step(wide + 0.02, wide * 0.4, Math.Abs(across - place)) * Step(0.35, 0.55, Spots(0.5, along, 1, 5, Length, 23)); // it comes and goes
    }

    /// <summary>The cable runs along the right all the way, so there is no end of it that comes by again and again.</summary>
    private static Paint UnderCable(Paint floor, double across, double along)
    {
        const double Thick = 0.075;
        var turn = 2 * Math.PI * along / Length;
        var side = across - (1.55 + 0.42 * Math.Sin(turn * 2 + 0.6) + 0.2 * Math.Sin(turn * 5 + 2.1));
        floor = floor.Under(Paint.Grey(9), 0.6 * Step(0.24, 0.05, Math.Abs(side + 0.05))); // its shadow
        floor = floor.Under(Paint.Grey(14), Step(Thick + 0.02, Thick - 0.015, Math.Abs(side)));
        floor = floor.Under(new Paint(43, 44, 47), 0.8 * Step(0.03, 0.005, Math.Abs(side - 0.022)));

        foreach (var (place, slant) in Tape)
        {
            var (a, b) = (side, Around(along - place) - side * slant);
            var torn = (Spots(b, along, 0.05, 0.05, Length, 31) - 0.5) * 0.1; // the ends are torn off by hand
            var cover = Step(0.62, 0.59, Math.Abs(a) + torn) * Step(0.21, 0.19, Math.Abs(b));
            if (cover <= 0) continue;
            var tape = new Paint(47, 46.5, 45).Lighter((Stains(across, along, 0.5, 0.12, Length, 32) - 0.5) * 12 + 6 * Step(0.1, 0.02, Math.Abs(side - 0.03)));
            floor = floor.Under(tape, cover * (0.78 + 0.2 * Spots(across, along, 0.3, 0.3, Length, 33)));
        }

        return floor;
    }

    /// <summary>The short way from one place to another on a floor that goes round.</summary>
    private static double Around(double away) => away - Length * Math.Round(away / Length);

    private static double Square(double value) => value * value;
}
