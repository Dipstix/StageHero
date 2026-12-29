using System.Text.RegularExpressions;

namespace StageHero.Loader;

/// <summary>What a song list says about a song.</summary>
/// <param name="Seconds">How long it is, or null if that is only a guess.</param>
public sealed record ListedSong(string Id, string Title, string Artist, double? Seconds)
{
    /// <summary>As every loader reads it from the song.ini, so with the name that a guitar battle has there. Without a length in there, each loader works out its own.</summary>
    public static ListedSong Of(SongFolder song) => new(song.Id, song.Ini.Text("name"), song.Artist, song.Ini.Number("song_length") is > 0 and var length ? length / 1000.0 : null);
}

/// <summary>Finds the songs that another mod adds from the same folder, so that the game's own lists do not show them twice.</summary>
public static class SongDoubles
{
    /// <summary>A loader may measure the sound itself. The other versions of a song that are sold on their own mostly differ by more than this.</summary>
    private const double SecondsApart = 3;

    /// <param name="ours">The songs that Stage Hero added.</param>
    /// <param name="others">The songs that other mods added.</param>
    /// <returns>The Ids of ours that are also there from another mod.</returns>
    public static IReadOnlySet<string> Find(IEnumerable<ListedSong> ours, IEnumerable<ListedSong> others)
    {
        var known = others.ToLookup(Name);
        return ours.Where(song => known[Name(song)].Any(other => IsAsLong(song, other))).Select(song => song.Id).ToHashSet();
    }

    private static bool IsAsLong(ListedSong a, ListedSong b) => a.Seconds is not { } one || b.Seconds is not { } two || Math.Abs(one - two) <= SecondsApart;

    /// <summary>It is the same song.ini, so only what a loader may do to a text can differ. "(Co-op)" and the like is another version.</summary>
    private static (string, string) Name(ListedSong song) => (Plain(song.Title), Plain(song.Artist));

    private static string Plain(string text) => Regex.Replace(Regex.Replace(text, "<[^<>]*>", ""), @"\s+", " ").Trim().ToLowerInvariant();
}
