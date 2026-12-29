using StageHero.Songs;

namespace StageHero.Loader;

/// <summary>Finds the songs in the player's folder.</summary>
public static class SongSearch
{
    /// <summary>How many folders deep a song can be. Somebody may choose a whole disk, and that must not take minutes.</summary>
    public const int Depth = 4;

    /// <param name="warn">Gets what the player should know about a folder that is left out.</param>
    public static IReadOnlyList<AddedSong> In(string folder, Action<string> warn)
    {
        var below = new EnumerationOptions { RecurseSubdirectories = true, MaxRecursionDepth = Depth, IgnoreInaccessible = true };
        var folders = Directory.EnumerateFiles(folder, "song.ini", below).Select(ini => Path.GetDirectoryName(ini)!).ToList();
        return folders.AsParallel().Select(path => Read(path, warn)).OfType<AddedSong>().ToList();
    }

    private static AddedSong? Read(string path, Action<string> warn)
    {
        try
        {
            if (SongFile.NotesIn(path).FirstOrDefault() is not { } notes) return null;
            var text = SongFile.Text(Path.Combine(path, "song.ini"));
            return AddedSong.Read(path, new SongIni(text).Text("name"), text) with { IsText = SongFile.IsText(notes) };
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            warn($"'{path}' could not be read, so it is left out. {error.Message}");
            return null;
        }
    }
}
