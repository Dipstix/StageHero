namespace StageHero.Careers;

using StageHero.Songs; // in here because the game has a namespace called Song, which would win over ours

/// <summary>Keeps the note of a boss on the campaign page for a while, in the place where the page tells about that boss.</summary>
public sealed class NoteCard
{
    /// <summary>As long as the news about the song.</summary>
    public const double Seconds = 20;

    private BossNote? _note;
    private double? _until;

    /// <summary>There is one that the player can still read.</summary>
    public bool IsOn => _note is not null;

    /// <summary>A new one takes the place of the last.</summary>
    public void Put(BossNote note) => (_note, _until) = (note, null);

    public void Clear() => _note = null;

    /// <summary>Gives the note if it belongs to what the player looks at. Its time starts now, so one from before a scene is not missed.</summary>
    public BossNote? Read(Level level, int? stage, double now)
    {
        if (_note is null) return null;
        _until ??= now + Seconds;
        if (now >= _until) Clear();
        return _note is { } note && note.Level == level && note.Stage == stage ? note : null;
    }
}
