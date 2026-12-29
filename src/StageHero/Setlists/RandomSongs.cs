namespace StageHero.Setlists;

using StageHero.Songs; // in here because the game has a namespace called Song, which would win over ours

/// <summary>Picks songs for the player. Until half of them have had their turn, no song comes twice.</summary>
public sealed class RandomSongs
{
    private readonly IReadOnlyList<Song> _songs;
    private readonly Random _random;
    private readonly List<string> _recent = new();

    public RandomSongs(IReadOnlyList<Song> songs, Random random)
    {
        _songs = songs;
        _random = random;
    }

    /// <summary>What it picks from.</summary>
    public IReadOnlyList<Song> SongsOn(Level level) => _songs.Where(song => song.Rating(level) is not null).ToList();

    /// <summary>Different songs, from easy to hard, so that the hardest is the finale. Fewer if there are not that many.</summary>
    public IReadOnlyList<Song> Pick(int count, Level level)
    {
        var all = SongsOn(level);
        count = Math.Min(count, all.Count);
        _recent.RemoveRange(0, Math.Clamp(_recent.Count - Math.Min(all.Count / 2, all.Count - count), 0, _recent.Count));

        var picked = all.Where(song => !_recent.Contains(song.Id)).OrderBy(_ => _random.Next()).Take(count).ToList();
        _recent.AddRange(picked.Select(song => song.Id));
        return picked.OrderBy(song => song.Rating(level)).ToList();
    }
}
