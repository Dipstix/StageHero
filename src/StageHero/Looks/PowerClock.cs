namespace StageHero.Looks;

/// <summary>What a look for Stage Power needs to know to draw itself.</summary>
/// <param name="Strength">From 0 for nothing to be seen to 1. It rises at the start and falls at the end, both quickly but not at once.</param>
/// <param name="Since">How long Stage Power has been on, in seconds.</param>
/// <param name="Pulses">How many pulses are over, also parts of one. There is a beat at every whole number.</param>
/// <param name="IsCalm">Nothing may move or pulse, because the player does not want that.</param>
public readonly record struct PowerMoment(double Strength, double Since, double Pulses, bool IsCalm)
{
    /// <summary>For showing a look outside a song: Stage Power begins, stays on, and after a while begins again.</summary>
    /// <param name="seconds">Any time.</param>
    /// <param name="beatsASecond">Up to 1.5.</param>
    public static PowerMoment Shown(double seconds, double beatsASecond, bool isCalm)
    {
        const double On = 7, Whole = 8.5;
        var time = seconds - Whole * Math.Floor(seconds / Whole);
        var strength = Math.Min(time / PowerClock.Rise, time < On ? 1 : 1 - (time - On) / PowerClock.Fall);
        return isCalm ? new PowerMoment(1, 60, 0, true) : new PowerMoment(Math.Clamp(strength, 0, 1), time, time * beatsASecond, false);
    }
}

/// <summary>
/// Keeps the time for Stage Power looks. They pulse with the song, on every beat, every second one or every fourth, so that it is never more
/// than two pulses a second, also in a fast song and also when the song changes its speed or jumps.
/// </summary>
public sealed class PowerClock
{
    /// <summary>How long it takes to come and to go, in seconds. Notes have their own colours again as soon as Stage Power is over, so it must be gone soon after that.</summary>
    public const double Rise = 0.15, Fall = 0.2;

    private const double MostASecond = 1.5;

    private readonly bool _pulses;
    private int _beats = 1;
    private double _strength, _since, _phase;

    /// <param name="pulses">False for a light that stays as it is for as long as Stage Power is on.</param>
    public PowerClock(bool pulses) => _pulses = pulses;

    public PowerMoment Now => new(_strength, _since, _phase, !_pulses);

    /// <param name="isOn">Stage Power is on.</param>
    /// <param name="beat">How many beats of the song are over, also parts of one.</param>
    /// <param name="beatsASecond">How fast the song is now.</param>
    /// <param name="passed">In seconds, since last time.</param>
    public void Update(bool isOn, double beat, double beatsASecond, double passed)
    {
        passed = Math.Clamp(passed, 0, 0.1); // also when the song jumps back after a pause
        while (_beats < 64 && beatsASecond / _beats > MostASecond) _beats *= 2;
        while (_beats > 1 && beatsASecond / _beats < MostASecond / 3) _beats /= 2;
        var speed = Math.Clamp(beatsASecond / _beats, 0, MostASecond);
        if (_strength == 0) (_since, _phase) = (0, beat / _beats);
        else
        {
            // It runs by itself, and only gets a bit faster or slower when it is not on the beat.
            var off = beat / _beats - _phase;
            off -= Math.Round(off);
            _since += passed;
            _phase += passed * (speed + Math.Clamp(off * 1.5, -0.25, 0.25) * speed);
        }

        _strength = Math.Clamp(_strength + (isOn ? passed / Rise : -passed / Fall), 0, 1);
    }

    /// <summary>For the next song.</summary>
    public void Reset() => (_beats, _strength, _since, _phase) = (1, 0, 0, 0);
}
