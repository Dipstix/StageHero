using System.Collections.Concurrent;
using RebirthClient.Common.Song;
using RebirthCommon.Song;
using StageHero.Careers;
using StageHero.Look;
using StageHero.Songs;

namespace StageHero.Loader;

using GameSongs = Il2CppSystem.Collections.Generic.List<SongEntry>;
using GameGenres = Il2CppSystem.Collections.Generic.SortedDictionary<string, Il2CppSystem.Collections.Generic.List<string>>;

/// <summary>
/// The songs that Stage Hero adds to the game: only those of the careers, from the folders that the player chose. They are read
/// where they are, and nothing is copied or changed.
/// </summary>
internal sealed class AddedSongs
{
    private readonly IReadOnlyList<string> _folders;
    private readonly string? _ours; // the one that is made for the player, if they use it
    private readonly int _mainThread = Environment.CurrentManagedThreadId;
    private readonly ConcurrentDictionary<string, SongNode> _nodes = new();
    private readonly HashSet<string> _covers = new(); // those that were read, or could not be
    private readonly List<SongEntry> _keep = new(); // or the game would clean them up
    private IReadOnlyDictionary<string, SongFolder> _songs = new Dictionary<string, SongFolder>();
    private bool _isDone;

    /// <param name="setting">Where the player's songs are, see <see cref="SongPlaces"/>.</param>
    public AddedSongs(string setting, string gameFolder)
    {
        _folders = SongPlaces.Read(setting, gameFolder);
        _ours = _folders.FirstOrDefault(folder => SongPlaces.IsOurs(folder, gameFolder));
    }

    private string Where => string.Join("' and '", _folders);

    /// <summary>The careers that are complete, with their songs by their Ids in the game.</summary>
    public IReadOnlyList<(GhCareer Career, IReadOnlyList<StageSongs> Tiers)> Careers { get; private set; } = Array.Empty<(GhCareer, IReadOnlyList<StageSongs>)>();

    /// <summary>What to tell the player if one is not, or null.</summary>
    public string? Problem { get; private set; }

    public int Count => _songs.Count;

    public SongFolder? Find(string? id) => id is not null && _songs.TryGetValue(id, out var song) ? song : null;

    /// <summary>The game is reading its songs. This is the moment to add ours, on the same thread.</summary>
    public void AddTo(GameSongs songs, GameGenres genres)
    {
        if (_isDone || Problem is not null) return;
        _isDone = true;

        var watch = System.Diagnostics.Stopwatch.StartNew();
        if (FindSongs() is not { } found) return;
        var maker = new GameSong(songs);
        var ready = new List<Ready>();
        var songsOf = new List<CareerSongs>();
        foreach (var career in GhCareer.All)
        {
            var copies = SongCopies.For(career, found);
            songsOf.Add(copies.ForNote(career.Name));
            Report(career, copies);
            if (copies.Tiers is { } tiers) ready.Add(new(career, tiers, copies.Songs.Select(song => song.Folder).ToList(), copies.Songs.Select(song => maker.Create(song.Folder, song.Chart)).ToList()));
        }

        if (ready.Count == 0 && Problem is null) Fail("To import your own songs, go to Options and then Your songs.", $"'{Where}' has {found.Count} songs. Stage Hero looks {SongSearch.Depth} folders deep, and knows a song by its title and artist, or by an unlock_id such as gh3_1.1 in its song.ini.");
        WriteNote(songsOf);
        var entries = ready.SelectMany(career => career.Entries).ToList();
        _songs = ready.SelectMany(career => career.Songs).ToDictionary(song => song.Id);
        _keep.AddRange(entries);
        foreach (var entry in entries) SongContainer.TryAddGenres(entry.Song, genres);
        foreach (var entry in entries) songs.Add(entry);

        Careers = ready.Select(each => (each.Career, each.Tiers)).ToList();
        if (entries.Count > 0) Plugin.Logger.LogInfo($"Added {entries.Count} songs for {string.Join(", ", Careers.Select(each => each.Career.Name))} in {watch.ElapsedMilliseconds} ms.");
    }

    /// <summary>The Ids of our songs that another mod has added too.</summary>
    /// <param name="all">Every song that the game is about to list.</param>
    public IReadOnlySet<string> DoublesIn(IReadOnlyList<SongEntry> all)
    {
        var others = all.Where(entry => Find(entry.Id) is null && Songs.Song.IsCustom(entry.Id)).Select(entry =>
            new ListedSong(entry.Id, entry.Song.Name.Original, string.Join(", ", entry.Song.Artist.Select(artist => artist.Original).Distinct()), entry.Song.SongLengthSeconds));
        return SongDoubles.Find(all.Select(entry => Find(entry.Id)).OfType<SongFolder>().Select(ListedSong.Of), others);
    }

