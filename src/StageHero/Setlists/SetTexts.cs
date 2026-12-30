using System.Globalization;

namespace StageHero.Setlists;

using StageHero.Songs; // in here because the game has a namespace called Song, which would win over ours

/// <summary>What the setlist pages say about songs.</summary>
public static class SetTexts
{
    public const int MostStars = 5;

    /// <summary>Such as "3:45", or "1:05:00" for a whole album.</summary>
    public static string Time(double seconds) => TimeSpan.FromSeconds(seconds).ToString(seconds < 3600 ? @"m\:ss" : @"h\:mm\:ss", CultureInfo.InvariantCulture);

    /// <summary>Such as "5 songs, 21 minutes".</summary>
    public static string Size(IReadOnlyList<Song> songs)
    {
        if (songs.Count == 0) return "No songs";
        var minutes = Math.Max(1, (int)Math.Round(songs.Sum(song => song.Seconds) / 60));
        return $"{(songs.Count == 1 ? "1 song" : $"{songs.Count} songs")}, {(minutes == 1 ? "1 minute" : $"{minutes} minutes")}";
    }

    /// <summary>How a set went.</summary>
    /// <param name="played">How many of its <paramref name="size"/> songs.</param>
    /// <param name="scores">Those that could be read. Stars are only added up if none is missing.</param>
    public static string Summary(int played, int size, IReadOnlyList<(string Title, SetScore Score)> scores)
    {
        var isWhole = played >= size;
        var stars = scores.Sum(each => each.Score.Stars);
        if (scores.Count < played || stars == 0) return isWhole ? $"That was the whole set, all {size} songs. You can sit down now." : $"You played {played} of the {size} songs. The rest will keep.";

        var start = $"{(isWhole ? $"The whole set: {size} songs" : $"{played} of the {size} songs")}, {(stars == played * MostStars ? $"all {stars} stars" : stars == 1 ? "1 star" : $"{stars} stars")}.";
        if (played == 1) return $"{start} The rest will keep.";
        if (stars == played * MostStars) return $"{start} There are no more to give.";
        var best = scores.OrderByDescending(each => each.Score.Stars).ThenByDescending(each => each.Score.Accuracy).First();
        return $"{start} Best of the night: {best.Title}";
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
