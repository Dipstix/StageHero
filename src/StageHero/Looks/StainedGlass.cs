using static StageHero.Looks.Marks;
using static StageHero.Looks.Roughness;

namespace StageHero.Looks;

/// <summary>
/// The Choirmaster's window, laid on the floor: pointed arches one after the other, with a border of small panes. The panes are deep and dark like
/// glass in the evening, and all are of another size than a note.
/// </summary>
internal static class StainedGlass
{
    private const double Length = LaneArt.Length;
    private const int Arches = 4;
    private const double Arch = Length / Arches;
    private const double Border = 1.92;

    private static readonly Paint Red = new(94, 30, 38), Blue = new(32, 46, 96), Green = new(28, 72, 56), Amber = new(104, 75, 38), Violet = new(68, 36, 86), Pale = new(96, 92, 82);

    public static Paint At(double across, double along)
    {
        var (glass, lead) = Pane(Math.Abs(across), along); // the same on both sides, as in a church
        var light = 0.84 + (Stains(across, along, 0.8, 1.4, Length, 141) - 0.5) * 0.7 + (Spots(across, along, 0.12, 0.7, Length, 142) - 0.5) * 0.16;
        light *= 0.62 + 0.52 * Step(0.03, 0.5, lead); // darker near the lead, where the dirt is
        if (Math.Abs(across) > Border) light *= 0.78; // light along an edge would say something in a battle
        light = Math.Clamp(light, 0.25, 1.12);
        glass = new Paint(glass.Red * light, glass.Green * light, glass.Blue * light);
        var line = Line(lead, 0.13);
        return glass.Under(new Paint(9, 9, 11).Lighter(16 * Line(lead, 0.03)), line); // with a bit of shine on it
    }

    /// <summary>The colour of the pane, and how far it is to the lead around it.</summary>
    private static (Paint Glass, double Lead) Pane(double side, double along)
    {
        var place = along / Arch;
        var number = (int)Math.Floor(place) % Arches;
        var y = (place - Math.Floor(place)) * Arch; // in this arch, from its lower point
        var isOdd = number % 2 == 1;

        if (side > Border)
        {
            const double Piece = Arch / 4;
            var piece = along / Piece + 0.5; // not in line with the points of the arches, or that would be a line across
            var fromEnd = Math.Abs(piece - Math.Round(piece)) * Piece;
            return ((int)Math.Floor(piece) % 2 == 0 ? Amber : Red, Math.Min(side - Border, fromEnd));
        }

        // An arch is as wide as the lane in its middle, and comes to a point at both ends. In it is a smaller one.
        var outer = side - (Border - 0.06) * Bow(y / Arch);
        var toTip = Math.Max(1.6 - y, y - (Arch - 1.6));
        var inner = toTip > 0 ? Math.Sqrt(side * side + toTip * toTip) : side - 0.98 * Bow((y - 1.6) / (Arch - 3.2));
        var fromBorder = Border - side;
        if (outer > 0)
        {
            // The corners between two arches.
            return (y < Arch / 2 == isOdd ? Violet : Green, Math.Min(outer * 0.9, fromBorder));
        }

        if (inner > 0)
        {
            // Four panes around the smaller arch.
            var cross = y - Arch / 2 - (side - 1.4) * 1.1;
            return (cross > 0 == isOdd ? Blue : isOdd ? Green : Red, Math.Min(Math.Min(-outer * 0.9, inner * 0.95), Math.Abs(cross) * 0.67));
        }

        // In the middle a tall diamond, with panes around it.
        var diamond = side / 0.62 + Math.Abs(y - Arch / 2) / 1.9 - 1;
        var toDiamond = Math.Abs(diamond) * 0.58;
        return diamond < 0 ? (Pale, toDiamond) : (isOdd ? Amber : Blue, Math.Min(Math.Min(-inner * 0.95, toDiamond), side + (Math.Abs(y - Arch / 2) > 1.9 ? 0 : 9)));
    }

    /// <summary>How wide an arch is, from 0 at its points to 1 in the middle.</summary>
    private static double Bow(double part) => part is <= 0 or >= 1 ? 0 : Math.Pow(Math.Sin(Math.PI * part), 0.72);
}
