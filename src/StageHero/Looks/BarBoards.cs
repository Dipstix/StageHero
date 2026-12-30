using static StageHero.Looks.Marks;
using static StageHero.Looks.Roughness;

namespace StageHero.Looks;

/// <summary>The floor in front of Lorraine's bar: warm boards with gaps, worn by feet, with nails, scratches and what is left of some drinks.</summary>
internal static class BarBoards
{
    private const double Length = LaneArt.Length;
    private const int Count = 6;

    public static Paint At(double across, double along)
    {
        var place = (across + LaneArt.HalfWidth) / (2 * LaneArt.HalfWidth) * Count;
        var number = (int)Math.Clamp(Math.Floor(place), 0, Count - 1);
        var fromGap = Math.Min(place - number, number + 1 - place) * 2 * LaneArt.HalfWidth / Count;

        // Each row has two boards, and they end in other places than those next to them.
        var end = Length * (0.12 + 0.37 * number % 0.5);
        var (one, other) = (Around(along - end), Around(along - end - Length / 2));
        var fromEnd = Math.Min(Math.Abs(one), Math.Abs(other));
        var board = number * 2 + (one > 0 && one < Length / 2 ? 0 : 1);

        var wave = 0.12 * Math.Sin(2 * Math.PI * along / Length * 3 + board * 1.7) + 0.06 * Math.Sin(2 * Math.PI * along / Length * 7 + board);
        var grain = (Spots(across + wave, along, 0.05, 3.4, Length, 100 + board) - 0.5) * 0.36 + (Spots(across + wave, along, 0.14, 6, Length, 130 + board) - 0.5) * 0.3;
        var tone = 0.98 + (Chance(board, 1, 90) - 0.5) * 0.42 + grain + (Stains(across, along, 1.2, 2.6, Length, 91) - 0.5) * 0.3;
        tone += 0.17 * Step(1.7, 0.3, Math.Abs(across + 0.3 * Math.Sin(2 * Math.PI * along / Length))); // where everybody walks
        tone = Math.Clamp(tone, 0.45, 1.24);
        var wood = new Paint(94 * tone, 64 * tone, 38 * tone);

        wood = wood.Under(new Paint(30, 18, 10), 0.8 * Knot(across, along));
        wood = wood.Under(new Paint(37, 21, 12), 0.6 * Step(0.62, 0.72, Stains(across, along, 1.6, 2.4, Length, 92))); // something was spilled
        wood = wood.Under(new Paint(34, 20, 12), 0.75 * Rings(across, along));
        wood = wood.Under(new Paint(122, 90, 58), 0.7 * Scratches(across, along));
        wood = wood.Under(Paint.Grey(14), 0.85 * Nails(fromGap, fromEnd));
        return wood.Under(new Paint(9, 6, 4), Math.Max(Line(fromGap, 0.085), Line(fromEnd, 0.07)));
    }

    private static double Knot(double across, double along)
    {
        var least = 9.0;
        foreach (var (x, y) in new[] { (-2.1, 9.0), (0.35, 17.2), (1.35, 30.4) }) least = Math.Min(least, Math.Sqrt(Math.Pow((across - x) / 0.14, 2) + Math.Pow(Around(along - y) / 0.4, 2)));
        return Step(1.1, 0.4, least);
    }

    /// <summary>Where wet glasses stood. The rings are thin and dark and never closed, or they would look like frets.</summary>
    private static double Rings(double across, double along)
    {
        var all = 0.0;
        foreach (var (x, y, open) in new[] { (-1.0, 12.6, 0.4), (-0.55, 13.1, 2.4), (1.5, 24.8, 4.0), (-1.75, 33.2, 1.2) })
        {
            var (dx, dy) = (across - x, Around(along - y));
            var away = Math.Sqrt(dx * dx + dy * dy);
            if (away > 0.7) continue;
            var gap = Math.Cos(Math.Atan2(dy, dx) - open);
            all = Math.Max(all, Line(Math.Abs(away - 0.52), 0.06) * Step(0.55, 0.1, gap));
        }

        return all;
    }

    private static double Scratches(double across, double along)
    {
        var least = 9.0;
        foreach (var (x, y, lean, size) in new[] { (0.7, 6.1, 0.35, 1.5), (0.95, 6.5, 0.3, 1.1), (-1.6, 21.3, -0.5, 1.3), (0.2, 27.6, 0.6, 0.9), (-0.4, 35.1, -0.25, 1.7) })
        {
            var from = Around(along - y);
            if (Math.Abs(from) < size) least = Math.Min(least, Math.Abs(across - x - lean * from) + 0.02 * Step(size * 0.6, size, Math.Abs(from)));
        }

        return Line(least, 0.045);
    }

    /// <summary>Two at each end of a board.</summary>
    private static double Nails(double fromGap, double fromEnd) => Step(0.055, 0.025, Math.Sqrt(Math.Pow(fromGap - 0.2, 2) + Math.Pow(fromEnd - 0.22, 2)));
}
