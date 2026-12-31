namespace StageHero.Loader;

/// <summary>The setting that says in which folders the player's songs are. One can be a name next to the game, or a whole path.</summary>
public static class SongPlaces
{
    private const char Between = '|'; // no folder can have this in its name

    public static IReadOnlyList<string> Read(string setting, string gameFolder)
    {
        var folders = setting.Split(Between).Select(folder => folder.Trim().Trim('"').Trim()).Where(folder => folder != "").Select(folder => Full(folder, gameFolder)).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
        return folders.Count > 0 ? folders : new[] { Ours(gameFolder) };
    }

    /// <summary>With / between the folders of a path. When the settings file is read again, most of what comes after a \ is taken for a sign
    /// such as a new line, so D:\rock would not be found any more.</summary>
    /// <param name="folders">If there are none, it is the one that is made for the player.</param>
    public static string Write(IReadOnlyList<string> folders, string gameFolder) =>
        folders.Count == 0 ? SongsNote.Folder : string.Join($" {Between} ", folders.Select(folder => IsOurs(folder, gameFolder) ? SongsNote.Folder : folder.Replace('\\', '/')));

    /// <summary>The folder that is made for the player, with a note in it.</summary>
    public static string Ours(string gameFolder) => Full(SongsNote.Folder, gameFolder);

    public static bool IsOurs(string folder, string gameFolder) => folder.Equals(Ours(gameFolder), StringComparison.OrdinalIgnoreCase);

    private static string Full(string folder, string gameFolder)
    {
        var path = Path.Combine(gameFolder, folder);
        try { path = Path.GetFullPath(path); }
        catch (Exception error) when (error is ArgumentException or NotSupportedException or PathTooLongException) { return path; } // then it is not there, and the player is told so
        return path.Length > 3 ? path.TrimEnd('\\', '/') : path;
    }
}
