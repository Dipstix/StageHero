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
/// <param name="ForLonger">The titles that a longer version of the career needs too, if there is one.</param>
public sealed record SongCopies(
    GhSetlist Version, IReadOnlyList<StageSongs>? Tiers, IReadOnlyList<string> Missing, IReadOnlyList<(SongFolder Folder, SongChart Chart)> Songs, IReadOnlyList<BadCopy> BadCopies, IReadOnlyList<string> ForLonger)
{
    /// <summary>The bad copies of songs that have no good one.</summary>
    public IReadOnlyList<BadCopy> Unreadable => BadOf(Missing);

    /// <summary>The titles without any copy.</summary>
    public IReadOnlyList<string> NotThere => Missing.Except(BadCopies.Select(copy => copy.Title)).ToList();

    /// <summary>What to tell the player about it.</summary>
    /// <param name="name">Of the career.</param>
    public CareerSongs ForNote(string name) => new(name, Version.SongCount, NotThere, Unreadable, Version.Longer?.SongCount ?? 0, ForLonger.Except(BadOf(ForLonger).Select(copy => copy.Title)).ToList(), BadOf(ForLonger));

    /// <summary>Reads one copy of each song, and another only if that one is bad. Nothing is read for a career that is not complete anyway.</summary>
    /// <param name="stop">Then it ends with an <see cref="OperationCanceledException"/>.</param>
    public static SongCopies For(GhCareer career, IReadOnlyList<AddedSong> found, CancellationToken stop = default)
    {
        var good = new Dictionary<Copy, (SongFolder, SongChart)>();
        var bad = new Dictionary<string, BadCopy>(); // by their paths
        while (true)
        {
            stop.ThrowIfCancellationRequested();
            var left = found.Where(song => !bad.ContainsKey(song.Id)).ToList();
            var (version, tiers, missing) = career.In(left);
            IReadOnlyList<string> forLonger = Array.Empty<string>();
            version.Longer?.Find(left, out forLonger);
            if (tiers is null) return new(version, null, missing, Array.Empty<(SongFolder, SongChart)>(), bad.Values.ToList(), forLonger.Except(missing).ToList());

            var ids = tiers.Select(version.IdsOf).ToList();
            var copies = ids.SelectMany((tier, i) => tier.All.Zip(tiers[i].All, version.Tiers[i].Titles.All)
                .Select(song => new Copy(song.First, song.Second, song.Third, song.First == tier.Boss ? career.Tiers[i].Rival?.Name : null))).ToList();
            foreach (var (copy, song, error) in copies.Where(copy => !good.ContainsKey(copy)).AsParallel().AsOrdered().WithCancellation(stop).Select(Read).ToList())
            {
                if (song is { } read) good[copy] = read;
                else bad[copy.Path] = new(copy.Title, copy.Path, error);
            }

            if (!copies.All(good.ContainsKey)) continue;
            return new(version, ids, missing, copies.Select(copy => good[copy]).ToList(), bad.Values.ToList(), forLonger);
        }
    }

    private IReadOnlyList<BadCopy> BadOf(IReadOnlyList<string> titles) => BadCopies.Where(copy => titles.Contains(copy.Title)).ToList();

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
                if (WhatIsMissingIn(chart, isBattle: copy.Rival is not null) is not { } lacks) return (copy, (folder, chart), "");
                errors.Add($"Its {Path.GetFileName(notes)} has no {lacks}.");
            }
            catch (Exception error) { errors.Add(error.Message); }
        }

        return (copy, null, string.Join(" ", errors.Distinct()));
    }

    private static string? WhatIsMissingIn(SongChart chart, bool isBattle)
    {
        if (chart.Lead is not { HasEveryLevel: true } lead) return "guitar part for every difficulty";
        if (!isBattle) return null;
        if (chart.Second is not { HasEveryLevel: true }) return "part for the boss on every difficulty";
        return lead.Powers.Count == 0 ? "Stage Power phrases, and without those nobody can win a battle" : null;
    }

    /// <param name="Id">What the game will know it by.</param>
    /// <param name="Rival">Who plays the other half of it against the player, or null.</param>
    private sealed record Copy(string Id, string Path, string Title, string? Rival);
}
