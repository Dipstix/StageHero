namespace StageHero.Looks;

/// <summary>
/// The simple form of The Signal, which only changes the light on the lane. It is for when the game does not let us draw on the lane.
/// It is calm on purpose, and never gets bright.
/// </summary>
public sealed class SignalPulse
{
    /// <summary>How much light the lane gets at the top of a pulse, where 1 is as it was. The notes are orange then, so it is blue.</summary>
    public static readonly Paint Top = new(0.95, 1.7, 2.35);

    /// <summary>The usual lane.</summary>
    public static readonly Paint Off = new(1, 1, 1);

    private const double Low = 0.25; // between two pulses, so that it does not look as if Stage Power were over
    private const double Steady = 0.55; // for players who do not want it to pulse
    private const double Fastest = 3.5; // the light goes all the way up or down in a bit less than a third of a second

    private readonly bool _pulses;
    private readonly PowerClock _clock;

    /// <param name="pulses">False for a light that stays as it is for as long as Stage Power is on.</param>
    public SignalPulse(bool pulses) => (_pulses, _clock) = (pulses, new PowerClock(pulses));

    /// <summary>From 0 for the usual lane to 1 for the top of a pulse.</summary>
    public double Level { get; private set; }

    /// <summary>The light on the lane now.</summary>
    public Paint Light => At(Level);

    public static Paint At(double level) => Off.Under(Top, level);

    /// <inheritdoc cref="PowerClock.Update"/>
    public void Update(bool isOn, double beat, double beatsASecond, double passed)
    {
        _clock.Update(isOn, beat, beatsASecond, passed);
        var goal = !isOn ? 0 : _pulses ? Low + (1 - Low) * (0.5 + 0.5 * Math.Cos(2 * Math.PI * _clock.Now.Pulses)) : Steady;
        var most = Fastest * Math.Clamp(passed, 0, 0.1);
        Level += Math.Clamp(goal - Level, -most, most);
    }

    /// <summary>For the next song.</summary>
    public void Reset()
    {
        _clock.Reset();
        Level = 0;
    }
}
