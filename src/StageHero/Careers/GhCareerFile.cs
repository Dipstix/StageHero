using System.Text.Json;

namespace StageHero.Careers;

using StageHero.Songs; // in here because the game has a namespace called Song, which would win over ours

/// <summary>
/// A career that is only a file: the tiers, their songs, and what is said about them. So another game needs no code of its own. The files are
/// in Careers/GuitarHero and are part of the mod. A song is its title and its artist, with a line between them.
/// </summary>
/// <param name="Code">What the places of its songs begin with. Progress is saved by place, so this and the order never change.</param>
/// <param name="Game">What a song.ini calls this game.</param>
/// <param name="PartToGoOn">How much of the songs of a tier opens the next one, such as 0.75.</param>
public sealed record GhCareerFile(string Name, string About, string Code, string Game, double PartToGoOn, IReadOnlyList<GhCareerFile.Tier> Tiers)
{
    private static readonly JsonSerializerOptions Options = new() { PropertyNameCaseInsensitive = true };

    /// <param name="Venue">The number of its venue in Stage Tour.</param>
    /// <param name="IsBonus">Only some versions of the game had it. It comes after all others, and without its songs the career ends before it.</param>
    public sealed record Tier(string Title, string About, int Venue, IReadOnlyList<string> Songs, string? Encore = null, bool IsBonus = false);

    /// <summary>One that is part of the mod.</summary>
    /// <param name="key">Its name, which is also that of the file with the progress. It never changes.</param>
    public static GhCareer Load(string key)
    {
        using var file = typeof(GhCareerFile).Assembly.GetManifestResourceStream($"StageHero.Careers.{key}.json") ?? throw new InvalidOperationException($"The career {key} is not in the mod.");
        using var text = new StreamReader(file);
        return Read(key, text.ReadToEnd());
    }

    public static GhCareer Read(string key, string json)
    {
        var file = JsonSerializer.Deserialize<GhCareerFile>(json, Options) ?? throw new InvalidDataException($"The career {key} is empty.");
        var whole = file.SetlistOf(file.Tiers, null);
        var usual = file.Tiers.Where(tier => !tier.IsBonus).ToList();
        var versions = usual.Count == file.Tiers.Count ? new[] { whole } : new[] { whole, file.SetlistOf(usual, whole) };
        return new($"{key}.json", versions, file.About, file.Tiers.Select(tier => new StageStory(tier.Title, null, tier.About, null, null, "", Venue: tier.Venue)).ToList(), (_, songs) => file.SongsToGoOn(songs));
    }

    /// <summary>The same on every difficulty, and never none.</summary>
    private int SongsToGoOn(int songs) => Math.Max(1, (int)Math.Round(songs * PartToGoOn, MidpointRounding.AwayFromZero));

    private GhSetlist SetlistOf(IEnumerable<Tier> tiers, GhSetlist? longer) =>
        new(Name, Code, Game, tiers.Select(tier => new GhTier(tier.Songs.Select(SongOf).ToArray(), tier.Encore is { } encore ? SongOf(encore) : null)).ToList(), longer);

    private static (string Title, string Artist) SongOf(string line) =>
        line.Split(" | ") is { Length: 2 } parts ? (parts[0], parts[1]) : throw new InvalidDataException($"'{line}' is not a title and an artist.");
}
