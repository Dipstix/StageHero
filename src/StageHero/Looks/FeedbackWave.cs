using static StageHero.Looks.Roughness;

namespace StageHero.Looks;

/// <summary>
/// Feedback: an amplifier that howls, as a wave that stands in the middle of the lane like on the screen of an old measuring device. The howl begins at
/// the frets and opens up to the far end. Then it grows from the middle outwards, again and again, and takes two pulses for each time.
/// </summary>
/// <remarks>It stays away from the edges, because light and lightning there say something in a battle. The lines stand still and light up in turn: if they moved, the lane would flicker.</remarks>
internal static class FeedbackWave
{
    private const double Belly = 6.4; // from one knot of the wave to the next
    private const int Lines = 5;
    private const double Widest = 1.95;
    private const double Knot = 0.5; // where the lines meet the light is steady, or it would flicker as they light up in turn

    private static readonly Paint Night = new(3, 16, 14), Dim = new(8, 74, 56), Bright = new(84, 226, 150);

    public static void Draw(double ahead, PowerMoment moment, ReadOnlySpan<double> across, Span<Glow> line)
    {
        var since = moment.IsCalm ? 60 : moment.Since - (ahead - PowerArt.From) / 40; // since the howl got here
        var there = moment.Strength * Step(0, 0.15, since);
        var turn = Math.PI * (ahead + 1.4) / Belly;
        var belly = Math.Abs(Math.Sin(turn));
        var apart = Step(0.15, 0.45, belly);
        var slope = Math.Abs(Math.Cos(turn)) * Math.PI / Belly;
        Span<(double Place, double Thin, double Level)> lines = stackalloc (double, double, double)[Lines];
        for (var number = 0; number < Lines; number++)
        {
            var size = Widest * (number + 0.6) / (Lines - 0.4);
            lines[number] = (size * belly, 1 / Math.Sqrt(1 + size * size * slope * slope), (Knot + (Level(number, moment) - Knot) * apart) * Step(0, 0.2, since - number * 0.09 * apart)); // a steep line would look thicker without this
        }

        for (var i = 0; i < across.Length; i++)
        {
            var side = Math.Abs(across[i]);
            var (lit, glow) = (0.0, 0.0);
            foreach (var (place, thin, level) in lines)
            {
                var away = Math.Abs(side - place) * thin;
                if (away > 0.42) continue;
                lit = Math.Max(lit, level * Step(0.1, 0.035, away));
                glow = Math.Max(glow, level * Step(0.42, 0, away));
            }

            var inside = 0.12 * Step(Widest * belly + 0.1, Widest * belly - 0.5, side);
            var light = Math.Min(1, lit + 0.3 * glow * glow + inside);
            var color = Dim.Under(Bright, lit * lit);
            line[i] = new Glow(Night.Under(color, light), there * (0.55 + 0.37 * light) * Step(2.5, 2.2, side));
        }
    }

    /// <summary>How bright a line is, where 0 is the one in the middle.</summary>
    private static double Level(int number, PowerMoment moment)
    {
        if (moment.IsCalm) return 0.62;
        var turn = moment.Pulses / 2 - number * 0.13; // the middle first
        var part = turn - Math.Floor(turn);
        var howl = part < 0.12 ? Step(0, 0.12, part) : Step(0.95, 0.12, part);
        return Math.Max(0.42 + 0.58 * howl * Step(0.9, 1.5, moment.Since), Step(2, 0.9, moment.Since));
    }
}
