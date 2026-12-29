namespace StageHero.Guitar;

/// <summary>
/// Runs the guitar test: which guitar it is about, what is still missing, and when the panel shows and hides.
/// Uses no game types, so it can be tested without the game. Times are in seconds on any steady clock.
/// </summary>
public sealed class GuitarTest
{
    /// <summary>The panel hides after this long without a new control, so a broken control cannot keep it up.</summary>
    public const double IdleSeconds = 60;

    /// <summary>How long the finished result stays up.</summary>
    public const double FinishedSeconds = 8;

    private readonly bool _showOnStart;
    private readonly Action<string> _log;
    private readonly Dictionary<int, GuitarCheck> _checks = new();
    private GuitarCheck? _check;
    private bool _hiddenByPlayer;
    private bool _inSong;
    private double _hideAt;

    public GuitarTest(bool showOnStart, double now, Action<string> log)
    {
        _showOnStart = showOnStart;
        _log = log;
        Visible = showOnStart;
        _hideAt = now + IdleSeconds;
    }

    public bool Visible { get; private set; }

    /// <summary>The panel is about to hide by itself.</summary>
    public bool HidesSoon { get; private set; }

    /// <summary>The guitar shown, or null when none is connected.</summary>
    public int? GuitarId { get; private set; }
    public string GuitarName { get; private set; } = "";

    /// <summary>The latest reading of the guitar shown.</summary>
    public GuitarReading Reading { get; private set; }
    public GuitarControls Seen => _check?.Seen ?? GuitarControls.None;
    public GuitarControls Missing => GuitarControls.All & ~Seen;

    /// <summary>The player pressed the show/hide key.</summary>
    public void Toggle(double now)
    {
        _hiddenByPlayer = Visible;
        if (Visible)
        {
            Hide();
            return;
        }

        Visible = true;
        Reading = default; // nothing was read while hidden, so the last reading is out of date
        _hideAt = now + IdleSeconds;
    }

    /// <summary>Gets the panel out of the way when a song starts. The key can still bring it back.</summary>
    public void SetInSong(bool inSong)
    {
        if (inSong && !_inSong) Hide();
        _inSong = inSong;
    }

    /// <summary>
    /// Shows this guitar. Every guitar keeps its own results, so players trading strums on two guitars do not
    /// reset each other.
    /// </summary>
    /// <param name="id">Unity's id for the connection. A guitar that reconnects gets a new one and starts again.</param>
    public void UseGuitar(int id, string name, string layout, double now)
    {
        var firstGuitar = _checks.Count == 0;
        if (!_checks.TryGetValue(id, out _check))
        {
            _check = new GuitarCheck();
            _checks.Add(id, _check);
            _log($"Guitar connected: {name} (layout {layout}).");

            // Only a new guitar restarts the countdown. If every switch did, two people playing would keep the panel up.
            _hideAt = now + IdleSeconds;
        }

        GuitarId = id;
        GuitarName = name;
        Reading = default;

        // The panel may have timed out before the player switched their guitar on. Later guitars do not bring it
        // back, because a guitar that drops out and reconnects during a song must not cover the screen.
        if (firstGuitar && _showOnStart && !_hiddenByPlayer && !_inSong) Visible = true;
    }

    public void NoGuitar()
    {
        if (GuitarId is null) return;
        LogMissing();
        _log($"Guitar disconnected: {GuitarName}.");
        GuitarId = null;
        GuitarName = "";
        Reading = default;
        _check = null;
    }

    public void Add(in GuitarReading reading, double now)
    {
        if (_check is null) return;
        Reading = reading;

        var added = _check.Add(reading);
        if (added == GuitarControls.None) return;

        _log($"Guitar control works: {GuitarControlNames.List(added)}.");
        if (Missing == GuitarControls.None) _log("Guitar test finished: all nine controls work.");
        _hideAt = now + (Missing == GuitarControls.None ? FinishedSeconds : IdleSeconds);
    }

    /// <summary>Hides the panel when its time is up.</summary>
    public void Tick(double now)
    {
        HidesSoon = _hideAt - now <= FinishedSeconds;
        if (now >= _hideAt) Hide();
    }

    /// <summary>Logs what is still missing, for a test that ends while the panel is showing.</summary>
    public void LogMissing()
    {
        if (Visible && GuitarId is not null && Missing != GuitarControls.None) _log($"Not seen working yet on {GuitarName}: {GuitarControlNames.List(Missing)}.");
    }

    private void Hide()
    {
        LogMissing();
        Visible = false;
    }
}