    /// <summary>What the game asks for the picture of a song.</summary>
    public SongNode? NodeOf(string id)
    {
        if (Find(id) is not { } song) return null;
        var node = _nodes.GetOrAdd(id, GameSong.CreateNode);
        if (song.Cover is null || Environment.CurrentManagedThreadId != _mainThread || !_covers.Add(id)) return node;
        try { node._AlbumArt_k__BackingField = Pictures.Read(SongFile.Picture(song.Cover)); }
        catch (Exception error) { Plugin.Logger.LogWarning($"The picture of '{song.Title}' could not be read. {error.Message}"); }
        return node;
    }

    /// <summary>The songs in the player's folder, or null if there is no such folder.</summary>
    private IReadOnlyList<AddedSong>? FindSongs()
    {
        if (_ours is not null) MakeFolder(_ours);
        var there = _folders.Where(Directory.Exists).ToList();
        foreach (var folder in _folders.Except(there)) Plugin.Logger.LogWarning($"There is no folder '{folder}', so its songs are not there.");
        if (there.Count > 0) return there.SelectMany(folder => SongSearch.In(folder, Plugin.Logger.LogWarning)).DistinctBy(song => song.Id, StringComparer.OrdinalIgnoreCase).ToList();
        Fail("The folder with your songs is not there. Go to Options and then Your songs.", $"There is no folder '{Where}'.");
        return null;
    }

    private void Report(GhCareer career, SongCopies copies)
    {
        var (version, missing, count) = (copies.Version, copies.NotThere, copies.Version.SongCount);
        foreach (var copy in copies.BadCopies.Except(copies.Unreadable)) Plugin.Logger.LogInfo($"{career.Name} does not use this copy of '{copy.Title}'. {copy}");
        if (copies.Tiers is not null)
        {
            if (copies.ForLonger.Count > 0) Plugin.Logger.LogInfo($"{career.Name} has {count} songs. For the version with {version.Longer!.SongCount}, add these: {string.Join(", ", copies.ForLonger)}.");
        }
        else if (!version.IsMostlyThere(missing)) Plugin.Logger.LogInfo($"The {career.Name} career is not there: {missing.Count} of its {count} songs are not in '{Where}'.");
        else
        {
            var details = copies.Unreadable.Select(copy => $"  {copy}").ToList();
            if (missing.Count > 0) details.Insert(0, $"Not found in '{Where}': {string.Join(", ", missing)}. If one of them is there under another title, add {Example(version, missing)} to its song.ini.");
            var problem = missing.Count > 0 ? $"{missing.Count} of its {count} songs {(missing.Count == 1 ? "is" : "are")} missing." : $"{copies.Missing.Count} of its songs could not be read.";
            Warn($"The {career.Name} career is off. {problem}", string.Join(Environment.NewLine, details));
        }
    }

    private static void MakeFolder(string folder)
    {
        try { Directory.CreateDirectory(folder); }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException) { Plugin.Logger.LogWarning($"The folder for your songs could not be made. {error.Message}"); }
    }

    /// <summary>Only in the folder that is ours. One that the player has chosen is never written to.</summary>
    private void WriteNote(IReadOnlyList<CareerSongs> songsOf)
    {
        if (_ours is null) return;
        try { File.WriteAllText(Path.Combine(_ours, SongsNote.FileName), SongsNote.Write(songsOf)); }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException) { Plugin.Logger.LogWarning($"The note about your songs could not be written. {error.Message}"); }
    }

    private static string Example(GhSetlist version, IReadOnlyList<string> missing) =>
        missing.Select(title => (Title: title, Place: version.PlaceOf(title))).FirstOrDefault(song => song.Place is not null) is { Place: not null } song ? $"for example \"unlock_id = {song.Place}\" for '{song.Title}'" : "its original title";

    /// <summary>None of the careers can be played.</summary>
    public void Fail(string problem, string details) => Warn($"The careers for your own songs are off. {problem}", details);

    private void Warn(string problem, string details)
    {
        Problem = Problem is null ? problem : "Some of the careers for your own songs are off. See BepInEx\\LogOutput.log.";
        Plugin.Logger.LogWarning($"{problem} {details}");
    }

    private sealed record Ready(GhCareer Career, IReadOnlyList<StageSongs> Tiers, IReadOnlyList<SongFolder> Songs, IReadOnlyList<SongEntry> Entries);
}
