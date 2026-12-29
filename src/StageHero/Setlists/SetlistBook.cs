namespace StageHero.Setlists;

using StageHero.Songs; // in here because the game has a namespace called Song, which would win over ours

/// <summary>Songs that the player wants to play in a row.</summary>
/// <param name="Songs">Their Ids. Some may not be in the game now, for example without the mod that adds them.</param>
public sealed record Setlist(string Name, IReadOnlyList<string> Songs);

/// <summary>What is in the player's file. They can change the names in it.</summary>
public sealed record SavedSetlists(int Version, IReadOnlyList<Setlist> Setlists);

/// <summary>The setlists that the player made. Each change is saved at once.</summary>
public sealed class SetlistBook
{
    public const int MostSongs = 30;
    public const int MostSetlists = 20;
    public const string FileName = "setlists.json";

    private const int CurrentVersion = 1;

    private readonly Dictionary<string, Song> _songs;
    private readonly SaveFile<SavedSetlists> _file;
    private readonly Action<string> _logError;
    private readonly List<Setlist> _setlists = new();
    private readonly bool _canSave = true;

    /// <param name="songs">Every song that can be in one.</param>
    /// <param name="folder">Where the file is.</param>
    public SetlistBook(IReadOnlyList<Song> songs, string folder, Action<string> logError)
    {
        _songs = songs.ToDictionary(song => song.Id);
        _file = new SaveFile<SavedSetlists>(Path.Combine(folder, FileName), CurrentVersion, saved => saved.Setlists is { } lists && lists.All(list => list is { Name: not null, Songs: not null } && !list.Songs.Contains(null!)));
        _logError = logError;
        try
        {
            if (_file.Load(out var problem) is { } saved) _setlists.AddRange(saved.Setlists);
            if (problem is null) return;
            logError($"The saved setlists could not be read, so their backup is used. {problem.Message}");
            Problem = "Your setlists could not be read, so their backup is used. Your last change may be missing.";
        }
        catch (Exception error)
        {
            // Saving now would replace setlists that someone may still be able to repair.
            _canSave = IsSaved = false;
            logError($"The saved setlists could not be read, so nothing is saved until this is solved and the game is restarted. {error.Message}");
            Problem = "Your setlists could not be read, so changes are not saved now. Restart to try again, or see BepInEx\\LogOutput.log.";
        }
    }

    /// <summary>What the player should know about their file, or null.</summary>
    public string? Problem { get; private set; }

    public IReadOnlyList<Setlist> Setlists => _setlists;

    /// <summary>What the player changes is still there after a restart.</summary>
    public bool IsSaved { get; private set; } = true;

    public bool IsFull => _setlists.Count >= MostSetlists;

    /// <summary>The songs of a setlist that are in the game now.</summary>
    public IReadOnlyList<Song> SongsIn(Setlist setlist) => setlist.Songs.Where(_songs.ContainsKey).Select(id => _songs[id]).ToList();

    /// <summary>A setlist without songs, which is only saved once it has one.</summary>
    public Setlist Add()
    {
        var number = Enumerable.Range(1, _setlists.Count + 1).First(number => _setlists.All(list => !list.Name.Equals(NameOf(number), StringComparison.OrdinalIgnoreCase)));
        var setlist = new Setlist(NameOf(number), Array.Empty<string>());
        _setlists.Add(setlist);
        return setlist;

        static string NameOf(int number) => $"Setlist {number}";
    }

    /// <summary>Puts a song at the end of a setlist, or takes it out if it is in there. Only songs that are in the game now count for how
    /// many there are, because the player sees no others. So taking out the last of those empties the setlist.</summary>
    /// <returns>What the setlist is now, which is the same one if it is full.</returns>
    public Setlist Toggle(Setlist setlist, Song song)
    {
        var isIn = setlist.Songs.Contains(song.Id);
        if (!isIn && SongsIn(setlist).Count >= MostSongs) return setlist;
        var changed = setlist with { Songs = (isIn ? setlist.Songs.Where(id => id != song.Id) : setlist.Songs.Append(song.Id)).ToList() };
        if (SongsIn(changed).Count == 0) changed = changed with { Songs = Array.Empty<string>() };
        _setlists[_setlists.FindIndex(list => ReferenceEquals(list, setlist))] = changed;
        Save();
        return changed;
    }

    /// <summary>Drops the setlists that the player left without songs.</summary>
    public void Tidy() => _setlists.RemoveAll(list => list.Songs.Count == 0);

    private void Save()
    {
        if (!_canSave) return;
        try
        {
            _file.Save(new SavedSetlists(CurrentVersion, _setlists.Where(list => list.Songs.Count > 0).ToList()));
            Problem = null;
            IsSaved = true;
        }
        catch (Exception error)
        {
            _logError($"The setlists could not be saved. {error}");
            IsSaved = false;
            Problem = "Your setlists are not being saved! See BepInEx\\LogOutput.log.";
        }
    }
}
