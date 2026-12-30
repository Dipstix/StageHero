namespace StageHero.Looks;

/// <summary>
/// The light of The Signal: while Stage Power is on, the lane swells and fades with the beat, in the blue of the signal. It is calm on purpose.
/// It never gets bright, and there are at most three pulses in two seconds, however fast the song is.
/// </summary>
public sealed class SignalPulse
{
    /// <summary>How much light the lane gets at the top of a pulse, where 1 is as it was. The notes are orange then, so it is blue.</summary>
    public static readonly Paint Top = new(0.95, 1.7, 2.35);

    /// <summary>The usual lane.</summary>
    public static readonly Paint Off = new(1, 1, 1);

    private const double MostASecond = 1.5;
    private const double Low = 0.25; // between two pulses, so that it does not look as if Stage Power were over
    private const double Steady = 0.55; // for players who do not want it to pulse
    private const double Fastest = 3.5; // the light goes all the way up or down in a bit less than a third of a second

    private readonly bool _pulses;
    private int _beats = 1;

    /// <param name="pulses">False for a light that stays as it is for as long as Stage Power is on.</param>
    public SignalPulse(bool pulses) => _pulses = pulses;

    /// <summary>From 0 for the usual lane to 1 for the top of a pulse.</summary>
    public double Level { get; private set; }

    /// <summary>The light on the lane now.</summary>
    public Paint Light => At(Level);

    public static Paint At(double level) => Off.Under(Top, level);

    /// <param name="isOn">Stage Power is on.</param>
    /// <param name="beat">How many beats of the song are over, also parts of one.</param>
    /// <param name="beatsASecond">How fast the song is now.</param>
    /// <param name="passed">In seconds, since last time.</param>
    public void Update(bool isOn, double beat, double beatsASecond, double passed)
    {
        var goal = !isOn ? 0 : _pulses ? Low + (1 - Low) * Swell(beat, beatsASecond) : Steady;
        var most = Fastest * Math.Clamp(passed, 0, 0.1); // also when the song jumps back after a pause
        Level += Math.Clamp(goal - Level, -most, most);
    }

    /// <summary>For the next song.</summary>
    public void Reset() => (Level, _beats) = (0, 1);

    private double Swell(double beat, double beatsASecond)
    {
        // Every beat, every second one or every fourth, which stays the same unless the song gets a lot faster or slower.
        while (_beats < 64 && beatsASecond / _beats > MostASecond) _beats *= 2;
        while (_beats > 1 && beatsASecond / _beats < MostASecond / 3) _beats /= 2;
        return 0.5 + 0.5 * Math.Cos(2 * Math.PI * beat / _beats);
    }
}
