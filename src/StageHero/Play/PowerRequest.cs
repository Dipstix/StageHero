namespace StageHero.Play;

/// <summary>
/// The player has asked for an attack. If there is none yet, the wish is kept for a moment, because many players tilt the guitar
/// together with the last note that gives them one.
/// </summary>
public sealed class PowerRequest
{
    /// <summary>For how long, in seconds.</summary>
    public const double Patience = 1;

    /// <summary>Tilting and pressing the button at once is one wish.</summary>
    public const double SecondsBetween = 0.25;

    private double _until = double.NegativeInfinity;
    private double _sentAt = double.NegativeInfinity;

    public void Ask(double time)
    {
        if (time - _sentAt >= SecondsBetween) _until = time + Patience;
    }

    /// <summary>Whether to send one now. Only then the wish is fulfilled.</summary>
    /// <param name="canSend">There is an attack to send.</param>
    public bool Take(double time, bool canSend)
    {
        if (time > _until || !canSend) return false;
        (_until, _sentAt) = (double.NegativeInfinity, time);
        return true;
    }

    /// <summary>The song has gone back to an earlier place.</summary>
    public void Forget() => _until = _sentAt = double.NegativeInfinity;
}
