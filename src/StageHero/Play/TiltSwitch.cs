namespace StageHero.Play;

/// <summary>
/// Says when a guitar is raised. The game knows that too, but only from a fixed height on, and it does not notice when a guitar is
/// lowered again within 0.75 seconds. So a player who holds it a little high, or tilts it again quickly, would have to do it several
/// times. This looks at how far the guitar has moved from where the player usually has it, and believes the game as well.
/// </summary>
public sealed class TiltSwitch
{
    /// <summary>A guitar that shakes is not lowered. For that it has to stay down for this long, in seconds.</summary>
    public const double Rest = 0.15;

    private const float Least = 0.4f; // or a guitar on a lap would count when the player sits up
    private const float Up = 0.3f; // from where it was, but less for a neck that is already high
    private const float LeastUp = 0.2f;
    private const double Steady = 0.03; // a strum can make the sensor jump for one picture
    private const double Settled = 1; // the guitar is not raised any more, but held like this
    private const float Still = 0.15f;
    private const float Down = 0.2f; // from the highest it has been
    private const double Drift = 0.15; // a second, so that a new way to sit becomes the usual one
    private const double LongestFrame = 0.1; // or after a hitch of the game a guitar that is raised would seem to have been up all the time

    private bool _wasUp;
    private bool _isRaised;
    private float _lowest = 1;
    private float _highest;
    private double? _downSince;
    private double? _upSince;
    private float _heldAt;
    private double _heldSince;
    private double? _last;
    private bool _startsAgain;

    /// <summary>During a pause the player can sit down in another way or put the guitar away. However it is held after that is where it starts from.</summary>
    public void Forget() => _startsAgain = true;

    /// <summary>Whether it was raised since last time. Ask this every frame.</summary>
    /// <param name="isUp">What the game says.</param>
    /// <param name="tilt">How far the guitar is up, from 0 to 1, or null if it does not say.</param>
    /// <param name="now">In seconds, from a clock that does not stand still.</param>
    public bool IsRaised(bool isUp, float? tilt, double now)
    {
        var (wasUp, passed) = (_wasUp, Math.Min(now - (_last ?? now), LongestFrame));
        (_wasUp, _last) = (isUp, now);
        if (_startsAgain)
        {
            (_startsAgain, _isRaised, _lowest, _upSince, _downSince) = (false, false, tilt is { } held && float.IsFinite(held) ? held : 1, null, null);
            return false;
        }

        if (tilt is not { } height || !float.IsFinite(height)) return isUp && !wasUp;

        if (_isRaised)
        {
            _highest = Math.Max(_highest, height);
            if (height <= _highest - Down) _downSince ??= now;
            else _downSince = null;
            if (Math.Abs(height - _heldAt) > Still) (_heldAt, _heldSince) = (height, now);
            if (now - _downSince >= Rest || now - _heldSince >= Settled || (wasUp && !isUp)) (_isRaised, _downSince, _lowest) = (false, null, height);
            return false;
        }

        _lowest = Math.Min(height, _lowest + (float)(Drift * passed));
        if (height < Least || height - _lowest < Math.Clamp((1 - _lowest) * 0.6f, LeastUp, Up)) _upSince = null;
        else _upSince ??= now;
        if (!(isUp && !wasUp) && !(now - _upSince >= Steady)) return false;
        (_isRaised, _highest, _upSince, _heldAt, _heldSince) = (true, height, null, height, now);
        return true;
    }
}
