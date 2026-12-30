namespace StageHero.Shop;

public enum LookWindowState
{
    /// <summary>There is nothing to show of this one.</summary>
    Nothing,
    Loading,
    Shown,
}

/// <summary>
/// Keeps the picture of the selected look moving while the shop is open. All the work is done on another thread, one picture at a time,
/// and only finished ones are given to the game. If it fails with a look, that one has no picture until the game is restarted, and can still be bought.
/// </summary>
public sealed class LookWindow
{
    /// <summary>How many seconds a picture stays.</summary>
    private const double Frame = 1 / 30.0;

    /// <summary>For how long the picture of the look before may still be there, so that nothing flickers if the next one is quick.</summary>
    public const double Grace = 0.12;

    private readonly Func<string, LookArt?> _artOf;
    private readonly Action<byte[]> _show;
    private readonly Action<string> _logError;
    private readonly Func<Action, Task> _run;
    private readonly byte[] _pixels = new byte[LaneFrame.Width * LaneFrame.Height * 4]; // only used by the work, or while there is none
    private readonly HashSet<LookScene> _failed = new();
    private Dictionary<string, Floor?> _floors = new(); // the same
    private LookScene? _wanted;
    private double _wantedSince;
    private LookScene? _shown;
    private Task? _work;
    private LookScene? _working;
    private double _nextFrame;

    /// <param name="artOf">What there is to show of a look, by its Id, or null.</param>
    /// <param name="show">Gives a picture to the game, in the size of a <see cref="LaneFrame"/>. The points in it change after that.</param>
    /// <param name="run">Does work on another thread.</param>
    public LookWindow(Func<string, LookArt?> artOf, Action<byte[]> show, Action<string> logError, Func<Action, Task>? run = null)
    {
        _artOf = artOf;
        _show = show;
        _logError = logError;
        _run = run ?? Task.Run;
    }

    public LookWindowState State { get; private set; }

    /// <summary>Call this every frame.</summary>
    /// <param name="scene">What to show, or null while the shop is closed.</param>
    public void Update(LookScene? scene, double now)
    {
        if (scene is null && _wanted is null) return;
        if (scene != _wanted) (_wanted, _wantedSince, _nextFrame) = (scene, now, now);
        if (scene is null)
        {
            _floors = new Dictionary<string, Floor?>(); // they need a lot of memory
            State = LookWindowState.Nothing;
            return;
        }

        if (_work is { IsCompleted: true }) Finish();
        if (_failed.Contains(scene) || _artOf(scene.Selected) is null)
        {
            State = LookWindowState.Nothing;
            return;
        }

        if (_work is null && now >= _nextFrame) Begin(scene, now);
        if (_work is { IsCompleted: true }) Finish();
        if (State == LookWindowState.Nothing || _shown != scene && now - _wantedSince >= Grace) State = LookWindowState.Loading;
    }

    private void Begin(LookScene scene, double now)
    {
        var floors = _floors; // the shop can be closed before this is done
        (_working, _nextFrame) = (scene, now + Frame);
        _work = _run(() => LaneFrame.Draw(FloorOf(scene.Lane, floors), ArtOf(scene.Power)?.Light?.Invoke(now), ArtOf(scene.Notes)?.Note, now, _pixels));
    }

    private void Finish()
    {
        var (work, scene) = (_work!, _working!);
        (_work, _working) = (null, null);
        try
        {
            work.GetAwaiter().GetResult();
            if (scene != _wanted) return;
            _show(_pixels);
            (_shown, State) = (scene, LookWindowState.Shown);
        }
        catch (Exception error)
        {
            _failed.Add(scene);
            _logError($"There is no picture of '{scene.Selected}' in the shop until the game is restarted, because it failed. The rest of the shop works. {error}");
        }
    }

    private Floor? FloorOf(string? id, Dictionary<string, Floor?> floors)
    {
        if (id is null) return null;
        return floors.TryGetValue(id, out var floor) ? floor : floors[id] = ArtOf(id)?.Floor?.Invoke();
    }

    private LookArt? ArtOf(string? id) => id is null ? null : _artOf(id);
}
