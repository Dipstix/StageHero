namespace StageHero.Careers;

using StageHero.Songs; // in here because the game has a namespace called Song, which would win over ours

/// <summary>What the player sees on stage after a song also says how they played it, not only what it opened.</summary>
public static class SongVerdict
{
    public const string AllStars = "They want your autograph!", Better = "Better than last time!", Close = "That was close. They loved it.", Request = "They got their song!", EveryNote = "Not one note missed!";

    private const int MostStars = 5;

    /// <summary>Counts the song, and says what the player sees. Null if there is nothing to say.</summary>
    /// <param name="end">How the song went, or null if that could not be read.</param>
    public static EndMoment? For(CareerBook careers, Song song, Level level, SongEnd? end)
    {
        var before = careers[level].Stars(song);
        if (careers.SongEnded(song, level, end) is not { } moment) return null;
        if (!moment.Passed) return moment;

        var stars = Math.Clamp(end!.Value.Stars, 0, MostStars);
        var isPlain = moment.Size == MomentSize.Song && moment.Title == Story.PassLine; // a boss, an encore and the original words of another game say it better
        return moment with
        {
            Title = isPlain ? Words(stars, before, moment.IsRequest, end.Value.Numbers.IsFullCombo) ?? moment.Title : moment.Title,
            Stars = stars,
            HasGoldStars = end.Value.Stars >= Career.GoldStars,
            IsFullCombo = end.Value.Numbers.IsFullCombo,
            IsBossWin = careers[level].Slots.First(slot => slot.Song.Id == song.Id).Kind == SlotKind.Boss,
        };
    }

    /// <summary>The big words, or null for the usual ones.</summary>
    /// <param name="before">The most stars until now, or null if the song was never passed.</param>
    /// <param name="isRequest">The crowd had asked for it.</param>
    /// <param name="isFullCombo">Nothing was missed, which is more than all stars.</param>
    public static string? Words(int stars, int? before, bool isRequest = false, bool isFullCombo = false) =>
        isFullCombo ? EveryNote
        : stars >= MostStars ? AllStars
        : stars > before ? Better
        : isRequest ? Request
        : stars <= 1 ? Close
        : null;
}
