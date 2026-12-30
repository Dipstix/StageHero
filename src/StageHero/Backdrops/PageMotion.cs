using StageHero.Play;

namespace StageHero.Backdrops;

/// <summary>
/// Lets the player see the painting behind a page. When a page opens, the painting is there alone for a moment, and then the
/// lists glide in. When nobody has touched the guitar for a while, the lists step back. Any button brings all of it back, and
/// does what it always does: nothing here ever holds up the player.
/// </summary>
public sealed class PageMotion
{
    /// <summary>How long the painting is alone.</summary>
    public const double AloneSeconds = 0.7;

    /// <summary>After this the lists come even if the painting is still not there.</summary>
    public const double LongestWait = 1.2;

    public const double GlideSeconds = 0.4;
    public const double IdleSeconds = 12;

    /// <summary>How much of the lists is left then: nothing, because even a trace of words spoils the painting.</summary>
    public const float FaintStrength = 0f;

    private const double HurrySeconds = 0.12;
    private const double StepBackSeconds = 1.8;

    private ModPage? _page;
    private object? _painting;
    private double _opened;
    private double? _seen;
    private double _touched;
    private double _last;
    private double _time; // of our own: while the game hangs for a moment it stands still, so that nothing is over before anybody has seen it
    private bool _isHurried;
    private float _glide; // from 0, not there, to 1
    private float _back;

    /// <summary>How much of the lists there is to see, from 0 to 1.</summary>
    public float Strength { get; private set; } = 1f;

    /// <summary>How far the lists still have to glide to their place, from 1 to 0.</summary>
    public float Away { get; private set; }

    /// <param name="page">The one that is open, or null.</param>
    /// <param name="painting">What is behind it, or null if there is nothing worth a look. Then the page is simply there.</param>
    /// <param name="isSeen">The painting is on the screen.</param>
    /// <param name="mayRest">False while the page has something that the player may just want to look at or read.</param>
    public void Update(ModPage? page, object? painting, bool isSeen, bool mayRest, double now)
    {
        var step = Math.Clamp(now - _last, 0, 0.1);
        (_last, _time) = (now, _time + step);
        if (page is null || painting is null)
        {
            (_page, _painting, _glide, _back, Strength, Away) = (page, painting, 1f, 0f, 1f, 0f);
            _touched = _time;
            return;
        }

        if (page != _page || painting != _painting)
        {
            // Between two pages with the same painting the player has just seen it.
            _seen = painting == _painting ? _time - AloneSeconds : null;
            (_page, _painting, _opened, _touched, _isHurried, _glide, _back) = (page, painting, _time, _time, false, 0f, 0f);
        }

        if (isSeen) _seen ??= _time;
        if (!mayRest) _touched = _time;

        if (_isHurried || _time >= Math.Min(_seen + AloneSeconds ?? double.MaxValue, _opened + LongestWait)) _glide = Move(_glide, 1f, step / (_isHurried ? HurrySeconds : GlideSeconds));
        var rests = _time - _touched >= IdleSeconds;
        _back = Move(_back, rests ? 1f : 0f, step / (rests ? StepBackSeconds : HurrySeconds));

        var soft = Smooth(_glide);
        Strength = soft * (1f + (FaintStrength - 1f) * Smooth(_back));
        Away = 1f - soft;
    }

    /// <summary>The player did something.</summary>
    /// <param name="isPress">False for a button that is only held. The one that opened the page often still is, and that must not hurry it.</param>
    public void Touch(bool isPress = true)
    {
        _touched = _time;
        _isHurried |= isPress;
    }

    private static float Move(float at, float to, double step) => at < to ? (float)Math.Min(to, at + step) : (float)Math.Max(to, at - step);

    private static float Smooth(float part) => part * part * (3f - 2f * part);
}
