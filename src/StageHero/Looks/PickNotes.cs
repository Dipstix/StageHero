using static StageHero.Looks.Marks;
using static StageHero.Looks.Roughness;

namespace StageHero.Looks;

/// <summary>Old plastic: no shine left, scratches from years of playing, and pale where a thumb has worn the colour off.</summary>
internal sealed class PickNotes : NoteStyle
{
    private static readonly (double X, double Y)[] Shape = { (-0.1, 0.062), (0.1, 0.062), (0, -0.118), (-0.1, 0.062) };

    // Made once, because a picture has millions of places that ask for them.
    private static readonly (double X, double Y)[][] OnCap = Scratches(5), OnDarkCap = Scratches(3);

    private static readonly Paint Rubber = new(146, 142, 133);

    public override Paint Cap(NoteKind kind, double right, double away)
    {
        var far = Math.Sqrt(right * right + away * away);
        var inside = IsInside(right, away) ? 0 : Away(right, away, Shape);
        var pick = Step(0.066, 0.056, inside);
        var line = Line(Math.Abs(inside - 0.062), 0.02, 0.006);
        if (kind == NoteKind.Hopo) return Paint.Grey(255).Under(Paint.Grey(206), far < CapPart.Side ? line : 0);
        if (kind == NoteKind.Tap) return Paint.Grey(far < CapPart.Side ? 38 : 46).Under(Paint.Grey(70), pick).Under(Paint.Grey(128), line).Lighter(Deepest(OnDarkCap, right, away) * 30);
        if (far >= CapPart.Side) return Paint.Grey(126);
        return Paint.Grey(112).Under(Rubber, pick).Under(Paint.Grey(56), line * 0.85).Under(Paint.Grey(76), pick * 0.55 * Deepest(OnCap, right, away));
    }

    public override Paint Ring(NoteKind kind, double part, double turn) => kind == NoteKind.Tap ? Paint.Grey(255) : Paint.Grey(30).Lighter(26 * Scuffs(part, turn, 11));

    public override Paint Body(NoteKind kind, int color, double part, double turn)
    {
        var scuffs = Scuffs(part, turn, 23 + color);
        if (kind == NoteKind.Tap)
        {
            var edge = Math.Max(Step(0.25, 0.05, part), Step(0.79, 0.96, part));
            return Paint.Grey(12).Under(LineOf(color), Math.Max(edge, 0.5 * scuffs));
        }

        var worn = Worn(part, turn, color);
        var fret = Fret(color, part, turn);
        return fret.Under(Paint.Grey(255), Math.Max(0.3 * scuffs, 0.2 * worn));
    }

    public override Paint Edge(double around, double up) => Paint.Grey(184 + 10 * Math.Clamp(up, 0, 1)).Under(Paint.Grey(116), 0.8 * Scuffs(up, around * 2 * Math.PI, 41));

    /// <summary>Straight scratches, most of them the way a string goes.</summary>
    private static (double X, double Y)[][] Scratches(int seed) => Enumerable.Range(0, 7).Select(i =>
    {
        var angle = 0.5 + 0.7 * (Chance(i, 0, seed) - 0.5);
        var (x, y) = (0.26 * (Chance(i, 1, seed) - 0.5), 0.26 * (Chance(i, 2, seed) - 0.5));
        var half = 0.04 + 0.08 * Chance(i, 3, seed);
        var (dx, dy) = (half * Math.Cos(angle), half * Math.Sin(angle));
        return new[] { (x - dx, y - dy), (x + dx, y + dy) };
    }).ToArray();

    /// <summary>1 in the middle of a scratch and 0 where there is none.</summary>
    private static double Deepest((double X, double Y)[][] scratches, double right, double away)
    {
        double most = 0;
        foreach (var scratch in scratches) most = Math.Max(most, Line(Away(right, away, scratch), 0.008, 0.005));
        return most;
    }

    /// <summary>Short scratches across a side, slanted.</summary>
    private static double Scuffs(double part, double turn, int seed)
    {
        const int Places = 22;
        var place = (turn / (2 * Math.PI) + 1) * Places;
        var number = (int)Math.Floor(place);
        if (Chance(number % Places, 0, seed) < 0.35) return 0;
        var middle = 0.25 + 0.5 * Chance(number % Places, 1, seed);
        var from = 0.6 * Chance(number % Places, 2, seed);
        var slant = (Chance(number % Places, 3, seed) - 0.5) * 0.8 * (part - 0.5);
        return Line(Math.Abs(place - number - middle + slant), 0.09, 0.05) * Step(from, from + 0.1, part) * Step(from + 0.5, from + 0.4, part);
    }

    /// <summary>Pale and ragged along the two edges, where the colour has come off.</summary>
    private static double Worn(double part, double turn, int seed)
    {
        const double Around = 40;
        var place = (turn + Math.PI) / (2 * Math.PI) * Around;
        var (top, bottom) = (Ragged(seed), Ragged(seed + 50));
        return Math.Max(Step(top, top - 0.08, part), Step(1 - bottom, 1.08 - bottom, part));

        double Ragged(int which) => 0.2 * Math.Max(0, Stains(0, place, 1, 2, Around, which) - 0.4) / 0.6 - 0.02;
    }

    private static bool IsInside(double x, double y) => y < Shape[0].Y && y > Shape[2].Y && Math.Abs(x) < Shape[1].X * (y - Shape[2].Y) / (Shape[0].Y - Shape[2].Y);
}
