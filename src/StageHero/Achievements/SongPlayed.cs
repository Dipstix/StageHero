using StageHero.Careers;

namespace StageHero.Achievements;

using StageHero.Songs; // in here because the game has a namespace called Song, which would win over ours

/// <summary>A career song that the player has just passed or failed.</summary>
/// <param name="Career">The key of the campaign.</param>
/// <param name="Place">Its place among all songs of its stage, from 1. A boss and an encore come after the others.</param>
/// <param name="FailedAt">How much of the song they had played when the crowd gave up, from 0 to 1, or null if they passed it.</param>
public sealed record SongPlayed(string Career, string SongId, int Stage, SlotKind Kind, int Place, Level Level, SongNumbers Numbers, double? FailedAt = null)
{
    public bool IsPassed => FailedAt is null;

    /// <summary>Null if the career no longer has this song.</summary>
    public static SongPlayed? Of(CareerBook careers, Song song, Level level, SongNumbers numbers, double? failedAt = null)
    {
        foreach (var stage in careers[level].Stages)
        {
            for (var i = 0; i < stage.Slots.Count; i++)
                if (stage.Slots[i] is var slot && slot.Song.Id == song.Id) return new(careers.Campaign.Key, song.Id, stage.Number, slot.Kind, i + 1, level, numbers, failedAt);
        }

        return null;
    }
}
