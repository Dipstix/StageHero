namespace StageHero.Setlists;

public enum SetChange { None, Over, FailedToStart }

/// <summary>
/// Follows a set from its start until the menu is back. The game itself goes from song to song, so nothing else has to be
/// done in between.
/// </summary>
public sealed class SetRun
{
    private const double SecondsToStart = 5;

    private double _startedAt;
    private bool _wasInResults;
    private bool _hasFailed;
    private int _size;
    private int _played; // to the results screen

    /// <summary>What is being played, or null.</summary>
    public SetToPlay? Set { get; private set; }

    /// <summary>The game has not left the menu yet.</summary>
    public bool Starting { get; private set; }

    /// <summary>How the last set went, for a set of more than one song that the player did not leave during the first one, or null.</summary>
    public string? Summary => _size < 2 || _played == 0 ? null : _played >= _size ? $"That was the whole set, all {_size} songs of it!" : $"You played {_played} of the {_size} songs.";

    /// <summary>The title of the song that the game could not start, if that ended the last set.</summary>
    public string? FailedSong { get; private set; }

    public void Start(SetToPlay set, double now)
    {
        Set = set;
        Starting = true;
        (_size, _played) = (set.Songs.Count, 0);
        _startedAt = now;
        _wasInResults = _hasFailed = false;
        FailedSong = null;
    }

    /// <summary>The game could not load or set up a song of the set, and is on its way back to the menu.</summary>
    public void Fail() => _hasFailed = true;

    public SetChange Update(bool inMenu, bool inResults, bool loading, double now)
    {
        if (Set is null) return SetChange.None;
        if (inResults && !_wasInResults) _played++;
        _wasInResults = inResults;

        if (!inMenu)
        {
            Starting = false;
            return SetChange.None;
        }

        if (!Starting) return End(_hasFailed ? SetChange.FailedToStart : SetChange.Over);
        return !loading && now - _startedAt >= SecondsToStart ? End(SetChange.FailedToStart) : SetChange.None;
    }

    private SetChange End(SetChange how)
    {
        if (how == SetChange.FailedToStart) FailedSong = Set!.Songs[Math.Min(_played, _size - 1)].Title;
        Set = null;
        Starting = false;
        return how;
    }
}
