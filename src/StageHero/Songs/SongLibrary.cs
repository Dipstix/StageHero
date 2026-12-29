using StageHero.Careers;

namespace StageHero.Songs;

/// <summary>A campaign with songs that the player added to the game.</summary>
internal sealed record AddedCampaign(Campaign Campaign, IReadOnlyList<Song> Songs);

/// <summary>Reads the game's songs once the game has loaded them, and holds them for the rest of the mod.</summary>
internal sealed class SongLibrary
{
    private const double SecondsBetweenChecks = 1;

    private double _nextCheck;

    /// <summary>Null until the game has loaded its songs, and for good if their ratings were misread.</summary>
    public IReadOnlyList<Song>? Songs { get; private set; }

    /// <summary>The campaigns for songs that the player added, if this build has any and their songs are all there. They come at the same moment as the others.</summary>
    public IReadOnlyList<AddedCampaign> Added { get; private set; } = Array.Empty<AddedCampaign>();

    /// <summary>Why one of those is missing, for a player who seems to have its songs.</summary>
    public string? AddedProblem { get; private set; }

    /// <summary>What the main menu says about those campaigns, or null if there are none.</summary>
    public string? MenuLine
    {
        get
        {
            if (Added.Count == 0) return null;
            return Added.Count == 1 ? $"Or play the {Added[0].Campaign.Name} career with your own songs." : $"Or play one of {Added.Count} more careers with your own songs.";
        }
    }

#if GUITAR_HERO
    /// <summary>Adds the songs of that campaign to the game.</summary>
    public Loader.AddedSongs? Loader { get; init; }
#endif

    public void Update(double now)
    {
        if (Songs is not null || now < _nextCheck) return;
        _nextCheck = now + SecondsBetweenChecks;

        if (SongReader.TryRead() is not { } songs) return;
        if (SongOrder.FindMisreading(songs, Level.Hard) is { } problem) throw new InvalidDataException($"The song ratings were misread ({problem}). A game update may have changed them.");

#if GUITAR_HERO
        if (Loader is not null)
        {
            AddedProblem = Loader.Problem;
            Added = Loader.Careers.Select(TryRead).OfType<AddedCampaign>().ToList();
        }
#endif

        Songs = songs;
    }

#if GUITAR_HERO
    private AddedCampaign? TryRead((GhCareer Career, IReadOnlyList<StageSongs> Tiers) added)
    {
        try { return GhReader.Read(added.Career, added.Tiers); }
        catch (Exception error)
        {
            AddedProblem = $"The {added.Career.Name} career is off, because its songs could not be read. See BepInEx\\LogOutput.log.";
            Plugin.Logger.LogError($"The {added.Career.Name} songs could not be read, so that career is off. {error}");
            return null;
        }
    }
#endif
}
