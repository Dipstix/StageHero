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
/// The songs that Stage Hero adds to the game: only those of the careers, from the folder that the player chose. They are read
/// where they are, and nothing is copied or changed.
/// </summary>
internal sealed class AddedSongs
{
    private readonly string _folder;
    private readonly bool _isOurs;
    private readonly int _mainThread = Environment.CurrentManagedThreadId;
    private readonly ConcurrentDictionary<string, SongNode> _nodes = new();
    private readonly HashSet<string> _covers = new(); // those that were read, or could not be
    private readonly List<SongEntry> _keep = new(); // or the game would clean them up
    private IReadOnlyDictionary<string, SongFolder> _songs = new Dictionary<string, SongFolder>();
    private bool _isDone;

    /// <param name="folder">Where the player's songs are, see <see cref="SongSearch"/>.</param>
    /// <param name="isOurs">The player has chosen no other folder. Then it is made for them, with a note in it.</param>
    public AddedSongs(string folder, bool isOurs) => (_folder, _isOurs) = (folder, isOurs);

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
        var maker = new GameSong(songs);
        var ready = new List<Ready>();
        var unreadable = new List<string>();
        var (complete, songsOf, onlyCharts) = FindCareers();
        foreach (var (career, version, tiers) in complete)
        {
            // All songs of a career or none, so first make every one of them.
            var ids = tiers.Select(version.IdsOf).ToList();
            var rivals = ids.Zip(career.Tiers).Where(tier => tier.First.Boss is not null).ToDictionary(tier => tier.First.Boss!, tier => tier.Second.Rival?.Name);
            var read = ids.SelectMany(tier => tier.All).Zip(tiers.SelectMany(tier => tier.All)).AsParallel().AsOrdered().Select(song => Read(song.First, song.Second, rivals.GetValueOrDefault(song.First))).ToList();
            var bad = read.Where(song => song.Error is not null).ToList();
            unreadable.AddRange(bad.Select(song => $"{song.Path}: {song.Error}"));
            if (bad.Count == 0) ready.Add(new(career, ids, read.Select(song => song.Song!).ToList(), read.Select(song => maker.Create(song.Song!, song.Chart!)).ToList()));
            else Report(career, $"{bad.Count} of its songs could not be read.", string.Join(Environment.NewLine, bad.Select(song => $"  {song.Path}: {song.Error}")));
        }

        WriteNote(songsOf, onlyCharts, unreadable);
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

    /// <summary>Which careers are complete, and which folder has which of their songs.</summary>
    private (IReadOnlyList<(GhCareer Career, GhSetlist Version, IReadOnlyList<StageSongs> Tiers)> Complete, IReadOnlyList<CareerSongs> SongsOf, int OnlyCharts) FindCareers()
    {
        var complete = new List<(GhCareer, GhSetlist, IReadOnlyList<StageSongs>)>();
        var songsOf = new List<CareerSongs>();
        if (_isOurs) MakeFolder();
        if (!Directory.Exists(_folder))
        {
            Fail("They need your own songs. Set SongsFolder in BepInEx\\config\\com.stagehero.mod.cfg to where they are.", $"There is no folder '{_folder}'.");
            return (complete, songsOf, 0);
        }

        var (found, charts) = SongSearch.In(_folder, Plugin.Logger.LogWarning);
        foreach (var career in GhCareer.All)
        {
            var (version, tiers, missing) = career.In(found);
            songsOf.Add(new(career.Name, version.SongCount, missing));
            if (tiers is not null)
            {
                complete.Add((career, version, tiers));
                if (version.Longer is { } longer && longer.Find(found, out var others) is null)
                    Plugin.Logger.LogInfo($"{career.Name} has {version.SongCount} songs. For the version with {longer.SongCount}, add these: {string.Join(", ", others)}.");
            }
            else if (version.IsMostlyThere(missing)) Report(career, $"{missing.Count} of its {version.SongCount} songs {(missing.Count == 1 ? "is" : "are")} missing.", $"Not found in '{_folder}': {string.Join(", ", missing)}. If one of them is there under another title, add {Example(version, missing)} to its song.ini.");
            else Plugin.Logger.LogInfo($"The {career.Name} career is not there: {missing.Count} of its {version.SongCount} songs are not in '{_folder}'.");
        }

        if (charts > 0) Plugin.Logger.LogWarning($"{charts} folders have a notes.chart and no notes.mid. Stage Hero can only read notes.mid.");
        if (complete.Count == 0 && Problem is null) Fail(_isOurs ? $"Put your own songs in '{SongsNote.Folder}' in the game folder. The note in there says how." : "None of them has its songs in your SongsFolder.", $"'{_folder}' has {found.Count} songs. Stage Hero looks {SongSearch.Depth} folders deep, and knows a song by its title and artist, or by an unlock_id such as gh3_1.1 in its song.ini.");
        return (complete, songsOf, charts);
    }

    private void MakeFolder()
    {
        try { Directory.CreateDirectory(_folder); }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException) { Plugin.Logger.LogWarning($"The folder for your songs could not be made. {error.Message}"); }
    }

    /// <summary>Only in the folder that is ours. One that the player has chosen is never written to.</summary>
    private void WriteNote(IReadOnlyList<CareerSongs> songsOf, int onlyCharts, IReadOnlyList<string> unreadable)
    {
        if (!_isOurs || songsOf.Count == 0) return;
        try { File.WriteAllText(Path.Combine(_folder, SongsNote.FileName), SongsNote.Write(songsOf, onlyCharts, unreadable)); }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException) { Plugin.Logger.LogWarning($"The note about your songs could not be written. {error.Message}"); }
    }

    private static string Example(GhSetlist version, IReadOnlyList<string> missing) =>
        missing.Select(title => (Title: title, Place: version.PlaceOf(title))).FirstOrDefault(song => song.Place is not null) is { Place: not null } song ? $"for example \"unlock_id = {song.Place}\" for '{song.Title}'" : "its original title";

    /// <summary>None of the careers can be played.</summary>
    public void Fail(string problem, string details) => Warn($"The Guitar Hero careers are off. {problem}", details);

    private void Report(GhCareer career, string problem, string details) => Warn($"The {career.Name} career is off. {problem}", details);

    private void Warn(string problem, string details)
    {
        Problem = Problem is null ? problem : "Some of the Guitar Hero careers are off. See BepInEx\\LogOutput.log.";
        Plugin.Logger.LogWarning($"{problem} {details}");
    }

    private static (string Path, SongFolder? Song, SongChart? Chart, string? Error) Read(string id, string path, string? rival)
    {
        try
        {
            var song = new SongFolder(id, path, rival);
            var chart = song.ReadChart();
            if (chart.Lead is null || chart.Lead.Levels.Any(level => level.Count == 0)) return (path, null, null, "it has no guitar part for every difficulty");
            return (path, song, chart, null);
        }
        catch (Exception error) { return (path, null, null, error.Message); }
    }

    private sealed record Ready(GhCareer Career, IReadOnlyList<StageSongs> Tiers, IReadOnlyList<SongFolder> Songs, IReadOnlyList<SongEntry> Entries);
}
