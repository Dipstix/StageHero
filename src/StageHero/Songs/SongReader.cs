using RebirthClient.Common;
using RebirthClient.Common.Campaign;
using RebirthCommon.Info;
using RebirthCommon.Song;

namespace StageHero.Songs;

/// <summary>Reads the song list the game has loaded.</summary>
internal static class SongReader
{
    /// <summary>
    /// The game's own songs, or null while the game is still loading them. Songs that were added to the game are left out,
    /// because they would move into the career.
    /// </summary>
    public static IReadOnlyList<Song>? TryRead()
    {
        if (GlobalVariables.Songs?.Cache is not { Count: > 0 } all) return null;

        var songs = new List<Song>(all.Count);
        for (var i = 0; i < all.Count; i++)
        {
            if (Song.IsCustom(all[i].Id)) continue;
            try { songs.Add(Read(all[i])); }
            catch (Exception error) { throw new InvalidDataException($"Song {i + 1} of {all.Count} ('{all[i]?.Id}') could not be read.", error); }
        }

        return songs;
    }

    /// <summary>All songs in the game's own song list that have a lead guitar part, also those that were added to the game.</summary>
    public static IReadOnlyList<Song> ReadAll()
    {
        var all = GlobalVariables.Songs.Cache;
        var songs = new Dictionary<string, Song>();
        var unread = new List<string>();
        for (var i = 0; i < all.Count; i++)
        {
            try
            {
                var song = Read(all[i]);
                if (Enum.GetValues<Level>().Any(level => song.Rating(level) is not null)) songs.TryAdd(song.Id, song);
            }
            catch (Exception error) { unread.Add($"Song {i + 1}: {error.Message}"); } // another mod may add its songs without something that we read
        }

        if (unread.Count > 0) Plugin.Logger.LogWarning($"{unread.Count} of {all.Count} songs could not be read, so they cannot be in a setlist. {unread[0]}");
        return songs.Values.ToList();
    }

    public static Song Read(SongEntry entry)
    {
        var about = entry.Song;
        return new Song(
            entry.Id, about.Name.Original ?? "", string.Join(", ", about.Artist.Select(artist => artist.Original)), about.SongLengthSeconds,
            Rating(entry, Difficulty.Easy), Rating(entry, Difficulty.Medium), Rating(entry, Difficulty.Hard), Rating(entry, Difficulty.Expert));
    }

    /// <summary>The rating the game's own Tour mode uses to choose songs.</summary>
    /// <remarks>
    /// The game returns an optional number as either the plain number or nothing at all. Il2CppInterop 1.5.3 wraps it as
    /// if it were still a Nullable, so HasValue and Value read the wrong memory, and it throws when there is nothing.
    /// </remarks>
    private static float? Rating(SongEntry entry, Difficulty difficulty)
    {
        try { return TourSongSelector.GetIntensity(entry, Instrument.FiveFretGuitar, difficulty).Unbox<float>(); }
        catch (NullReferenceException) { return null; } // errors inside the game arrive as Il2CppException instead
    }
}
