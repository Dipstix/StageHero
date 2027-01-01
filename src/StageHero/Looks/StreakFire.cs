namespace StageHero.Looks;

/// <summary>
/// The fingers of the player catch fire after enough notes without a miss: orange first, then red, and then blue. This is how hot the fire
/// is, and how much each finger burns. What it looks like is up to the effect.
/// </summary>
public sealed class StreakFire
{
    /// <summary>So many notes in a row are needed for each colour.</summary>
    public const int Orange = 25, Red = 60, Blue = 120;

    /// <summary>A streak this long has the highest flames.</summary>
    public const int Highest = 240;

    private const int Frets = 5;
    private const double Rest = 0.55; // in seconds, between two flares of the hands
    private const double Grown = 0.4; // how much of the way to the next colour the heat goes within one, so that the colours stay apart

    private static readonly int[] Steps = { 0, Orange, Red, Blue, Highest };

    private readonly bool _isCalm;
    private readonly bool[] _isHeld = new bool[Frets];
    private double _lit; // from 0 to 1. After a miss the fire goes out in the colour that it had
    private double _kindled; // from 1 to 0 after a new colour, when all fingers burn for a moment
    private double _rested = Rest; // in seconds, since the hands flared up
    private int _colors;

    /// <param name="isCalm">For a player who does not want flashes: nothing flares up.</param>
    public StreakFire(bool isCalm) => _isCalm = isCalm;

    /// <summary>0 without a fire. It is 1 when it turns orange, 2 when it turns red and 3 when it turns blue, and grows a little between them.</summary>
    public double Heat { get; private set; }

    /// <summary>From 0 to 1: how much there is of the fire, whatever its colour.</summary>
    public double Strength => _lit;

    /// <summary>From 0 to 1: how much the hands on stage flare up because of a hit. Their light falls on a large part of the picture, so they do that less than twice a second, however fast the notes come.</summary>
    public double Flare { get; private set; }

    /// <summary>For each fret: how much it burns, how much it flares up because of a hit, a number that is another one after each press, and nothing.</summary>
    public float[] Fingers { get; } = new float[Frets * 4];

    /// <summary>Which colour a streak has, from 0 for none to 3 for blue.</summary>
    public static int ColorOf(int streak) => streak >= Blue ? 3 : streak >= Red ? 2 : streak >= Orange ? 1 : 0;

    /// <summary>The heat that a streak ends up with.</summary>
    public static double HeatOf(int streak)
    {
        var color = ColorOf(streak);
        return color == 0 ? 0 : color + Grown * Math.Clamp((double)(streak - Steps[color]) / (Steps[color + 1] - Steps[color]), 0, 1);
    }

    /// <summary>Call this once a frame.</summary>
    /// <param name="streak">How many notes were hit without a miss.</param>
    /// <param name="lanes">The frets that are held, as the game counts them (see <see cref="StageMood.FretsOf"/>).</param>
    /// <param name="passed">In seconds, since last time.</param>
    public void Update(int streak, int lanes, double passed)
    {
        var color = ColorOf(streak);
        if (color < _colors) _colors = 0; // it was a miss
        if (color == 0 || _colors == 0 && _lit > 0 && Heat > HeatOf(streak) + 0.01) _lit = Math.Max(0, _lit - passed / 0.35);
        else
        {
            if (color > _colors && !_isCalm) (_kindled, _rested) = (1, 0);
            _colors = color;
            _lit = Math.Min(1, _lit + passed / 0.25);
            Heat = Math.Min(HeatOf(streak), Math.Max(1, Heat + passed / 0.5));
        }

        if (_lit <= 0) Heat = 0;
        _rested += passed;
        _kindled = Math.Max(0, _kindled - passed / 0.7);
        Flare = Math.Max(_kindled, Flare * Math.Exp(-passed * 6));
        for (var fret = 0; fret < Frets; fret++)
        {
            var (isHeld, at) = ((lanes & 2 << fret) != 0, fret * 4);
            if (isHeld && !_isHeld[fret] && Fingers[at] < 0.05f) Fingers[at + 2] = (Fingers[at + 2] + 1) % 16;
            _isHeld[fret] = isHeld;
            var burns = isHeld ? 1 : Math.Min(1, _kindled * 1.6);
            var now = (double)Fingers[at];
            now += (burns - now) * (1 - Math.Exp(-passed * (burns > now ? 28 : 3)));
            Fingers[at] = (float)Math.Min(now < 0.011 ? 0 : now, _lit);
            Fingers[at + 1] = (float)Math.Max(_kindled, Fingers[at + 1] * Math.Exp(-passed * 6));
        }
    }

    /// <summary>A note was hit. Its flame flares up, also if the finger is gone already.</summary>
    /// <param name="fret">0 is green.</param>
    public void Hit(int fret)
    {
        if (!_isCalm) Fingers[fret * 4 + 1] = 1;
        if (!_isCalm && _rested >= Rest) (Flare, _rested) = (1, 0);
        if (_lit > 0) Fingers[fret * 4] = (float)_lit;
    }

    /// <summary>For the next song.</summary>
    public void Reset()
    {
        (Heat, Flare, _lit, _kindled, _rested, _colors) = (0, 0, 0, 0, Rest, 0);
        Array.Clear(Fingers, 0, Fingers.Length);
        Array.Clear(_isHeld, 0, _isHeld.Length);
    }
}
