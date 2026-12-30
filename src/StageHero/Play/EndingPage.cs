using System.Globalization;
using StageHero.Audio;
using StageHero.Careers;
using StageHero.Shop;

namespace StageHero.Play;

/// <summary>One number of the tour.</summary>
/// <param name="Of">What all there is would be, or null.</param>
public readonly record struct TourTile(string Label, long Number, string Text, string Remark, string? Of = null)
{
    /// <summary>The number on its way up.</summary>
    /// <param name="part">From 0 to 1.</param>
    public string At(float part) => part >= 1f ? Text : $"{(Text.StartsWith('$') ? "$" : "")}{((long)(Number * (1 - Math.Pow(1 - part, 3)))).ToString("N0", CultureInfo.InvariantCulture)}";
}

/// <summary>The page after the last scene of a career: the player's own tour in numbers, one after another, and what there still is to do.</summary>
public sealed class EndingPage : PageRun
{
    public const int Title = 0, FirstTile = 1;

    private const double TitleAt = 0.4, TilesAt = 1.3, TileSeconds = 0.5, NextAfter = 0.9, ButtonsAfter = 0.6;

    public EndingPage(TourNumbers tour, double now) : this(tour, TilesOf(tour), now)
    {
    }

    private EndingPage(TourNumbers tour, IReadOnlyList<TourTile> tiles, double now) : base(Steps(tiles.Count), now) => (Tour, Tiles, Nexts) = (tour, tiles, NextsOf(tour));

    public TourNumbers Tour { get; }

    public IReadOnlyList<TourTile> Tiles { get; }

    /// <summary>What there still is to do.</summary>
    public IReadOnlyList<string> Nexts { get; }

    /// <summary>The step with the last line about the tour, and with <see cref="Nexts"/>.</summary>
    public int Next => FirstTile + Tiles.Count;

    /// <summary>The words over all of it.</summary>
    public string Headline => Tour.Band is null ? "That was your tour" : "They heard you";

    /// <summary>What the van does. Only a story has one.</summary>
    public string? Van => Tour.Band is null ? null : "One van. Still only turns left.";

    private static IReadOnlyList<TourTile> TilesOf(TourNumbers tour)
    {
        var tiles = new List<TourTile>
        {
            Tile("Songs", tour.Songs, tour.Songs == tour.AllSongs ? "Every single one. Even the long ones." : "The neighbours know all of them.", tour.AllSongs),
            Tile("Stars", tour.Stars, tour.Stars == tour.AllSongs * 5 ? "There are no more. We looked." : "The crowd lost count early.", tour.AllSongs * 5),
        };
        if (tour.AllBosses > 0) tiles.Add(Tile("Bosses beaten", tour.Bosses, tour.Bosses == tour.AllBosses ? "All of them ask how you are." : "The others are still waiting for you.", tour.AllBosses));
        if (tour.Tips is > 0 and var tips) tiles.Add(new TourTile("Tips", tips, Tips.Money(tips), "From all your careers. Mostly coins."));
        if (tour.Band is { } band) tiles.Add(new TourTile("Fans", band.Fans, Count(band.Fans), "The first 41 say they knew you before that."));
        return tiles;

        static TourTile Tile(string label, int number, string remark, int all) => new(label, number, Count(number), remark, Count(all));
    }

    private static IReadOnlyList<string> NextsOf(TourNumbers tour)
    {
        var nexts = new List<string>();
        if (tour.AllSongs - tour.Songs is > 0 and var left) nexts.Add(left == 1 ? "One song has not heard from you yet." : $"{left} songs have not heard from you yet.");
        if (tour.LevelsLeft.Count > 0) nexts.Add($"On {tour.LevelsLeft[0]} it is the same road, with more notes on it.");
        if (tour.Tips is not null) nexts.Add("The crowd has requests, and the shop takes coins.");
        return nexts;
    }

    private static string Count(long number) => number.ToString("N0", CultureInfo.InvariantCulture);

    private static IReadOnlyList<PageStep> Steps(int tiles)
    {
        var steps = new List<PageStep> { new(TitleAt, MomentEffect.Trophy) };
        steps.AddRange(Enumerable.Range(0, tiles).Select(i => new PageStep(TilesAt + i * TileSeconds, MomentEffect.Row)));
        var last = TilesAt + (tiles - 1) * TileSeconds + NextAfter;
        steps.Add(new PageStep(last, MomentEffect.Surge));
        steps.Add(new PageStep(last + ButtonsAfter));
        return steps;
    }
}
