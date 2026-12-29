using System.Text;

namespace StageHero.Loader;

/// <summary>What the player has of one career.</summary>
/// <param name="Missing">The titles that are not there.</param>
public sealed record CareerSongs(string Name, int Count, IReadOnlyList<string> Missing);

/// <summary>
/// The note in the folder for the player's songs. It says what belongs in there, and after each start of the game which songs are
/// still missing, so that nobody has to look in a log for that.
/// </summary>
public static class SongsNote
{
    public const string FileName = "READ ME - your songs.txt";

    /// <summary>The folder that is used if the player has chosen no other, next to the game.</summary>
    public const string Folder = "Guitar Hero Songs";

    /// <param name="onlyCharts">How many folders have notes that Stage Hero cannot read.</param>
    /// <param name="unreadable">What is wrong with songs that are there.</param>
    public static string Write(IReadOnlyList<CareerSongs> careers, int onlyCharts, IReadOnlyList<string> unreadable)
    {
        var text = new StringBuilder();
        text.AppendLine("PUT YOUR GUITAR HERO SONGS IN THIS FOLDER");
        text.AppendLine();
        text.AppendLine("Stage Hero comes with no songs. It plays the ones you made from your own discs, in the Clone Hero format:");
        text.AppendLine("a folder for each song, with song.ini, notes.mid and the sound (.ogg, .mp3, .wav or .flac).");
        text.AppendLine();
        text.AppendLine($"1. Copy the song folders in here. They can also be in other folders, up to {SongSearch.Depth} deep.");
        text.AppendLine("2. Start Stage Tour and open Stage Hero. Every career that has all its songs is there.");
        text.AppendLine();
        text.AppendLine("Your songs are only read, never changed. To keep them somewhere else, set SongsFolder in");
        text.AppendLine("BepInEx\\config\\com.stagehero.mod.cfg to that folder. Then this one is not needed.");
        text.AppendLine();
        text.AppendLine();
        text.AppendLine("WHAT STAGE HERO FOUND THE LAST TIME THE GAME STARTED");
        foreach (var career in careers)
        {
            text.AppendLine();
            text.AppendLine(career.Missing.Count == 0 ? $"{career.Name}: all {career.Count} songs. Ready to play!" : $"{career.Name}: {career.Count - career.Missing.Count} of {career.Count} songs");
            if (career.Missing.Count == career.Count) continue;
            foreach (var title in career.Missing) text.AppendLine($"   missing: {title}");
        }

        if (unreadable.Count > 0) text.AppendLine().AppendLine("These songs are there, but could not be read:");
        foreach (var song in unreadable) text.AppendLine($"   {song}");
        if (onlyCharts > 0) text.AppendLine().AppendLine($"{onlyCharts} folders have a notes.chart and no notes.mid. Stage Hero can only read notes.mid.");
        if (careers.Any(career => career.Missing.Count > 0 && career.Missing.Count < career.Count))
            text.AppendLine().AppendLine("Is a missing song there after all? Then its title or artist in song.ini is not the original one.");
        return text.ToString();
    }
}
