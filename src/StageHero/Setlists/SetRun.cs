namespace StageHero.Setlists;

public enum SetChange { None, Over, FailedToStart }

/// <summary>What the player got for one song of a set.</summary>
/// <param name="Accuracy">How much of it they hit. It only has to be more for a better song.</param>
public readonly record struct SetScore(int Stars, float Accuracy);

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
    private bool _isScored; // the song whose results are up
    private int _size;
    private int _played; // to the results screen
    private readonly List<(string Title, SetScore Score)> _scores = new(); // of those that could be read

    /// <summary>What is being played, or null.</summary>
    public SetToPlay? Set { get; private set; }

    /// <summary>The game has not left the menu yet.</summary>
    public bool Starting { get; private set; }

    /// <summary>How the last set went, for a set of more than one song that the player did not leave during the first one, or null.</summary>
    public string? Summary => _size < 2 || _played == 0 ? null : SetTexts.Summary(_played, _size, _scores);

    /// <summary>The last set had at least three songs, and the player got to the end of it.</summary>
    public bool WasWholeShow => _size >= 3 && _played >= _size;

    /// <summary>The results are up, and nobody has read yet what is in them.</summary>
    public bool WantsScore => Set is not null && _wasInResults && !_isScored && _played <= _size;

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
        _scores.Clear();
    }

    /// <summary>What the results say about the song that has just been played.</summary>
    public void Score(SetScore score)
    {
        if (!WantsScore) return;
        _isScored = true;
        _scores.Add((Set!.Songs[_played - 1].Title, score with { Stars = Math.Clamp(score.Stars, 0, SetTexts.MostStars) }));
    }

    /// <summary>The game could not load or set up a song of the set, and is on its way back to the menu.</summary>
    public void Fail() => _hasFailed = true;

    public SetChange Update(bool inMenu, bool inResults, bool loading, double now)
    {
        if (Set is null) return SetChange.None;
        if (inResults && !_wasInResults) (_played, _isScored) = (_played + 1, false);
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
