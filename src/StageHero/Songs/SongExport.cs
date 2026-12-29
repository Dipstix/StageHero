using System.Globalization;
using BepInEx;

namespace StageHero.Songs;

/// <summary>Writes the sorted song list to a web page once the songs have been read.</summary>
internal sealed class SongExport
{
    private const Level SortedBy = Level.Hard;

    private readonly SongLibrary _library;
    private bool _done;

    public SongExport(SongLibrary library) => _library = library;

    public void Update()
    {
        if (_done || _library.Songs is not { } songs) return;
        _done = true;

        var file = Path.Combine(Paths.BepInExRootPath, "StageHero", "songs.html");
        var written = DateTime.Now.ToString("d MMMM yyyy 'at' HH:mm", CultureInfo.InvariantCulture);
        Directory.CreateDirectory(Path.GetDirectoryName(file)!);
        File.WriteAllText(file, SongListPage.Format(songs, SortedBy, $"Written on {written} by Stage Hero {BuildInfo.Version}."));
        Plugin.Logger.LogInfo($"Read {songs.Count} songs, {SongOrder.EasiestFirst(songs, SortedBy).Count} with guitar on {SortedBy}. Sorted list: BepInEx\\StageHero\\songs.html");
    }
}
