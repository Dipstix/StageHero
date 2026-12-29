using StageHero.Careers;
using StageHero.Songs;

namespace StageHero.Loader;

/// <summary>A copy of a song that is there but cannot be played, and why.</summary>
/// <param name="Title">What the song is called in the career.</param>
public sealed record BadCopy(string Title, string Path, string Error)
{
    public override string ToString() => $"{Path}: {Error}";
}

/// <summary>
/// The copies that a career is played with. The player can have a song more than once, for example also as a chart by a fan
/// that is only for Expert. One that cannot be played must not switch the career off, so then the next one is tried.
/// </summary>
/// <param name="Tiers">Its songs by their Ids in the game, or null if the career is not complete.</param>
/// <param name="Missing">The titles without a copy that can be played.</param>
/// <param name="Songs">In the order of the career, or none if it is not complete.</param>
/// <param name="BadCopies">Those that were tried.</param>
public sealed record SongChoice(
    GhSetlist Version, IReadOnlyList<StageSongs>? Tiers, IReadOnlyList<string> Missing, IReadOnlyList<(SongFolder Folder, SongChart Chart)> Songs, IReadOnlyList<BadCopy> BadCopies)
{
    /// <summary>The bad copies of songs that have no good one.</summary>
    public IReadOnlyList<BadCopy> Unreadable => BadCopies.Where(copy => Missing.Contains(copy.Title)).ToList();

    /// <summary>The titles without any copy.</summary>
    public IReadOnlyList<string> NotThere => Missing.Except(BadCopies.Select(copy => copy.Title)).ToList();

    /// <summary>Reads one copy of each song, and another only if that one is bad. Nothing is read for a career that is not complete anyway.</summary>
    public static SongChoice For(GhCareer career, IReadOnlyList<AddedSong> found)
    {
        var good = new Dictionary<Copy, (SongFolder, SongChart)>();
        var bad = new Dictionary<string, BadCopy>(); // by their paths
        while (true)
        {
            var (version, tiers, missing) = career.In(found.Where(song => !bad.ContainsKey(song.Id)).ToList());
            if (tiers is null) return new(version, null, missing, Array.Empty<(SongFolder, SongChart)>(), bad.Values.ToList());

            var ids = tiers.Select(version.IdsOf).ToList();
            var copies = ids.SelectMany((tier, i) => tier.All.Zip(tiers[i].All, version.Tiers[i].Titles.All)
                .Select(song => new Copy(song.First, song.Second, song.Third, song.First == tier.Boss ? career.Tiers[i].Rival?.Name : null))).ToList();
            foreach (var (copy, song, error) in copies.Where(copy => !good.ContainsKey(copy)).AsParallel().AsOrdered().Select(Read).ToList())
            {
                if (song is { } read) good[copy] = read;
                else bad[copy.Path] = new(copy.Title, copy.Path, error);
            }

            if (copies.All(good.ContainsKey)) return new(version, ids, missing, copies.Select(copy => good[copy]).ToList(), bad.Values.ToList());
        }
    }

    /// <summary>With both kinds of notes in its folder, the second is read if the first is no good.</summary>
    private static (Copy Copy, (SongFolder, SongChart)? Song, string Error) Read(Copy copy)
    {
        var errors = new List<string>();
        foreach (var notes in SongFile.NotesIn(copy.Path).DefaultIfEmpty())
        {
            try
            {
                var folder = new SongFolder(copy.Id, copy.Path, copy.Rival, notes);
                var chart = folder.ReadChart();
                if (chart.HasEveryLevel) return (copy, (folder, chart), "");
                errors.Add($"Its {Path.GetFileName(notes)} has no guitar part for every difficulty.");
            }
            catch (Exception error) { errors.Add(error.Message); }
        }

        return (copy, null, string.Join(" ", errors.Distinct()));
    }

    /// <param name="Id">What the game will know it by.</param>
    private sealed record Copy(string Id, string Path, string Title, string? Rival);
}
