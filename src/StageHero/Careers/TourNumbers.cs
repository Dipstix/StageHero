namespace StageHero.Careers;

using StageHero.Songs; // in here because the game has a namespace called Song, which would win over ours

/// <summary>How a career went on one difficulty, in numbers that are saved. Nothing here is made up, except for the fans.</summary>
/// <param name="Bosses">How many of them the player has beaten, on any difficulty.</param>
/// <param name="Tips">Everything that the crowd ever paid, in all careers, or null if nobody knows.</param>
/// <param name="Band">How the story leaves the band, or null if the career has none.</param>
/// <param name="LevelsLeft">The difficulties that are harder and not done yet.</param>
public sealed record TourNumbers(string Career, Level Level, int Songs, int AllSongs, int Stars, int Bosses, int AllBosses, int? Tips, BandLife? Band, IReadOnlyList<Level> LevelsLeft)
{
    /// <summary>All stages of this career are behind the player.</summary>
    public static bool IsComplete(Career career) => career.Stages.Count > 0 && career.Stages.All(career.IsCleared);

    public static TourNumbers Of(CareerBook book, Level level, int? tips)
    {
        var career = book[level];
        var stars = career.Slots.Select(slot => career.Stars(slot.Song)).ToList();
        return new(book.Campaign.Name, level, stars.Count(each => each is not null), stars.Count, stars.Sum(each => Math.Clamp(each ?? 0, 0, 5)),
            book.Bosses.Count(boss => boss.IsBeaten), book.Bosses.Count(), tips, book.Campaign.Scenes?[^1].Band,
            Enum.GetValues<Level>().Where(each => each > level && !IsComplete(book[each])).ToList());
    }
}
