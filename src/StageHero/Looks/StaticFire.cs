using static StageHero.Looks.Roughness;

namespace StageHero.Looks;

/// <summary>
/// Blue static fire: flames burn from the player's end up the lane, violet outside and pale inside, with bits of static that fly off them. When Stage
/// Power starts they roar up the whole lane once, and after that they flare up on every pulse.
/// </summary>
/// <remarks>The palest part is under the frets and behind them, because notes have to be read before they get there.</remarks>
internal static class StaticFire
{
    private const double Length = LaneArt.Length; // after this the static repeats
    private const double Sway = 1.5; // how fast the flames lick. Faster ones would flicker.
    private const double Soft = 0.05; // how soft the side of a flame is
    private const double Rising = 5; // how far the static flies in a second

    private static readonly Paint Night = new(9, 6, 28), Violet = new(74, 34, 160), Blue = new(44, 104, 228), Pale = new(112, 160, 222);

    /// <summary>Each flame has a place, a height and a width, and its own time. The tall ones are behind the short ones.</summary>
    private static readonly (double Across, double Tall, double Wide, double Turn)[] Flames =
    {
        (-1.55, 1.0, 0.62, 0.4), (-0.35, 0.86, 0.6, 2.9), (0.75, 1.08, 0.64, 5.1), (1.75, 0.8, 0.52, 1.7),
        (-2.0, 0.55, 0.42, 3.6), (-0.95, 0.6, 0.5, 5.8), (0.2, 0.52, 0.5, 1.1), (1.25, 0.58, 0.48, 4.2), (2.1, 0.42, 0.34, 0.2),
    };

    public static void Draw(double ahead, PowerMoment moment, ReadOnlySpan<double> across, Span<Glow> line)
    {
        var from = ahead - PowerArt.From;
        var time = moment.IsCalm ? 0 : moment.Since;
        var high = High(moment);
        var dark = moment.Strength * 0.5 * Step(0, 5, high - from * 0.35);
        line.Fill(new Glow(Night, dark));
        if (dark <= 0) return;

        // What is the same for the whole line: where the middle of each flame is, and how wide its three colours are.
        Span<(double Place, double Outer, double Middle, double Inner)> cuts = stackalloc (double, double, double, double)[Flames.Length];
        var count = 0;
        foreach (var (place, tall, wide, turn) in Flames)
        {
            var up = from / (high * tall * (1 + 0.1 * Math.Sin(time * 0.9 + turn * 2)));
            if (up < 1) cuts[count++] = (place + 0.36 * up * Math.Sin(up * 4.4 - time * Sway + turn), Half(up, wide), Half(up / 0.74, wide * 0.68), Half(up / 0.4, wide * 0.34));
        }

        var sparks = Step(1.45, 0.6, from / high) * Step(0.1, 0.4, from / high);
        for (var i = 0; i < across.Length; i++)
        {
            var (outer, middle, inner) = (0.0, 0.0, 0.0);
            foreach (var cut in cuts[..count])
            {
                var side = Math.Abs(across[i] - cut.Place);
                if (side > cut.Outer + Soft) continue;
                outer = Math.Max(outer, Within(cut.Outer, side));
                middle = Math.Max(middle, Within(cut.Middle, side));
                inner = Math.Max(inner, Within(cut.Inner, side));
            }

            var spark = outer > 0.5 || sparks <= 0 ? 0 : sparks * Spark(across[i], ahead - time * Rising);
            var lit = Math.Max(outer, spark);
            var color = Night.Under(Violet, outer).Under(Blue, Math.Max(middle, spark)).Under(Pale, inner);
            line[i] = new Glow(color, dark + (moment.Strength * (0.66 + 0.22 * middle) - dark) * lit);
        }
    }

    /// <summary>Half of how wide a flame is: a lot at its foot, and nothing at its sharp tip.</summary>
    /// <param name="up">0 at its foot and 1 at its tip.</param>
    private static double Half(double up, double wide) => up >= 1 ? -Soft : wide * Math.Pow(1 - up, 0.7) * (0.8 + 0.5 * up) - Soft * Step(0.9, 1, up);

    private static double Within(double half, double side) => Step(half + Soft, half - Soft, side);

    /// <summary>Little blocks, like the noise on a television.</summary>
    private static double Spark(double across, double along)
    {
        const double Wide = 0.13, Long = 0.34;
        var rows = (int)Math.Round(Length / Long);
        var (column, row) = ((int)Math.Floor(across / Wide), (int)Math.Floor(along / Length * rows));
        return Chance(column, (row % rows + rows) % rows, 211) < 0.045 ? 0.55 : 0;
    }

    /// <summary>How far the flames reach.</summary>
    private static double High(PowerMoment moment)
    {
        if (moment.IsCalm) return 14;
        var roar = Step(0, 0.4, moment.Since) * Step(1.5, 0.5, moment.Since);
        var part = moment.Pulses - Math.Floor(moment.Pulses);
        var flare = part > 0.8 ? Step(0.8, 1, part) : Step(0.8, 0, part); // up quickly, and slowly down again
        return 0.5 + (11.5 + 3.5 * flare * Step(1, 2, moment.Since)) * Step(0, 0.25, moment.Since) + 20 * roar;
    }
}
