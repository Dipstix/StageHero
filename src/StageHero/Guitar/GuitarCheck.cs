namespace StageHero.Guitar;

/// <summary>Remembers which controls of one guitar have been seen working.</summary>
public sealed class GuitarCheck
{
    /// <summary>
    /// How far whammy or tilt must travel to count. Travel is measured instead of position because the resting
    /// value differs between guitars.
    /// </summary>
    public const float RequiredTravel = 0.5f;

    private const GuitarControls Buttons = GuitarControls.All & ~(GuitarControls.Whammy | GuitarControls.Tilt);

    private Travel _whammy = Travel.None;
    private Travel _tilt = Travel.None;

    public GuitarControls Seen { get; private set; }

    /// <summary>Adds a reading and returns the controls it showed working for the first time.</summary>
    public GuitarControls Add(in GuitarReading reading)
    {
        _whammy = _whammy.Include(reading.Whammy);
        _tilt = _tilt.Include(reading.Tilt);

        var seen = reading.Held & Buttons;
        if (_whammy.Distance >= RequiredTravel) seen |= GuitarControls.Whammy;
        if (_tilt.Distance >= RequiredTravel) seen |= GuitarControls.Tilt;

        var added = seen & ~Seen;
        Seen |= seen;
        return added;
    }

    private readonly record struct Travel(float Min, float Max)
    {
        public static readonly Travel None = new(float.PositiveInfinity, float.NegativeInfinity);

        public float Distance => Max - Min;

        public Travel Include(float value) =>
            float.IsFinite(value) ? new(MathF.Min(Min, value), MathF.Max(Max, value)) : this;
    }
}
