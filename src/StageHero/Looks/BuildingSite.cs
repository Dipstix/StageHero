using static StageHero.Looks.Roughness;

namespace StageHero.Looks;

/// <summary>The Foreman's own floor: concrete that was poured between boards, with rust, and with what is left of the warning paint at the sides.</summary>
internal static class BuildingSite
{
    private const double Length = LaneArt.Length;
    private const int Stripes = 18;

    public static Paint At(double across, double along)
    {
        var light = 34 + (Stains(across, along, 1.7, 2.3, Length, 41) - 0.5) * 24 + (Spots(across, along, 0.07, 0.07, Length, 42) - 0.5) * 5;
        light += (Spots(across, along, 0.06, 5, Length, 43) - 0.5) * 4; // the grain of the boards
        var floor = new Paint(light, light * 0.99, light * 0.95);
        floor = floor.Under(new Paint(41, 32, 26), 0.55 * Step(0.58, 0.75, Stains(across, along, 0.7, 4, Length, 44))); // rust
        floor = Boards(floor, across, along);
        floor = floor.Under(Paint.Grey(15), 0.8 * Pores(across, along));
        return Painted(floor, across, along);
    }

    /// <summary>The lines where one board ended and the next began. They run along the lane, and never across it.</summary>
    private static Paint Boards(Paint floor, double across, double along)
    {
        foreach (var (place, seed) in new[] { (-1.55, 51), (-0.35, 52), (1.05, 53) })
        {
            var line = place + (Spots(0.5, along, 1, 3, Length, seed) - 0.5) * 0.05;
            floor = floor.Under(Paint.Grey(17), 0.7 * Step(0.045, 0.012, Math.Abs(across - line)) * (0.4 + 0.6 * Spots(0.5, along, 1, 1.4, Length, seed + 10)));
        }

        return floor;
    }

    /// <summary>Small holes from the air in the concrete, more in some places than in others.</summary>
    private static double Pores(double across, double along) => Dots(across, along, 0.16, 0.5 * Step(0.35, 0.7, Stains(across, along, 1.5, 2, Length, 62)), Length, 61);

    /// <summary>Slanted stripes at both sides, of which most has worn off.</summary>
    private static Paint Painted(Paint floor, double across, double along)
    {
        var fromSide = LaneArt.HalfWidth - Math.Abs(across);
        if (fromSide > 0.62) return floor;
        var band = Step(0.58, 0.54, fromSide);
        var stays = Step(0.44, 0.56, Stains(across, along, 0.5, 0.8, Length, 71) * 0.6 + Spots(across > 0 ? 9 : 2, along, 3, 5, Length, 72) * 0.45);
        var stripe = along / Length * Stripes + fromSide * 0.75;
        var dark = Step(0.03, 0.0, Math.Abs(stripe - Math.Floor(stripe) - 0.5) - 0.25);
        return floor.Under(new Paint(57, 52, 37).Under(Paint.Grey(20), dark), 0.8 * band * stays);
    }
}
