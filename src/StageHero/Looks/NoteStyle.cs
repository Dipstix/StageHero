namespace StageHero.Looks;

/// <summary>Where the parts of a cap are, in the measure of the highway.</summary>
internal static class CapPart
{
    /// <summary>The flat top goes this far from the middle.</summary>
    public const double Top = 0.2;

    /// <summary>From here on it is the side.</summary>
    public const double Side = 0.213;
}

/// <summary>What a note is made of. Turns are from the side of the player: 0 is right in front.</summary>
internal abstract class NoteStyle
{
    // As strong as the game's own colours, and as far from each other, also for people who are colour-blind. For them it matters most how
    // light a colour is: red is dark and green is light, with orange in between.
    private static readonly Paint[] Frets = { new(8, 212, 64), new(200, 12, 46), new(234, 230, 24), new(20, 137, 226), new(217, 96, 13) };

    // On a dark note there is only a thin line of the colour, so that is brighter.
    private static readonly Paint[] Lines = { new(30, 230, 112), new(254, 10, 54), new(255, 242, 10), new(0, 178, 240), new(255, 136, 0), new(255, 156, 14) };

    /// <param name="right">From the middle, in the measure of the highway.</param>
    /// <param name="away">The same, away from the player.</param>
    public abstract Paint Cap(NoteKind kind, double right, double away);

    /// <summary>The flat ring around the cap.</summary>
    /// <param name="part">0 is at the cap, and 1 at the body.</param>
    public abstract Paint Ring(NoteKind kind, double part, double turn);

    /// <param name="color">0 is green. The last one is <see cref="NoteArt.PowerColor"/>.</param>
    /// <param name="part">0 is the top and 1 the bottom.</param>
    public abstract Paint Body(NoteKind kind, int color, double part, double turn);

    /// <summary>The white line around the top of the body, with a little of the colour in it.</summary>
    public Paint HopoLine(int color) => Paint.Grey(255).Under(Frets[color], 0.4);

    /// <summary>The bright edge at the bottom.</summary>
    /// <param name="around">From 0 to 1, once around the note.</param>
    /// <param name="up">0 is the bottom of the straight part and 1 the top.</param>
    public abstract Paint Edge(double around, double up);

    /// <summary>The colour of a body. In Stage Power it glows like embers, which no fret does.</summary>
    protected static Paint Fret(int color, double part, double turn)
    {
        if (color != NoteArt.PowerColor) return Frets[color];
        var hot = Roughness.Stains((turn + Math.PI) * 0.36, part * 0.2, 0.22, 0.16, 100, 61);
        return new Paint(238, 92, 14).Under(new Paint(252, 196, 34), Roughness.Step(0.36, 0.62, hot));
    }

    protected static Paint LineOf(int color) => Lines[color];
}
