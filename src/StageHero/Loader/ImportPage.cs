using StageHero.Play;

namespace StageHero.Loader;

/// <summary>One folder with songs.</summary>
/// <param name="Songs">How many it has, or null while nobody has looked.</param>
/// <param name="ForCareers">How many of them the careers can use.</param>
public sealed record SongPlace(string Folder, int? Songs = null, int ForCareers = 0);

/// <summary>How much of a career is there.</summary>
public sealed record CareerCount(string Name, int Songs, int Count)
{
    public bool IsReady => Songs == Count;
}

/// <param name="Places">In the order in which they were asked for.</param>
public sealed record SongsFound(IReadOnlyList<SongPlace> Places, IReadOnlyList<CareerCount> Careers);

public enum ImportKind { Place, Found, Search, Copied }

/// <param name="Place">For a place of the player, or one that was found.</param>
public sealed record ImportLine(ImportKind Kind, SongPlace? Place = null);

/// <summary>What the page needs from the PC. The two that look for songs run beside the game and take their time. When the player leaves the page they
/// have to end at once with an <see cref="OperationCanceledException"/>, because a song may come next.</summary>
/// <param name="Save">Writes the setting.</param>
/// <param name="Look">Counts the songs in these folders, until the player leaves.</param>
/// <param name="Search">Goes through all drives, says how many songs it has so far, and gives the folders that a career can use. The first token stops the search, and then it gives what it has. The second is for a player who leaves.</param>
/// <param name="Copied">The text that the player has copied.</param>
/// <param name="Open">Shows a folder in the File Explorer.</param>
public sealed record ImportTools(Action<string> Save, Func<IReadOnlyList<string>, CancellationToken, SongsFound> Look, Func<Action<int>, CancellationToken, CancellationToken, IReadOnlyList<SongPlace>> Search, Func<string> Copied, Action<string> Open);

/// <summary>
/// The page where the player says where their own songs are, without typing: it looks for them on the PC, or takes a folder that
/// they have copied. The songs are read where they are, so nothing is ever copied, moved or deleted. The game reads its songs when
/// it starts, so new ones are there after a restart.
/// </summary>
public sealed class ImportPage
{
    private readonly ImportTools _tools;
    private readonly string _game;
    private readonly string _atStart;
    private readonly List<string> _folders;
    private IReadOnlyList<SongPlace> _found = Array.Empty<SongPlace>();
    private Task<SongsFound>? _looking;
    private Task<IReadOnlyList<SongPlace>>? _searching;
    private CancellationTokenSource? _stop;
    private CancellationTokenSource? _leaveSearch;
    private CancellationTokenSource? _leaveCount;
    private SongsFound? _seen;
    private volatile int _soFar;
    private bool _hasSearched;
    private bool _wasLeft;

    /// <param name="setting">See <see cref="SongPlaces"/>.</param>
    /// <param name="gameFolder">Where the game is.</param>
    public ImportPage(string setting, string gameFolder, ImportTools tools)
    {
        (_tools, _game) = (tools, gameFolder);
        _folders = SongPlaces.Read(setting, gameFolder).ToList();
        _atStart = SongPlaces.Write(_folders, gameFolder);
        Lines = MakeLines();
    }

    public IReadOnlyList<ImportLine> Lines { get; private set; }

    public int Selected { get; private set; }

    public ImportLine Line => Lines[Selected];

    /// <summary>The careers with the songs that the player has now, or null while they are being counted.</summary>
    public IReadOnlyList<CareerCount>? Careers => _seen?.Careers;

    public bool IsSearching => _searching is not null;

    /// <summary>The player has stopped the search, and it still reads what it has found.</summary>
    public bool IsStopping => IsSearching && _stop is { IsCancellationRequested: true };

    /// <summary>How many songs the search has found so far.</summary>
    public int SoFar => _soFar;

    public bool HasSearched => _hasSearched;

    /// <summary>The game has to be started again before the songs are there.</summary>
    public bool NeedsRestart => SongPlaces.Write(_folders, _game) != _atStart;

    /// <summary>What just happened, or null.</summary>
    public string? News { get; private set; }

    /// <summary>The news is that something did not work.</summary>
    public bool IsProblem { get; private set; }

    public bool IsOurs(SongPlace place) => SongPlaces.IsOurs(place.Folder, _game);

    /// <summary>The player opens the page.</summary>
    public void Enter()
    {
        (News, _wasLeft) = (null, false);
        if (_seen is null && _looking is null) Look();
    }

    /// <summary>The player leaves it, so nothing goes on beside the game.</summary>
    public void Leave()
    {
        _stop?.Cancel();
        _leaveSearch?.Cancel();
        _leaveCount?.Cancel();
        _wasLeft = true;
        if (_seen is null) _looking = null; // so that it starts again when the player comes back
    }

    /// <summary>Call this every frame while the page is open. The game can close and open it by itself, and then nobody calls <see cref="Enter"/>.</summary>
    public void Update()
    {
        if (_wasLeft) Enter();
        if (_looking is { IsCompleted: true } looked)
        {
            _looking = null;
            if (looked.IsCompletedSuccessfully) _seen = looked.Result;
            else Say($"The songs could not be counted. {looked.Exception?.InnerException?.Message}", isProblem: true);
            Lines = MakeLines();
        }

        if (_searching is not { IsCompleted: true } searched) return;
        var wasStopped = _stop is { IsCancellationRequested: true };
        (_searching, _stop) = (null, null);
        if (searched.IsCanceled) Say("The search was stopped when you left this page.");
        else if (searched.IsCompletedSuccessfully)
        {
            _hasSearched = true;
            _found = searched.Result;
            Refresh();
            if (New.Count == 0) Say(wasStopped ? "The search was stopped before it found anything new." : _found.Count == 0 ? "No songs for the careers were found on this PC." : "Nothing new. You have added everything that was found.");
            else
            {
                Say(New.Count == 1 ? "Found one folder. Press green to add it." : $"Found {New.Count} folders. Press green on one to add it.");
                Selected = Lines.ToList().FindIndex(line => line.Kind == ImportKind.Found);
            }
        }
        else Say($"The search did not work. {searched.Exception?.InnerException?.Message}", isProblem: true);
    }

