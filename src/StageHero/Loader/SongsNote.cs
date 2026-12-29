using System.Text;

namespace StageHero.Loader;

/// <summary>What the player has of one career.</summary>
/// <param name="Missing">The titles that are not there.</param>
/// <param name="Unreadable">The copies of songs that are there, but have no good copy.</param>
/// <param name="LongerCount">How many songs the longer version of the career has, if there is one.</param>
/// <param name="MissingForLonger">The same as Missing, for the songs that only the longer version needs.</param>
/// <param name="UnreadableForLonger">The same as Unreadable, for those.</param>
public sealed record CareerSongs(string Name, int Count, IReadOnlyList<string> Missing, IReadOnlyList<BadCopy> Unreadable, int LongerCount, IReadOnlyList<string> MissingForLonger, IReadOnlyList<BadCopy> UnreadableForLonger)
{
    /// <summary>How many can be played.</summary>
    public int Good => Count - Missing.Count - Unreadable.Select(copy => copy.Title).Distinct().Count();
}

/// <summary>
/// The note in the folder for the player's songs. It says what belongs in there, and after each start of the game which songs are
/// still missing, so that nobody has to look in a log for that.
/// </summary>
public static class SongsNote
{
    public const string FileName = "READ ME - your songs.txt";

    /// <summary>The folder that is used if the player has chosen no other, next to the game.</summary>
    public const string Folder = "Guitar Hero Songs";

    public static string Write(IReadOnlyList<CareerSongs> careers)
    {
        var text = new StringBuilder();
        text.AppendLine("PUT YOUR GUITAR HERO SONGS IN THIS FOLDER");
        text.AppendLine();
        text.AppendLine("Stage Hero comes with no songs. It plays the ones you made from your own discs, in the Clone Hero format:");
        text.AppendLine("a folder for each song, with song.ini, notes.mid or notes.chart, and the sound (.ogg, .mp3, .wav or .flac).");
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
            text.AppendLine(career.Good == career.Count ? $"{career.Name}: all {career.Count} songs. Ready to play!" : $"{career.Name}: {career.Good} of {career.Count} songs");
            if (career.Missing.Count == career.Count) continue;
            foreach (var title in career.Missing) text.AppendLine($"   missing: {title}");
            foreach (var copy in career.Unreadable) text.AppendLine($"   cannot be read: {copy.Title}, in {copy}");
            if (career.Good == career.Count && career.MissingForLonger.Count > 0) text.AppendLine($"   For all {career.LongerCount} songs, missing: {string.Join(", ", career.MissingForLonger)}");
            foreach (var copy in career.UnreadableForLonger) text.AppendLine($"   For all {career.LongerCount} songs: {copy.Title} cannot be read, in {copy}");
        }

        if (careers.Any(career => career.Missing.Count > 0 && career.Missing.Count < career.Count))
            text.AppendLine().AppendLine("Is a missing song there after all? Then its title or artist in song.ini is not the original one.");
        return text.ToString();
    }
}
