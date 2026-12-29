namespace StageHero.Play;

/// <summary>
/// Says when a guitar is raised. The game knows that too, but it does not notice when a guitar is lowered again within 0.75 seconds,
/// and then takes it for raised until it has been raised and lowered once more. That would swallow every other attack, so while the
/// game says that it is up, the guitar itself is asked too.
/// </summary>
public sealed class TiltSwitch
{
    /// <summary>A guitar that shakes is not lowered. For that it has to stay down for this long, in seconds.</summary>
    public const double Rest = 0.15;

    private const float Up = 0.5f;
    private const float Down = 0.35f;

    private bool _wasUp;
    private double? _downSince;
    private bool _isLowered;

    /// <summary>Whether it was raised since last time. Ask this every frame.</summary>
    /// <param name="isUp">What the game says.</param>
    /// <param name="tilt">How far the guitar is up, from 0 to 1, or null if it does not say.</param>
    /// <param name="now">In seconds, from a clock that does not stand still.</param>
    public bool IsRaised(bool isUp, float? tilt, double now)
    {
        var wasUp = _wasUp;
        _wasUp = isUp;
        if (!isUp || !wasUp)
        {
            (_downSince, _isLowered) = (null, false);
            return isUp;
        }

        if (tilt < Down) _downSince ??= now;
        else _downSince = null;
        if (now - _downSince >= Rest) _isLowered = true;
        if (!_isLowered || !(tilt >= Up)) return false;
        _isLowered = false;
        return true;
    }
}
