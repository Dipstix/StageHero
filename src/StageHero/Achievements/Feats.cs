using StageHero.Careers;

namespace StageHero.Achievements;

using StageHero.Songs; // in here because the game has a namespace called Song, which would win over ours

/// <summary>What a song that has just ended says about the player, if they passed it.</summary>
public static class Feats
{
    private const int OldRivals = 5; // times that they have met, on all difficulties

    /// <summary>Call this before the career counts the song.</summary>
    /// <param name="end">How the song went, or null if that could not be read.</param>
    public static IReadOnlyList<Feat> Of(CareerBook careers, Song song, Level level, SongEnd? end)
    {
        var feats = new List<Feat>();
        if (end is { Numbers.IsFlawless: true })
        {
            feats.Add(Feat.NoMiss);
            if (level == Level.Expert) feats.Add(Feat.NoMissOnExpert);
        }

        var career = careers[level];
        if (career.Slots.FirstOrDefault(slot => slot.Song.Id == song.Id) is { Kind: SlotKind.Boss } boss && !careers.StagesOfBeatenBosses.Contains(boss.Stage))
        {
            var met = careers.TimesMet(boss.Stage);
            if (met == 1 && !careers.HasLostTo(song)) feats.Add(Feat.FirstTry);
            if (met >= OldRivals) feats.Add(Feat.OldRival);
        }

        return feats;
    }
}
