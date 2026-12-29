namespace StageHero.Songs;

/// <summary>Puts songs in career order.</summary>
public static class SongOrder
{
    private const float HighestBelievableRating = 100; // The hardest song is 13.5 on Expert.

    /// <summary>
    /// The songs that can be played on guitar at this difficulty, easiest first. The same songs always come out in the
    /// same order, but a game update that adds or re-rates songs can change it, so save progress by song Id, not position.
    /// </summary>
    public static IReadOnlyList<Song> EasiestFirst(IEnumerable<Song> songs, Level level) => songs
        .Where(song => song.Rating(level) is { } rating && float.IsFinite(rating))
        .OrderBy(song => song.Rating(level))
        .ThenBy(song => song.Title, StringComparer.OrdinalIgnoreCase)
        .ThenBy(song => song.Id, StringComparer.Ordinal)
        .ToList();

    /// <summary>
    /// What shows that the ratings of the game's own songs were misread, for example after an update, or null if they
    /// look real. Only the difficulty being sorted by must have ratings.
    /// </summary>
    public static string? FindMisreading(IReadOnlyCollection<Song> songs, Level sortedBy)
    {
        foreach (var level in Enum.GetValues<Level>())
        {
            var odd = songs.FirstOrDefault(song => song.Rating(level) is not (null or (>= 0 and <= HighestBelievableRating)));
            if (odd is not null) return $"'{odd.Title}' is rated {odd.Rating(level)} on {level}";

            var unused = level != sortedBy && songs.All(song => song.Rating(level) is null);
            if (!unused && songs.Select(song => song.Rating(level)).Distinct().Count() < 2) return $"no two songs have different ratings on {level}";
        }

        return null;
    }
}
