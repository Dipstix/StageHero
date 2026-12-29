using RebirthClient.Common;
using StageHero.Careers;

namespace StageHero.Songs;

/// <summary>Makes the campaigns of the player's own songs, once the loader has added them to the game.</summary>
internal static class GhReader
{
    /// <param name="tiers">The Ids of its songs in the game.</param>
    public static AddedCampaign Read(GhCareer career, IReadOnlyList<StageSongs> tiers)
    {
        var songs = tiers.SelectMany(tier => tier.All).Select(id => SongReader.Read(GlobalVariables.Songs.Cache[id])).ToList();
        var unrated = songs.Where(song => Enum.GetValues<Level>().Any(level => song.Rating(level) is null)).Select(song => song.Title).ToList();
        if (unrated.Count > 0) throw new InvalidDataException($"The game did not rate these songs on every difficulty: {string.Join(", ", unrated)}.");
        return new(career.With(tiers), songs);
    }
}
