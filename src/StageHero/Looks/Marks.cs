using static StageHero.Looks.Roughness;

namespace StageHero.Looks;

/// <summary>Lines and letters to put on a floor. All sizes are in the measures of the highway, and more of "along" is further away.</summary>
internal static class Marks
{
    // Each letter is in a box of 1 by 1, from the left and from below. A line goes on until the next empty place.
    private static readonly Dictionary<char, (double X, double Y)[][]> Letters = new()
    {
        ['A'] = new[] { new[] { (0.0, 0.0), (0.5, 1.0), (1.0, 0.0) }, new[] { (0.2, 0.36), (0.8, 0.36) } },
        ['G'] = new[] { new[] { (1.0, 0.82), (0.8, 1.0), (0.2, 1.0), (0.0, 0.8), (0.0, 0.2), (0.2, 0.0), (0.8, 0.0), (1.0, 0.2), (1.0, 0.45), (0.55, 0.45) } },
        ['I'] = new[] { new[] { (0.5, 0.0), (0.5, 1.0) } },
        ['L'] = new[] { new[] { (0.0, 1.0), (0.0, 0.0), (0.95, 0.0) } },
        ['N'] = new[] { new[] { (0.0, 0.0), (0.0, 1.0), (1.0, 0.0), (1.0, 1.0) } },
        ['O'] = new[] { new[] { (0.2, 0.0), (0.8, 0.0), (1.0, 0.2), (1.0, 0.8), (0.8, 1.0), (0.2, 1.0), (0.0, 0.8), (0.0, 0.2), (0.2, 0.0) } },
        ['S'] = new[] { new[] { (1.0, 0.82), (0.8, 1.0), (0.2, 1.0), (0.0, 0.8), (0.0, 0.68), (0.2, 0.52), (0.8, 0.48), (1.0, 0.32), (1.0, 0.2), (0.8, 0.0), (0.2, 0.0), (0.0, 0.18) } },
        ['0'] = new[] { new[] { (0.2, 0.0), (0.8, 0.0), (1.0, 0.2), (1.0, 0.8), (0.8, 1.0), (0.2, 1.0), (0.0, 0.8), (0.0, 0.2), (0.2, 0.0) } },
        ['4'] = new[] { new[] { (0.75, 0.0), (0.75, 1.0), (0.0, 0.3), (1.0, 0.3) } },
        ['7'] = new[] { new[] { (0.0, 1.0), (1.0, 1.0), (0.4, 0.0) } },
    };

    /// <summary>The short way from one place to another on a floor that goes round.</summary>
    public static double Around(double away) => away - LaneArt.Length * Math.Round(away / LaneArt.Length);

    /// <summary>1 on a line and 0 next to it, with a soft side.</summary>
    /// <param name="away">How far it is to the middle of the line.</param>
    public static double Line(double away, double wide, double soft = 0.02) => Step(wide / 2 + soft, wide / 2 - soft, away);

    /// <summary>How far a place is from the nearest of these lines.</summary>
    public static double Away(double x, double y, IReadOnlyList<(double X, double Y)> points)
    {
        var least = double.MaxValue;
        for (var i = 1; i < points.Count; i++)
        {
            var ((ax, ay), (bx, by)) = (points[i - 1], points[i]);
            var (dx, dy) = (bx - ax, by - ay);
            var part = Math.Clamp(((x - ax) * dx + (y - ay) * dy) / (dx * dx + dy * dy), 0, 1);
            var (ox, oy) = (x - ax - part * dx, y - ay - part * dy);
            least = Math.Min(least, ox * ox + oy * oy);
        }

        return Math.Sqrt(least);
    }

    /// <summary>1 on a word and 0 next to it.</summary>
    /// <param name="across">From the middle of the word.</param>
    /// <param name="along">From the bottom of the word.</param>
    /// <param name="letter">How wide and long each one is, and how far the next one is from it.</param>
    /// <param name="wide">How thick the lines are.</param>
    public static double Word(string word, double across, double along, (double Wide, double Long, double Next) letter, double wide)
    {
        if (along < -wide || along > letter.Long + wide) return 0;
        var start = across + (word.Length * letter.Next - (letter.Next - letter.Wide)) / 2;
        var number = (int)Math.Floor((start + (letter.Next - letter.Wide) / 2) / letter.Next);
        if (number < 0 || number >= word.Length || !Letters.TryGetValue(word[number], out var lines)) return 0;
        var (x, y) = (start - number * letter.Next, along);
        return Line(lines.Min(line => Away(x, y, line.Select(point => (point.X * letter.Wide, point.Y * letter.Long)).ToArray())), wide);
    }
}
