namespace StageHero.Updates;

/// <summary>What is in the file.</summary>
/// <param name="Checked">When GitHub was last asked, also if there was no answer.</param>
/// <param name="Latest">The newest version that it has named, or null.</param>
/// <param name="Dismissed">The version that the player does not want to hear about, or null.</param>
public sealed record SavedUpdates(int Version, DateTimeOffset Checked, string? Latest, string? Dismissed);

/// <summary>Remembers when GitHub was asked for the newest version and what it said, so that this is not needed more than once a day.</summary>
public sealed class UpdateBook
{
    public const string FileName = "updates.json";

    private const int CurrentVersion = 1;
    private static readonly TimeSpan Wait = TimeSpan.FromDays(1);

    private readonly SaveFile<SavedUpdates> _file;
    private DateTimeOffset _checked;

    /// <param name="folder">Where the file is.</param>
    public UpdateBook(string folder) => _file = new SaveFile<SavedUpdates>(Path.Combine(folder, FileName), CurrentVersion, _ => true);

    public ReleaseVersion? Latest { get; private set; }

    public ReleaseVersion? Dismissed { get; private set; }

    /// <summary>A file that makes no sense counts as none, because it has nothing that the player would miss. Throws if it cannot be read at all.</summary>
    public void Load()
    {
        SavedUpdates? saved = null;
        try { saved = _file.Load(out _); }
        catch (Exception error) when (error is InvalidDataException or NotSupportedException) { }

        if (saved is null) return;
        (_checked, Latest, Dismissed) = (saved.Checked, ReleaseVersion.Read(saved.Latest), ReleaseVersion.Read(saved.Dismissed));
    }

    /// <summary>A day has passed. If the clock of the PC was turned back, the time in the file is no use.</summary>
    public bool IsDue(DateTimeOffset now) => _checked > now || now - _checked >= Wait;

    /// <summary>GitHub is about to be asked.</summary>
    public void Asks(DateTimeOffset now)
    {
        _checked = now;
        Save();
    }

    public void Found(ReleaseVersion latest)
    {
        Latest = latest;
        Save();
    }

    public void Dismiss(ReleaseVersion version)
    {
        Dismissed = version;
        Save();
    }

    private void Save() => _file.Save(new SavedUpdates(CurrentVersion, _checked, Latest?.ToString(), Dismissed?.ToString()));
}
