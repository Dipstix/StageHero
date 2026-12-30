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
/// If that is the lane that the player wears, the others are shown on the usual one.
/// </summary>
public sealed class LookWindow
{
    /// <summary>How many seconds a picture stays. A guitar turns slowly, and its pictures are more work.</summary>
    private const double Frame = 1 / 30.0, WholeFrame = 1 / 20.0;

    /// <summary>For how long the picture of the look before may still be there, so that nothing flickers if the next one is quick. Only the highway stays: a guitar under the name of another would be wrong.</summary>
    public const double Grace = 0.12;

    private readonly Func<string, LookArt?> _artOf;
    private readonly Action<byte[]> _show;
    private readonly Action<string> _logError;
    private readonly Action? _forget;
    private readonly Func<Action, Task> _run;
    private readonly byte[] _pixels = new byte[LaneFrame.Width * LaneFrame.Height * 4]; // only used by the work, or while there is none
    private readonly HashSet<LookScene> _failed = new();
    private readonly IReadOnlyList<string> _lanes;
    private readonly Dictionary<string, FloorWork> _floors = new();
    private LookScene? _wanted;
    private double _wantedSince;
    private LookScene? _shown;
    private Task? _work;
    private LookScene? _working;
    private double _nextFrame;
    private bool _mustForget;

    /// <param name="artOf">What there is to show of a look, by its Id, or null.</param>
    /// <param name="show">Gives a picture to the game, in the size of a <see cref="LaneFrame"/>. The points in it change after that.</param>
    /// <param name="lanes">The Ids of all lanes in the shop. They are drawn one after the other while the player looks around, because that takes a second for each.</param>
    /// <param name="forget">Lets go of the memory that is only needed while the shop is open. The floors stay.</param>
    /// <param name="run">Does work on another thread.</param>
    public LookWindow(Func<string, LookArt?> artOf, Action<byte[]> show, Action<string> logError, IEnumerable<string> lanes, Action? forget = null, Func<Action, Task>? run = null)
    {
        _artOf = artOf;
        _show = show;
        _logError = logError;
        _lanes = lanes.ToList();
        _forget = forget;
        _run = run ?? Task.Run;
    }

    public LookWindowState State { get; private set; }

    /// <summary>Call this every frame.</summary>
    /// <param name="scene">What to show, or null while the shop is closed.</param>
    public void Update(LookScene? scene, double now)
    {
        if (scene is null && !_mustForget) return;
        if (scene != _wanted) (_wanted, _wantedSince, _nextFrame) = (scene, now, now);
        if (_work is { IsCompleted: true }) Finish();
        _mustForget = scene is not null || _work is not null;
        if (scene is null)
        {
            State = LookWindowState.Nothing;
            if (!_mustForget) _forget?.Invoke(); // not before the work is done, because that still uses it
            return;
        }

        PrepareFloor(scene.Lane);
        var floor = scene.Lane is null ? null : _floors.GetValueOrDefault(scene.Lane);
        if (_failed.Contains(scene) || _artOf(scene.Selected) is null || scene.Selected == scene.Lane && floor is { HasFailed: true })
        {
            State = LookWindowState.Nothing;
            return;
        }

        if (_work is null && now >= _nextFrame && (scene.Lane is null || floor is { Work.IsCompleted: true })) Begin(scene, now);
        if (_work is { IsCompleted: true }) Finish();
        if (State == LookWindowState.Nothing || _shown != scene && (now - _wantedSince >= Grace || HasNoLane(scene) || HasNoLane(_shown))) State = LookWindowState.Loading;
    }

    private void Begin(LookScene scene, double now)
    {
        var lane = scene.Lane is { } id ? _floors[id] : null;
        var whole = ArtOf(scene.Selected)?.Whole;
        (_working, _nextFrame) = (scene, now + (whole is null ? Frame : WholeFrame));
        var since = now - _wantedSince;
        _work = _run(whole is not null ? () => whole(since, _pixels) : () => LaneFrame.Draw(lane?.Floor, ArtOf(scene.Power)?.Light?.Invoke(now), ArtOf(scene.Notes)?.Note, now, _pixels));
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
            LogFailure(scene.Selected, error);
        }
    }

    private void LogFailure(string id, Exception error) => _logError($"There is no picture of '{id}' in the shop until the game is restarted, because it failed. The rest of the shop works. {error}");

    /// <summary>Starts on the next floor, and first on the one that is needed now. They are kept until the game closes.</summary>
    private void PrepareFloor(string? needed)
    {
        foreach (var (id, floor) in _floors) if (floor.TakeError() is { } error) LogFailure(id, error);
        if (_floors.Values.Any(floor => !floor.Work.IsCompleted)) return;
        var next = needed is not null && !_floors.ContainsKey(needed) ? needed : _lanes.FirstOrDefault(id => !_floors.ContainsKey(id));
        if (next is not null) _floors[next] = new FloorWork(ArtOf(next)?.Floor, _run);
    }

    private bool HasNoLane(LookScene? scene) => ArtOf(scene?.Selected)?.Whole is not null;

    private LookArt? ArtOf(string? id) => id is null ? null : _artOf(id);

    private sealed class FloorWork
    {
        private bool _isLogged;

        /// <param name="make">Null if there is no such floor, and then it is the usual one.</param>
        public FloorWork(Func<Floor>? make, Func<Action, Task> run) => Work = make is null ? Task.CompletedTask : run(() => Floor = make());

        public Task Work { get; }

        /// <summary>Null for the usual one, also if it could not be made.</summary>
        public Floor? Floor { get; private set; }

        public bool HasFailed => Work.IsFaulted;

        /// <summary>Why it could not be made, but only the first time.</summary>
        public Exception? TakeError()
        {
            if (!HasFailed || _isLogged) return null;
            _isLogged = true;
            return Work.Exception!.GetBaseException();
        }
    }
}
