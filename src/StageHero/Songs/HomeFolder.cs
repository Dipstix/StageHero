namespace StageHero.Songs;

/// <summary>The folder of the player's Windows account. Its name is often their own, so it stays out of what they may show to others.</summary>
public static class HomeFolder
{
    private static readonly string Home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);

    public static string Hide(string text) => Hide(text, Home);

    /// <param name="home">Such as C:\Users\Someone.</param>
    public static string Hide(string text, string home)
    {
        home = home.TrimEnd('\\', '/');
        if (home.Length <= 3) return text; // not a folder, but a whole disk
        foreach (var way in new[] { home, home.Replace('\\', '/'), home.Replace("\\", "\\\\") }) text = text.Replace(way, "%USERPROFILE%", StringComparison.OrdinalIgnoreCase);
        return text;
    }
}
