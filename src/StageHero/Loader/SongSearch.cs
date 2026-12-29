using StageHero.Songs;

namespace StageHero.Loader;

/// <summary>Finds the songs in the player's folder.</summary>
public static class SongSearch
{
    /// <summary>How many folders deep a song can be. Somebody may choose a whole disk, and that must not take minutes.</summary>
    public const int Depth = 4;

    /// <param name="warn">Gets what the player should know about a folder that is left out.</param>
    /// <returns>The songs with notes that can be read, and how many others only have a notes.chart.</returns>
    public static (IReadOnlyList<AddedSong> Songs, int OnlyCharts) In(string folder, Action<string> warn)
    {
        var below = new EnumerationOptions { RecurseSubdirectories = true, MaxRecursionDepth = Depth, IgnoreInaccessible = true };
        var folders = Directory.EnumerateFiles(folder, "song.ini", below).Select(ini => Path.GetDirectoryName(ini)!).ToList();
        var withNotes = folders.Where(path => File.Exists(Path.Combine(path, "notes.mid"))).ToList();
        var songs = withNotes.AsParallel().Select(path => Read(path, warn)).OfType<AddedSong>().ToList();
        return (songs, folders.Except(withNotes).Count(path => File.Exists(Path.Combine(path, "notes.chart"))));
    }

    private static AddedSong? Read(string path, Action<string> warn)
    {
        try
        {
            var text = SongFile.Text(Path.Combine(path, "song.ini"));
            return AddedSong.Read(path, new SongIni(text).Text("name"), text);
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            warn($"'{path}' could not be read, so it is left out. {error.Message}");
            return null;
        }
    }
}