    /// <summary>Strums, and yellow to take a folder out of the list.</summary>
    /// <returns>Whether something changed.</returns>
    public bool Press(MenuButton button, MenuPhase phase)
    {
        if (button == MenuButton.Yellow && phase == MenuPhase.Press) return Remove();
        if (phase is not (MenuPhase.Press or MenuPhase.Repeat)) return false;
        var step = button switch { MenuButton.Up => -1, MenuButton.Down => 1, _ => 0 };
        if (step == 0) return false;
        News = null;
        Selected = (Selected + step + Lines.Count) % Lines.Count;
        return true;
    }

    /// <summary>The selected folder can be taken out. The one that the mod has made stays if it is the only one.</summary>
    public bool CanRemove => Line is { Kind: ImportKind.Place, Place: { } place } && (_folders.Count > 1 || !IsOurs(place));

    /// <summary>Green.</summary>
    /// <returns>Whether it did something.</returns>
    public bool Take()
    {
        switch (Line)
        {
            case { Kind: ImportKind.Place, Place: { } place }:
                if (!Directory.Exists(place.Folder)) return Say("This folder is not there now.", isProblem: true);
                _tools.Open(place.Folder);
                return true;
            case { Kind: ImportKind.Found, Place: { } place }:
                return Add(place.Folder);
            case { Kind: ImportKind.Search }:
                if (IsSearching) _stop!.Cancel();
                else Search();
                return true;
            default:
                return AddCopied();
        }
    }

    private bool Remove()
    {
        if (!CanRemove) return false;
        _folders.RemoveAll(folder => folder.Equals(Line.Place!.Folder, StringComparison.OrdinalIgnoreCase));
        if (_folders.Count == 0) _folders.Add(SongPlaces.Ours(_game));
        Changed();
        Say("Taken out of the list. The folder and its songs stay as they are.");
        return true;
    }

    private bool AddCopied()
    {
        var text = (_tools.Copied() ?? "").Trim().Trim('"').Trim();
        if (text.StartsWith("file:///", StringComparison.OrdinalIgnoreCase)) text = Uri.UnescapeDataString(text[8..]);
        if (text.Length is 0 or > 1000 || text.Contains('\n') || !Path.IsPathFullyQualified(text)) return Say("You have not copied a folder yet. Its address starts with a drive, such as D:\\Songs.", isProblem: true);
        if (File.Exists(text)) text = Path.GetDirectoryName(text)!; // a file in there will do
        if (!Directory.Exists(text)) return Say($"There is no folder '{text}'.", isProblem: true);
        return Add(SongPlaces.Read(text, _game)[0]);
    }

    private bool Add(string folder)
    {
        if (_folders.FirstOrDefault(each => each.Equals(folder, StringComparison.OrdinalIgnoreCase)) is not null) return Say("That folder is in your list already.", isProblem: true);
        if (folder.Contains('|')) return Say("Stage Hero cannot use a folder with a | in its name.", isProblem: true);

        // The folder that the mod has made is only in the way if there is nothing in it.
        if (_folders.Count == 1 && SongPlaces.IsOurs(_folders[0], _game) && !(Directory.Exists(_folders[0]) && Directory.EnumerateDirectories(_folders[0]).Any())) _folders.Clear();
        _folders.Add(folder);
        Changed();
        Say("Added.");
        Selected = _folders.Count - 1;
        return true;
    }

    private void Changed()
    {
        _tools.Save(SongPlaces.Write(_folders, _game));
        Refresh();
        Look();
    }

    private void Look()
    {
        _leaveCount?.Cancel(); // the one before may still be busy
        var folders = _folders.ToList();
        var leave = (_leaveCount = new CancellationTokenSource()).Token;
        _seen = null;
        _looking = Task.Run(() => _tools.Look(folders, leave), leave);
    }

    private void Search()
    {
        (_soFar, _stop, _leaveSearch) = (0, new CancellationTokenSource(), new CancellationTokenSource());
        var (stop, leave) = (_stop.Token, _leaveSearch.Token);
        _searching = Task.Run(() => _tools.Search(count => _soFar = Math.Max(_soFar, count), stop, leave), leave);
        News = null;
    }

    private void Refresh()
    {
        Lines = MakeLines();
        Selected = Math.Min(Selected, Lines.Count - 1);
    }

    /// <summary>What was found and is not in the list, nor in one of its folders.</summary>
    private IReadOnlyList<SongPlace> New => _found.Where(place => !_folders.Any(folder => folder.Equals(place.Folder, StringComparison.OrdinalIgnoreCase) || PlaceSearch.IsIn(place.Folder, folder))).ToList();

    private IReadOnlyList<ImportLine> MakeLines() => _folders
        .Select(folder => new ImportLine(ImportKind.Place, _seen?.Places.FirstOrDefault(place => place.Folder == folder) ?? new SongPlace(folder)))
        .Concat(New.Select(place => new ImportLine(ImportKind.Found, place)))
        .Append(new ImportLine(ImportKind.Search)).Append(new ImportLine(ImportKind.Copied)).ToList();

    private bool Say(string text, bool isProblem = false)
    {
        (News, IsProblem) = (text, isProblem);
        return !isProblem;
    }
}
