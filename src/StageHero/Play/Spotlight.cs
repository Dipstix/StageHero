namespace StageHero.Play;

/// <summary>Who of the performers becomes the boss of a song, and which shots of the venue are theirs.</summary>
public sealed class Spotlight
{
    private string? _figure;
    private IntPtr _player;
    private bool _isTaken;
    private int _shots;

    /// <summary>The boss of the song, or null if it has none.</summary>
    public string? Figure => _figure;

    /// <summary>A song is about to be set up.</summary>
    /// <param name="figure">The boss of the song, or null if it has none.</param>
    /// <param name="player">The profile of the player.</param>
    public void Begin(string? figure, IntPtr player)
    {
        (_figure, _player) = (figure, player);
        (_isTaken, _shots) = (false, 0);
    }

    /// <summary>Someone with a guitar or a bass has come on stage.</summary>
    /// <param name="profile">Theirs, or null if it is someone the game has made up. In a guitar battle the rival has one too.</param>
    /// <returns>Who they are to be from now on. That is only for the first who is not the player.</returns>
    public string? FigureFor(IntPtr? profile)
    {
        if (_figure is null || _isTaken || profile == _player) return null;
        _isTaken = true;
        return _figure;
    }

    /// <summary>Two out of three shots are of the boss, and at the climax all of them, until they are beaten.</summary>
    public bool TakesNextShot(bool isBeaten, bool isClimax = false) => _isTaken && !isBeaten && (_shots++ % 3 != 2 || isClimax);

    /// <summary>Which camera of the boss to use when the game has chosen one of the other guitarist.</summary>
    /// <param name="own">The cameras of the boss.</param>
    /// <param name="current">The one that is on. It is only used again if there is no other.</param>
    /// <param name="chance">From 0 to 1.</param>
    /// <returns>Its place in the list, or null if the boss has none.</returns>
    public static int? Instead(IReadOnlyList<IntPtr> own, IntPtr current, double chance)
    {
        var places = Enumerable.Range(0, own.Count).Where(i => own[i] != current).ToList();
        if (places.Count == 0) return own.Count == 0 ? null : 0;
        return places[Math.Min(places.Count - 1, (int)(chance * places.Count))];
    }
}
