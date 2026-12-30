using System.Globalization;

namespace StageHero.Setlists;

using StageHero.Songs; // in here because the game has a namespace called Song, which would win over ours

/// <summary>What the setlist pages say about songs.</summary>
public static class SetTexts
{
    /// <summary>Such as "3:45", or "1:05:00" for a whole album.</summary>
    public static string Time(double seconds) => TimeSpan.FromSeconds(seconds).ToString(seconds < 3600 ? @"m\:ss" : @"h\:mm\:ss", CultureInfo.InvariantCulture);

    /// <summary>Such as "5 songs, 21 minutes".</summary>
    public static string Size(IReadOnlyList<Song> songs)
    {
        if (songs.Count == 0) return "No songs";
        var minutes = Math.Max(1, (int)Math.Round(songs.Sum(song => song.Seconds) / 60));
        return $"{(songs.Count == 1 ? "1 song" : $"{songs.Count} songs")}, {(minutes == 1 ? "1 minute" : $"{minutes} minutes")}";
    }

    /// <summary>What to know before playing the selected line.</summary>
    public static string About(SetlistMenu menu, bool venuesAreOff)
    {
        if (menu.Line.Kind == SetKind.New) return "";
        if (menu.Missing == 1) return $"One song of this setlist is not in the game now or has no guitar part on {menu.Level}. It is skipped.";
        if (menu.Missing > 1) return $"{menu.Missing} songs of this setlist are not in the game now or have no guitar part on {menu.Level}. They are skipped.";
        var scores = menu.HasSongsThatNeverCount ? "Your scores count as always, but not in songs that Stage Hero adds." : "Your scores count as always.";
        return venuesAreOff ? scores : $"{scores} The game picks a venue for each song.";
    }
}
