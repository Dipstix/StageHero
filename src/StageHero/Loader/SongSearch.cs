using StageHero.Songs;

namespace StageHero.Loader;

/// <summary>Finds the songs in the player's folder.</summary>
public static class SongSearch
{
    /// <summary>How many folders deep a song can be. Somebody may choose a whole disk, and that must not take minutes.</summary>
    public const int Depth = 4;

    /// <param name="warn">Gets what the player should know about a folder that is left out.</param>
    /// <param name="stop">Ends it with an error, for a player who does not want to know any more.</param>
    public static IReadOnlyList<AddedSong> In(string folder, Action<string> warn, CancellationToken stop = default)
    {
        var below = new EnumerationOptions { RecurseSubdirectories = true, MaxRecursionDepth = Depth, IgnoreInaccessible = true };
        var folders = new List<string>();
        foreach (var ini in Directory.EnumerateFiles(folder, "song.ini", below))
        {
            stop.ThrowIfCancellationRequested();
            folders.Add(Path.GetDirectoryName(ini)!);
        }

        return folders.AsParallel().WithCancellation(stop).Select(path => Read(path, warn)).OfType<AddedSong>().ToList();
    }

    private static AddedSong? Read(string path, Action<string> warn)
    {
        try
        {
            if (SongFile.NotesIn(path).FirstOrDefault() is not { } notes) return null;
            var text = SongFile.Text(Path.Combine(path, "song.ini"));
            return AddedSong.Read(path, new SongIni(text).Text("name"), text) with { IsText = SongFile.IsText(notes) };
        }
        catch (Exception error) // whatever is wrong with one, the others are still there
        {
            warn($"'{path}' could not be read, so it is left out. {error.Message}");
            return null;
        }
    }
}
