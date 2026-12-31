namespace StageHero.Achievements;

/// <summary>What is counted from song to song because no other file remembers it. These are the names in the player's file, which stay as they are.</summary>
public static class Counters
{
    public static string Notes(string career) => $"notes.{career}";

    public static string Points(string career) => $"points.{career}";

    /// <summary>What the names for all songs of a career begin with.</summary>
    public static string Fails(string career) => $"fails.{career}.";

    /// <summary>What this song adds.</summary>
    public static IEnumerable<(string Name, int More)> Of(SongPlayed song) => song.IsPassed
        ? new[] { (Notes(song.Career), song.Numbers.NotesHit), (Points(song.Career), song.Numbers.Score) }
        : new[] { (Fails(song.Career) + song.SongId, 1) };
}
