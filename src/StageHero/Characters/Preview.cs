namespace StageHero.Characters;

/// <summary>What the window on the character page shows.</summary>
public enum PreviewState
{
    /// <summary>It does not work, and the page does without it until the game is restarted.</summary>
    Off,
    Loading,
    Shown,
}

/// <summary>How far a performer is.</summary>
public enum PreviewLoad { Running, Ready, Stopped }

/// <summary>Where the performer for the window stands. There is only ever one.</summary>
public interface IPreviewStage
{
    /// <summary>How many performers are really there.</summary>
    int Count { get; }

    /// <summary>Begins to load a performer. It takes a while.</summary>
    void Load(Pick pick);

    /// <summary>Asks a load to stop. It can still take a while, and may be ready after all.</summary>
    void Stop();

    /// <summary>Looks how the load is going. If it was stopped, nothing of it is left. Fails if the load has failed.</summary>
    PreviewLoad Check();

    /// <summary>Moves the camera. Call this every frame while someone can be seen.</summary>
    void Film(double now);

    /// <summary>Takes the performer away, with all that was loaded for them. They are gone in the next frame.</summary>
    void Clear();

    /// <summary>Takes away everything else as well.</summary>
    void Release();
}

/// <summary>
/// Decides who is in the window on the character page, and when they are loaded and taken away. Nobody is loaded while the player
/// strums past, and nobody comes before the one before them is gone. The page works without this, so if it fails it is off until
/// the game is restarted.
/// </summary>
public sealed class Preview
{
    /// <summary>How long the player has to stay on someone, in seconds.</summary>
    public const double Rest = 0.2;

    /// <summary>How long clothes and hair get to fall into place before anyone sees them.</summary>
    public const double Settle = 0.3;

    private readonly IPreviewStage _stage;
    private readonly Action<string> _log;
    private readonly Action<string> _logError;
    private Pick? _wanted;
    private double _wantedSince;
    private Pick? _there; // or on the way
    private double _begun;
    private double _last;
    private double _slowest; // frame during a load
    private double? _readySince;
    private bool _isStopping;
    private bool _isOpen;

    public Preview(IPreviewStage stage, Action<string> log, Action<string> logError)
    {
        _stage = stage;
        _log = log;
        _logError = logError;
    }

    public PreviewState State { get; private set; } = PreviewState.Loading;

    /// <summary>Call this every frame, also while the page is closed.</summary>
    /// <param name="wanted">Who the player has selected, or null while the page is closed or while they are on a boss that is locked.</param>
    public void Update(Pick? wanted, double now)
    {
        if (State == PreviewState.Off) return;
        try
        {
            if (wanted != _wanted) (_wanted, _wantedSince) = (wanted, now);
            if (_there is null) Begin(now);
            else if (_readySince is null) Wait(_there, now);
            else if (_there != _wanted && (_wanted is null || HasRested(now))) Clear();

            // They stay for a moment when the player goes on, but not in the window, because its text is about someone else then.
            var isShown = _there is not null && _there == _wanted && now - _readySince >= Settle;
            if (isShown) _stage.Film(now);
            State = isShown ? PreviewState.Shown : PreviewState.Loading;
        }
        catch (Exception error)
        {
            State = PreviewState.Off;
            _logError($"Preview: off until the game is restarted, because it failed{(_there is { } pick ? $" with {NameOf(pick)}" : "")}. Picking a character still works. {error}");
            Release();
        }
    }

    /// <summary>Takes everything away for good, without waiting.</summary>
    public void Release()
    {
        try { _stage.Release(); }
        catch (Exception error) { _logError($"Preview: could not be taken away properly. {error}"); }
    }

    private bool HasRested(double now) => now - _wantedSince >= Rest;

    private void Begin(double now)
    {
        if (_wanted is not null && HasRested(now))
        {
            _isOpen = true;
            (_there, _begun, _last, _slowest, _isStopping) = (_wanted, now, now, 0, false);
            _log($"Preview: loading {NameOf(_wanted)}.");
            _stage.Load(_wanted);
        }
        else if (_wanted is null && _isOpen)
        {
            _isOpen = false;
            var left = _stage.Count;
            _stage.Release();
            _log($"Preview: closed, with {left} left in the window.");
        }
    }

    private void Wait(Pick pick, double now)
    {
        if (pick != _wanted && !_isStopping)
        {
            _isStopping = true;
            _stage.Stop();
        }

        _slowest = Math.Max(_slowest, now - _last);
        _last = now;
        var load = _stage.Check();
        if (load == PreviewLoad.Running) return;
        var time = FormattableString.Invariant($"{now - _begun:0.00} s (slowest frame {_slowest * 1000:0} ms)");
        if (load == PreviewLoad.Ready && !_isStopping)
        {
            _readySince = now;
            _log($"Preview: {NameOf(pick)} was ready after {time}, with {_stage.Count} in the window.");
            return;
        }

        _log($"Preview: stopped loading {NameOf(pick)} after {time}.");
        if (load == PreviewLoad.Ready) Clear();
        else _there = null;
    }

    private void Clear()
    {
        _stage.Clear();
        (_there, _readySince) = (null, null);
    }

    private static string NameOf(Pick pick) => pick.Boss is { } boss ? $"the boss '{boss}'" : pick.Character is null ? "the usual character" : $"'{pick.Character}' with {(pick.Guitar is null ? "the usual guitar" : $"'{pick.Guitar}'")}";
}
