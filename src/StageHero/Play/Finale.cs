namespace StageHero.Play;

using StageHero.Careers;

/// <summary>
/// Times the moment at the end of a song. It starts after the player's last note, and the game may only go on to its
/// results screen once it has been seen. A song that ends before that, because the player gave up, gets it then.
/// </summary>
public sealed class Finale
{
    /// <summary>
    /// A note can be hit a little before its time. If it is a long one, the game only starts to count it at its time, and
    /// until then it looks as if nothing is left to play. So nothing has to be left for longer than that.
    /// </summary>
    public const double SettleSeconds = 0.25;

    /// <summary>How long the moment takes to go.</summary>
    public const double FadeSeconds = 0.4;

    // For so long green does nothing. After a lost battle the player may still be busy with the notes.
    private const double SettledAfterPass = 0.8, SettledAfterFail = 2;

    /// <summary>How long the game may take to leave the song once it was let go.</summary>
    private const double LeaveSeconds = 5;

    private bool _isOff;
    private bool _gameAsked;
    private double? _nothingLeftSince;
    private double _startedAt;
    private double _lastTick;

    /// <summary>What to show, or null if there is nothing to say about this song.</summary>
    public EndMoment? Moment { get; private set; }

    /// <summary>The song has ended for the player, so its result is known.</summary>
    public bool HasBegun { get; private set; }

    /// <summary>The game is ready for its results screen and waits for the moment to pass.</summary>
    public bool GameIsWaiting { get; private set; }

    /// <summary>A song starts, for the first time or again.</summary>
    public void Reset()
    {
        Moment = null;
        HasBegun = false;
        GameIsWaiting = false;
        _gameAsked = false;
        _nothingLeftSince = null;
    }

    /// <summary>The moment cannot be shown, so from now on the game never waits for it.</summary>
    public void TurnOff()
    {
        _isOff = true;
        Moment = null;
    }

    /// <summary>Whether the player's last note is over. Ask this every frame.</summary>
    /// <param name="nothingLeft">The game has no more notes for the player and none is being held.</param>
    /// <param name="songTime">In seconds. It stands still while the song is paused.</param>
    public bool LastNoteIsOver(bool nothingLeft, double songTime)
    {
        if (!nothingLeft) _nothingLeftSince = null;
        else _nothingLeftSince ??= songTime;
        return songTime - _nothingLeftSince >= SettleSeconds;
    }

    public void Begin(EndMoment? moment, double now)
    {
        HasBegun = true;
        Moment = _isOff ? null : moment;
        _startedAt = now;
        _lastTick = now;
    }

    /// <summary>Call this every frame. The moment stands still while the player has paused the song, so they cannot miss it.</summary>
    public void Tick(double now, bool paused)
    {
        if (paused && !GameIsLeaving(now)) _startedAt += now - _lastTick;
        _lastTick = now;
    }

    /// <summary>How long the moment has been up.</summary>
    public double Age(double now) => now - _startedAt;

    public bool IsShowing(double now) => Moment is not null && Age(now) < Moment.Seconds;

    /// <summary>The game wants to go to its results screen. Says whether it may.</summary>
    public bool MayFinish(double now)
    {
        _gameAsked = true;
        GameIsWaiting = IsShowing(now);
        return !GameIsWaiting;
    }

    /// <summary>
    /// The player pressed green. All that still comes is there at once, and after that the game goes on. While the song still plays,
    /// green belongs to it.
    /// </summary>
    public void Hurry(double now)
    {
        if (!GameIsWaiting || !IsShowing(now) || Age(now) < (Moment!.Passed ? SettledAfterPass : SettledAfterFail)) return;
        var allThere = Moment.Passed ? EndSteps.AllThereAt(Moment) : 0;
        _startedAt = now - Math.Max(Age(now), Age(now) < allThere ? allThere : Moment.Seconds - FadeSeconds);
    }

    /// <summary>Says, once, that the game has waited long enough.</summary>
    public bool LetsGameGoOn(double now)
    {
        if (!GameIsWaiting || IsShowing(now)) return false;
        GameIsWaiting = false;
        return true;
    }

    /// <summary>The song is over for the game too, so whatever menu it still has up means nothing. Ends by itself if the game gets stuck.</summary>
    public bool GameIsLeaving(double now) => _gameAsked && Age(now) < (Moment?.Seconds ?? 0) + LeaveSeconds;
}
