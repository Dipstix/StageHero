using static StageHero.Looks.Marks;
using static StageHero.Looks.Roughness;

namespace StageHero.Looks;

/// <summary>The Foreman's own floor: pale concrete between two bands of warning paint, with the tracks of a digger and the number of the floor.</summary>
internal static class BuildingSite
{
    private const double Length = LaneArt.Length;
    private const int Stripes = 8; // wide ones, or the edges of the lane would flicker in a fast song

    public static Paint At(double across, double along)
    {
        var light = 71 + (Stains(across, along, 1.7, 2.3, Length, 41) - 0.5) * 34 + (Spots(across, along, 0.07, 0.2, Length, 42) - 0.5) * 7;
        light += (Spots(across, along, 0.06, 5, Length, 43) - 0.5) * 8; // the grain of the boards that it was poured between
        var floor = new Paint(light, light * 0.98, light * 0.93);
        floor = Boards(floor, across, along);
        floor = floor.Under(Paint.Grey(28), 0.8 * Dots(across, along, 0.16, 0.45 * Step(0.35, 0.7, Stains(across, along, 1.5, 2, Length, 62)), Length, 61)); // small holes from air
        floor = floor.Under(new Paint(34, 31, 28), 0.62 * Tracks(across, along));
        floor = floor.Under(new Paint(120, 118, 110), 0.85 * Number(across, along));
        return Painted(floor, across, along);
    }

    /// <summary>The lines where one board ended and the next began. They run along the lane, and never across it.</summary>
    private static Paint Boards(Paint floor, double across, double along)
    {
        foreach (var (place, seed) in new[] { (-0.9, 51), (0.85, 53) })
        {
            var line = place + (Spots(0.5, along, 1, 3, Length, seed) - 0.5) * 0.05;
            floor = floor.Under(Paint.Grey(30), 0.8 * Line(Math.Abs(across - line), 0.06) * (0.4 + 0.6 * Spots(0.5, along, 1, 1.4, Length, seed + 10)));
        }

        return floor;
    }

    /// <summary>Two tracks with a big tread, that wander a little.</summary>
    private static double Tracks(double across, double along)
    {
        var turn = 2 * Math.PI * along / Length;
        var middle = across - 0.22 * Math.Sin(turn + 1) - 0.1 * Math.Sin(turn * 3);
        var side = Math.Abs(Math.Abs(middle) - 0.95);
        if (side > 0.42) return 0;
        var tread = along / Length * 40 + side * 1.1; // slanted ribs, so that they are not lines across
        var rib = Step(0.32, 0.22, Math.Abs(tread - Math.Floor(tread) - 0.5));
        return Step(0.4, 0.36, side) * rib * Step(0.3, 0.6, Stains(across, along, 1, 3, Length, 45));
    }

    /// <summary>Sprayed on with a stencil, so that there are bridges in it.</summary>
    private static double Number(double across, double along)
    {
        var slant = 0.1 * across; // straight ones would have lines across like a beat
        var y = Around(along - 13) + slant;
        var word = y > -1 && y < 6 ? "04" : "07";
        if (word == "07") y = Around(along - 31) - slant;
        var paint = Word(word, across, y, (1.05, 3.4, 1.55), 0.34);
        var bridge = Step(0.05, 0.11, Math.Abs(y - 1.75));
        return paint * bridge * (0.35 + 0.65 * Step(0.36, 0.5, Stains(across, along, 0.5, 0.9, Length, 46)));
    }

    /// <summary>Slanted stripes at both sides, of which some has worn off.</summary>
    private static Paint Painted(Paint floor, double across, double along)
    {
        var fromSide = LaneArt.HalfWidth - Math.Abs(across);
        if (fromSide > 0.68) return floor;
        var band = Step(0.64, 0.6, fromSide);
        var stays = Step(0.3, 0.42, Stains(across, along, 0.35, 0.8, Length, 71));
        var stripe = along / Length * Stripes + fromSide * 0.4;
        var dark = Step(0.02, 0, Math.Abs(stripe - Math.Floor(stripe) - 0.5) - 0.25);
        return floor.Under(new Paint(122, 97, 30).Under(Paint.Grey(17), dark), (0.12 + 0.85 * stays) * band);
    }
}
