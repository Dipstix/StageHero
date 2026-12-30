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
    private readonly IReadOnlyList<string> _lanes;
    private readonly Dictionary<string, FloorWork> _floors = new();
    private LookScene? _wanted;
    private double _wantedSince;
    private LookScene? _shown;
    private Task? _work;
    private LookScene? _working;
    private double _nextFrame;

    /// <param name="artOf">What there is to show of a look, by its Id, or null.</param>
    /// <param name="show">Gives a picture to the game, in the size of a <see cref="LaneFrame"/>. The points in it change after that.</param>
    /// <param name="lanes">The Ids of all lanes in the shop. They are drawn one after the other while the player looks around, because that takes a second for each.</param>
    /// <param name="run">Does work on another thread.</param>
    public LookWindow(Func<string, LookArt?> artOf, Action<byte[]> show, Action<string> logError, IEnumerable<string> lanes, Func<Action, Task>? run = null)
    {
        _artOf = artOf;
        _show = show;
        _logError = logError;
        _lanes = lanes.ToList();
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
            State = LookWindowState.Nothing;
            return;
        }

        if (_work is { IsCompleted: true }) Finish();
        if (_failed.Contains(scene) || _artOf(scene.Selected) is null)
        {
            State = LookWindowState.Nothing;
            return;
        }

        PrepareFloor(scene.Lane);
        if (_work is null && now >= _nextFrame && (scene.Lane is null || _floors.TryGetValue(scene.Lane, out var floor) && floor.Work.IsCompleted)) Begin(scene, now);
        if (_work is { IsCompleted: true }) Finish();
        if (State == LookWindowState.Nothing || _shown != scene && now - _wantedSince >= Grace) State = LookWindowState.Loading;
    }

    private void Begin(LookScene scene, double now)
    {
        var lane = scene.Lane is { } id ? _floors[id] : null;
        (_working, _nextFrame) = (scene, now + Frame);
        _work = _run(() => LaneFrame.Draw(lane?.Take(), ArtOf(scene.Power)?.Light?.Invoke(now), ArtOf(scene.Notes)?.Note, now, _pixels));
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

    /// <summary>Starts on the next floor, and first on the one that is needed now. They are kept until the game closes.</summary>
    private void PrepareFloor(string? needed)
    {
        if (_floors.Values.Any(floor => !floor.Work.IsCompleted)) return;
        var next = needed is not null && !_floors.ContainsKey(needed) ? needed : _lanes.FirstOrDefault(id => !_floors.ContainsKey(id));
        if (next is not null) _floors[next] = new FloorWork(ArtOf(next)?.Floor, _run);
    }

    private LookArt? ArtOf(string? id) => id is null ? null : _artOf(id);

    private sealed class FloorWork
    {
        private Floor? _floor;

        /// <param name="make">Null if there is no such floor, and then it is the usual one.</param>
        public FloorWork(Func<Floor>? make, Func<Action, Task> run) => Work = make is null ? Task.CompletedTask : run(() => _floor = make());

        public Task Work { get; }

        /// <summary>Throws if it could not be made.</summary>
        public Floor? Take()
        {
            Work.GetAwaiter().GetResult();
            return _floor;
        }
    }
}
