using static StageHero.Looks.Marks;
using static StageHero.Looks.Roughness;

namespace StageHero.Looks;

/// <summary>Small records on a record player: black grooves around a paper label, coloured vinyl below, and the dots around the edge of the plate.</summary>
internal sealed class VinylNotes : NoteStyle
{
    private const int Dots = 40;

    private static readonly Paint Paper = new(140, 136, 128), Print = new(74, 70, 72), Black = new(24, 24, 27), Metal = new(196, 199, 204);

    public override Paint Cap(NoteKind kind, double right, double away)
    {
        var far = Math.Sqrt(right * right + away * away);
        var hole = Line(far, 0.06, 0.006);
        if (kind == NoteKind.Hopo) return Paint.Grey(255).Under(Paint.Grey(120), hole);

        if (kind == NoteKind.Tap)
        {
            var dark = far < CapPart.Side ? Black.Lighter(16).Under(Paint.Grey(96), Grooves(far, 0.045, 0.055) * 0.8).Lighter(Shine(Math.Atan2(right, -away)) * 28) : Paint.Grey(50);
            return dark.Under(Paint.Grey(150), Line(far, 0.09, 0.006)).Under(Paint.Grey(20), hole);
        }

        if (far >= CapPart.Side) return Paper.Under(Print, 0.16);
        var rings = Math.Max(Line(Math.Abs(far - 0.17), 0.016, 0.004), 0.55 * Line(Math.Abs(far - 0.095), 0.03, 0.005)); // rings only: with lines on it, it looks like a face
        return Paper.Under(Print, 0.8 * rings).Under(Paint.Grey(24), hole);
    }

    public override Paint Ring(NoteKind kind, double part, double turn) => kind == NoteKind.Tap
        ? Paint.Grey(255)
        : Black.Under(Paint.Grey(92), Grooves(part, 0.33, 0.2)).Lighter(Shine(turn) * 46);

    public override Paint Body(NoteKind kind, int color, double part, double turn)
    {
        if (kind == NoteKind.Tap)
        {
            var edge = Math.Max(Step(0.25, 0.05, part), Step(0.79, 0.96, part));
            return new Paint(10, 10, 12).Under(LineOf(color), Math.Max(edge, 0.55 * Line(Math.Abs(part - 0.52), 0.1, 0.05)));
        }

        var vinyl = Fret(color, part, turn);
        var light = Shine(turn);
        vinyl = new Paint(vinyl.Red * (0.98 + 0.2 * light), vinyl.Green * (0.98 + 0.2 * light), vinyl.Blue * (0.98 + 0.2 * light)).Lighter(10 * light);
        return vinyl.Under(new Paint(vinyl.Red * 0.48, vinyl.Green * 0.48, vinyl.Blue * 0.48), Math.Max(Groove(part, 0.38), Groove(part, 0.68)));
    }

    public override Paint Edge(double around, double up)
    {
        var next = Math.Abs(around * Dots - Math.Floor(around * Dots) - 0.5);
        var dot = Step(1.15, 0.85, Math.Sqrt(Math.Pow(next / 0.2, 2) + Math.Pow((up - 0.5) / 0.24, 2)));
        return Metal.Lighter(up > 0.95 ? 26 : up < 0 ? -40 : 0).Under(new Paint(88, 90, 96), dot);
    }

    /// <summary>Records shine in two wedges that stay where they are, on both sides of the light.</summary>
    private static double Shine(double turn) => Math.Pow(Math.Abs(Math.Cos(turn - 0.62)), 14);

    private static double Grooves(double at, double apart, double wide) => Line(Math.Abs(at / apart - Math.Round(at / apart)) * apart, wide * 0.4, wide * 0.2);

    private static double Groove(double part, double at) => Line(Math.Abs(part - at), 0.09, 0.045);
}
