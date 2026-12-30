using StageHero.Look;
using static StageHero.Looks.Roughness;

namespace StageHero.Looks;

/// <summary>
/// The Signal: the mod's own radio signal, as broad bars of blue light all along the lane. When Stage Power starts it shoots away from the frets to
/// the far end, and then its waves come back to the player, so that one reaches the frets on every pulse.
/// </summary>
/// <remarks>The bars themselves stay where they are. If they moved, every place on the lane would flicker.</remarks>
internal static class SignalBars
{
    private const double Pitch = 1.1; // from one bar to the next
    private const double Thick = 0.7;
    private const double Wave = 19; // from one top of the wave to the next
    private const double FrontSpeed = 46; // it is at the far end after two thirds of a second

    private static readonly Paint Night = new(5, 12, 34), Deep = new(18, 62, 168), Bright = new(66, 162, 240);

    public static void Draw(double ahead, PowerMoment moment, ReadOnlySpan<double> across, Span<Glow> line)
    {
        var bar = Math.Round(ahead / Pitch);
        var fromBar = Math.Abs(ahead - bar * Pitch);
        var place = bar * Pitch;
        var (level, there) = moment.IsCalm ? (0.5 * Far(place), 1.0) : Level(place, moment);
        there *= moment.Strength;

        var swing = (SignalWave.Swing(bar * 0.137, moment.IsCalm ? 1.7 : moment.Since * 0.1) - 0.35) / 0.65; // the next bar may be a lot longer or shorter
        var wide = PowerArt.HalfWidth * 0.96 * Math.Min(1, 0.14 + (0.2 + 1.25 * swing) * (0.35 + 0.65 * level));
        var inBar = Step(Thick / 2 + 0.05, Thick / 2 - 0.05, fromBar);
        var around = 0.5 * Step(Pitch * 0.72, Thick / 2 - 0.1, fromBar); // light that falls next to it
        var strength = 0.5 + 0.42 * level;
        for (var i = 0; i < across.Length; i++)
        {
            var side = Math.Abs(across[i]);
            var lit = Math.Max(inBar * Step(wide + 0.05, wide - 0.05, side), around * level * Step(wide + 0.7, wide - 0.3, side));
            var middle = Step(wide, 0, side); // it glows from the middle
            var color = Deep.Under(Bright, level * (0.45 + 0.55 * middle));
            // The rest of the lane gets darker, so that the signal is as clear on a light floor as on a dark one.
            line[i] = new Glow(Night.Under(color, lit), there * (0.55 + (strength * (0.8 + 0.2 * middle) - 0.55) * lit));
        }
    }

    /// <summary>The bars are weaker further away, where they are so close together on the screen that the lines of the beats could be lost between them.</summary>
    private static double Far(double place) => 1 - 0.45 * Step(7, 20, place);

    /// <summary>How bright a bar is, and if the signal has reached it yet.</summary>
    private static (double Level, double There) Level(double place, PowerMoment moment)
    {
        var since = moment.Since - (place - PowerArt.From) / FrontSpeed; // since the front went by here
        var front = since < 0 ? 0 : Step(0.55, 0.1, since);
        var swell = 0.5 + 0.5 * Math.Cos(2 * Math.PI * (moment.Pulses + place / Wave));
        var waves = 0.16 + 0.84 * swell * swell * Step(0.35, 1, since);
        return (Math.Max(front, waves * Far(place)), Step(-0.04, 0.04, since));
    }
}
