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

    public static Song Read(SongEntry entry)
    {
        var about = entry.Song;
        return new Song(
            entry.Id, about.Name.Original, string.Join(", ", about.Artist.Select(artist => artist.Original)), about.SongLengthSeconds,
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
