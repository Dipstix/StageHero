namespace StageHero.Careers;

using StageHero.Songs; // in here because the game has a namespace called Song, which would win over ours

/// <summary>A career that a player with their own songs can have.</summary>
/// <param name="Versions">The song lists it can have, the longest first. The first one that is complete counts.</param>
/// <param name="Tiers">Those of the longest one. A shorter one can end before the last.</param>
/// <param name="SongsBeforeEnd">As in <see cref="Campaign"/>.</param>
public sealed record GhCareer(string FileName, IReadOnlyList<GhSetlist> Versions, string About, IReadOnlyList<StageStory> Tiers, Func<Level, int, int> SongsBeforeEnd)
{
    /// <summary>In the order in which the player sees them.</summary>
    public static readonly IReadOnlyList<GhCareer> All = new GhCareer[]
    {
        new("guitar-hero-1.json", new[] { GhSetlists.Gh1 }, "Six tiers, where it all began.", Gh1Story.Tiers, Gh1Story.SongsToGoOn),
        new("guitar-hero-2.json", new[] { GhSetlists.Gh2, GhSetlists.Gh2OnPlayStation }, "Eight tiers, each with an encore.", Gh2Story.Tiers, Gh1Story.SongsToGoOn),
        new("guitar-hero-3.json", new[] { GhSetlists.Gh3 }, "Eight tiers, encores and battles.", Gh3Story.Tiers, (level, _) => level <= Level.Medium ? 3 : 4),
        GhCareerFile.Load("guitar-hero-world-tour"),
        GhCareerFile.Load("guitar-hero-metallica"),
        GhCareerFile.Load("guitar-hero-5"),
        GhCareerFile.Load("guitar-hero-warriors-of-rock"),
        GhCareerFile.Load("rock-band-1"),
    };

    public string Name => Versions[0].Name;

    /// <summary>Finds its songs among those of the player.</summary>
    /// <returns>The first version that is complete, or else the one that comes closest, without tiers.</returns>
    public (GhSetlist Version, IReadOnlyList<StageSongs>? Tiers, IReadOnlyList<string> Missing) In(IReadOnlyList<AddedSong> songs)
    {
        var tries = Versions.Select(version => (Version: version, Tiers: version.Find(songs, out var missing), Missing: missing)).ToList();
        return tries.FirstOrDefault(each => each.Tiers is not null) is { Version: not null } complete ? complete : tries.MinBy(each => each.Missing.Count);
    }

    /// <summary>The career with the player's own copies of its songs.</summary>
    public Campaign With(IReadOnlyList<StageSongs> songs) => new(Name, FileName, About, "Tier", "You rock!", "Song failed", Tiers.Take(songs.Count).ToList(), SongsBeforeEnd, songs);
}
