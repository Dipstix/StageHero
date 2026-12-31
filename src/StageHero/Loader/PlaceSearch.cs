using System.Collections.Concurrent;
using System.IO.Enumeration;

namespace StageHero.Loader;

/// <summary>Looks through whole drives for folders with songs, for a player who does not want to type where they are. It only reads names.</summary>
public static class PlaceSearch
{
    private const int Deepest = 8;

    // No songs are in there, but hundreds of thousands of folders.
    private static readonly HashSet<string> Skipped = new(StringComparer.OrdinalIgnoreCase)
    {
        "Windows", "Windows.old", "Program Files", "Program Files (x86)", "ProgramData", "AppData", "$Recycle.Bin", "System Volume Information", "Recovery", "WindowsApps", "WpSystem", "Package Cache",
        "steamapps", "node_modules", "Library", "bin", "obj", "target", "venv", "site-packages", "__pycache__", "__MACOSX",
    };

    private static readonly EnumerationOptions Below = new() { IgnoreInaccessible = true, AttributesToSkip = FileAttributes.ReparsePoint | FileAttributes.System | FileAttributes.Hidden };

    /// <summary>The drives that are in this PC now, without those of a network.</summary>
    public static IReadOnlyList<string> Drives => DriveInfo.GetDrives().Where(drive => drive.DriveType is DriveType.Fixed or DriveType.Removable && drive.IsReady).Select(drive => drive.RootDirectory.FullName).ToList();

    /// <summary>The folders of all songs. The ones near the top of a drive come first, so who stops it early most likely has what they want.</summary>
    /// <param name="found">Hears how many there are so far.</param>
    /// <param name="stop">Ends the search with what it has.</param>
    public static IReadOnlyList<string> SongsIn(IReadOnlyList<string> roots, Action<int> found, CancellationToken stop)
    {
        var songs = new List<string>();
        var level = roots;
        for (var depth = 0; depth <= Deepest && level.Count > 0 && !stop.IsCancellationRequested; depth++)
        {
            var next = new ConcurrentBag<string>();
            Parallel.ForEach(level, new ParallelOptions { MaxDegreeOfParallelism = 8 }, (folder, all) =>
            {
                if (stop.IsCancellationRequested) all.Stop();
                else if (LookIn(folder) is not { } below)
                {
                    lock (songs)
                    {
                        songs.Add(folder);
                        found(songs.Count);
                    }
                }
                else foreach (var each in below) next.Add(each);
            });
            level = next.ToArray();
        }

        return songs;
    }

    /// <summary>The folders in this one that may have songs, or null if it is a song itself. It reads the folder only once, because this is what takes the time.</summary>
    private static List<string>? LookIn(string folder)
    {
        var below = new List<string>();
        var isSong = false;
        try
        {
            foreach (var path in new FileSystemEnumerable<string>(folder, (ref FileSystemEntry entry) => entry.IsDirectory ? entry.ToFullPath() : "", Below)
            {
                ShouldIncludePredicate = (ref FileSystemEntry entry) => entry.IsDirectory ? entry.FileName[0] != '.' && !Skipped.Contains(entry.FileName.ToString()) : entry.FileName.Equals("song.ini", StringComparison.OrdinalIgnoreCase),
            })
            {
                if (path == "") isSong = true;
                else below.Add(path);
            }
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException) { } // such as a card that was taken out

        return isSong ? null : below;
    }

    /// <summary>
    /// The folders that a player would name for these songs, such as the one with all their games in it. Two become one if at least
    /// half of all that is in it has songs, so it is never a folder with other things, which would take long to look through at each start.
    /// </summary>
    /// <param name="foldersIn">What is in a folder.</param>
    /// <param name="leave">Ends it with an error, for a player who does not want to know any more.</param>
    public static IReadOnlyList<string> PlacesOf(IReadOnlyList<string> songs, Func<string, IReadOnlyList<string>>? foldersIn = null, CancellationToken leave = default)
    {
        foldersIn ??= FoldersIn;
        var depths = songs.Select(Path.GetDirectoryName).OfType<string>().Distinct(StringComparer.OrdinalIgnoreCase).ToDictionary(folder => folder, _ => 1, StringComparer.OrdinalIgnoreCase); // how deep their songs are
        var sizes = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        while (true)
        {
            leave.ThrowIfCancellationRequested();
            var above = depths.Keys.Where(folder => TopOf(folder) is null).GroupBy(folder => Path.GetDirectoryName(folder) ?? "", StringComparer.OrdinalIgnoreCase)
                .Where(group => group.Key != "" && Path.GetDirectoryName(group.Key) is not null && group.Count() > 1 && group.Max(folder => depths[folder]) < SongSearch.Depth && group.Count() * 2 >= SizeOf(group.Key)).ToList();
            foreach (var group in above) depths[group.Key] = group.Max(folder => depths[folder]) + 1;
            foreach (var folder in depths.Keys.ToList())
            {
                if (TopOf(folder) is not { } top) continue;
                var deep = depths[folder] + folder[top.Length..].Count(letter => letter is '\\' or '/');
                if (deep > SongSearch.Depth) continue; // it is too deep for the one above, so it stays by itself
                depths[top] = Math.Max(depths[top], deep);
                depths.Remove(folder);
            }

            if (above.Count == 0) return depths.Keys.OrderBy(folder => folder, StringComparer.OrdinalIgnoreCase).ToList();
        }

        // The highest place that this folder is in.
        string? TopOf(string folder)
        {
            string? top = null;
            for (var up = Path.GetDirectoryName(folder); up is not null; up = Path.GetDirectoryName(up)) if (depths.ContainsKey(up)) top = up;
            return top;
        }

        int SizeOf(string folder)
        {
            leave.ThrowIfCancellationRequested();
            return sizes.TryGetValue(folder, out var size) ? size : sizes[folder] = foldersIn(folder).Count;
        }
    }

    public static bool IsIn(string folder, string other) => folder.Length > other.Length && folder.StartsWith(other, StringComparison.OrdinalIgnoreCase) && (other[^1] is '\\' or '/' || folder[other.Length] is '\\' or '/');

    private static IReadOnlyList<string> FoldersIn(string folder)
    {
        try { return Directory.GetDirectories(folder, "*", Below); }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException) { return Array.Empty<string>(); } // such as a card that was taken out
    }
}
