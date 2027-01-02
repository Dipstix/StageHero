using System.Text;
using System.Text.RegularExpressions;
using StageHero.Careers;

namespace StageHero.Songs;

/// <summary>A song that was added to the game.</summary>
/// <param name="Place">Where its song.ini says it belongs in a career, such as "gh3_2.4", or an empty text.</param>
/// <param name="IsCareerBoss">Its song.ini says that it is a boss's song as it is in the career, where the boss plays the other half.</param>
/// <param name="Artist">Who made it, or an empty text.</param>
/// <param name="Game">The game that its song.ini says it is from, such as "gh2", or an empty text.</param>
/// <param name="IsText">Its notes are only in a notes.chart.</param>
public sealed record AddedSong(string Id, string Title, string Place, bool IsCareerBoss = false, string Artist = "", string Game = "", bool IsText = false)
{
    private const RegexOptions PerLine = RegexOptions.Multiline | RegexOptions.IgnoreCase;

    /// <param name="ini">The text of its song.ini.</param>
    public static AddedSong Read(string id, string title, string ini)
    {
        return new(id, title, Value("unlock_id"), Regex.IsMatch(ini, @"^[ \t]*loading_phrase[ \t]*=.*\bCareer Boss Battle version\b", PerLine), Value("artist"), Value("icon"));

        string Value(string name) => Regex.Match(ini, $@"^[ \t]*{name}[ \t]*=[ \t]*([^\r\n]*)", PerLine).Groups[1].Value.Trim();
    }
}

/// <summary>The titles and artists of a tier. Where people name different artists for a song, all of them are there, with " / " between them.</summary>
/// <param name="Boss">The titles that the boss's song can have, the first choice first.</param>
public sealed record GhTier((string Title, string Artist)[] Songs, (string Title, string Artist)? Encore = null, string[]? Boss = null)
{
    public StageSongs Titles => new(Songs.Select(song => song.Title).ToList(), Boss?[0], Array.Empty<string>(), Encore?.Title);
}

/// <summary>
/// The solo career of a Guitar Hero or Rock Band game, which it finds in the songs that the player added. Copies made for Clone Hero can
/// say where each song belongs: "gh3_2.4" is the fourth song of tier 2, and "gh3_2enc" its encore. A song that does not say
/// it goes by its title and artist, and a boss always by the title. The bosses were also sold on their own, as longer
/// versions without a rival, but only those of the career can be a battle.
/// </summary>
/// <param name="Code">What its places begin with. Progress is saved by place, so this never changes.</param>
/// <param name="Game">What a song.ini calls this game.</param>
/// <param name="Longer">The version of this career that has all of these songs and more. Progress goes by its places, so a player who gets the other songs later keeps their stars.</param>
public sealed record GhSetlist(string Name, string Code, string Game, IReadOnlyList<GhTier> Tiers, GhSetlist? Longer = null)
{
    // Other ways to write a title that say more than an accent or an "and", both as Plain leaves them.
    private static readonly IReadOnlyDictionary<string, string> OtherTitles = new Dictionary<string, string>
    {
        ["miserlou"] = "misirlou", ["killininnameof"] = "killininname", ["carryonmywaywardson"] = "carryonwaywardson",
        ["saturdaynightsalrightforfightin"] = "saturdaynightsalright", ["zakkwyldeguitarbattle"] = "zakkwyldeguitarduel", ["tednugentguitarbattle"] = "tednugentguitarduel",
    };

    private static readonly string[] OtherVersions = { "(Co-op)", "(Vocal Version)" };

    public int SongCount => Tiers.Sum(tier => tier.Songs.Length + (tier.Encore is null ? 0 : 1) + (tier.Boss is null ? 0 : 1));

    /// <summary>The player seems to have this game. Some songs of the first one were also sold with others, so a few do not count.</summary>
    public bool IsMostlyThere(IReadOnlyList<string> missing) => missing.Count < SongCount / 2;

    /// <summary>The songs of each tier, or null if this is not a complete career.</summary>
    /// <param name="missing">The titles that are not there.</param>
    public IReadOnlyList<StageSongs>? Find(IEnumerable<AddedSong> songs, out IReadOnlyList<string> missing)
    {
        // The versions for two players have the same place as the normal ones, and those for singers the same title. Some songs were sold again for a later game, and
        // a notes.chart is often made by a fan, only for Expert. The songs come in no certain order, and of two copies that seem
        // as good it always has to be the same one.
        var solo = songs.Where(song => !OtherVersions.Any(version => song.Title.EndsWith(version, StringComparison.OrdinalIgnoreCase)))
            .OrderByDescending(song => Same(song.Game, Game)).ThenBy(song => song.IsText).ThenBy(song => song.Id, StringComparer.Ordinal).ToList();
        var byTitle = solo.Where(song => !IsTierPlace(song.Place)).ToLookup(song => Plain(song.Title));
        var notThere = new List<string>();
        var tiers = Tiers.Select((tier, i) => new StageSongs(
            tier.Songs.Select((song, n) => At($"{Code}_{i + 1}.{n + 1}", song)).OfType<string>().ToList(),
            tier.Boss is { } titles ? Boss(titles) : null,
            Array.Empty<string>(),
            tier.Encore is { } encore ? At($"{Code}_{i + 1}enc", encore) : null)).ToList();

        missing = notThere;
        return notThere.Count == 0 ? tiers : null;

        string? At(string place, (string Title, string Artist) known) => Take(
            solo.Where(song => Same(song.Place, place) || Same(song.Place, PlaceOf(known.Title)!)).Concat(byTitle[Plain(known.Title)].Where(song => known.Artist.Split(" / ").Any(artist => Plain(song.Artist).Contains(Plain(artist), StringComparison.Ordinal)))),
            known.Title);

        string? Boss(string[] titles) => Take(titles.SelectMany(title => solo.Where(song => !IsTierPlace(song.Place) && Same(song.Title, title))).OrderByDescending(song => song.IsCareerBoss), titles[0]);

        string? Take(IEnumerable<AddedSong> found, string name)
        {
            var id = found.FirstOrDefault()?.Id;
            if (id is null) notThere.Add(name);
            return id;
        }

        static bool Same(string a, string b) => a.Equals(b, StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    /// What the songs of a tier are called in Stage Tour. That goes by their places, so the player can move or rename the
    /// folders without losing their progress.
    /// </summary>
    /// <param name="index">The number of the tier, from 0.</param>
    public StageSongs IdsOf(StageSongs tier, int index)
    {
        var known = Tiers[index];
        return new(
            known.Songs.Select(song => IdOf(song.Title)).ToList(), tier.Boss is null ? null : $"{Song.OurPrefix}{Code}_{index + 1}boss",
            Array.Empty<string>(), known.Encore is { } encore ? IdOf(encore.Title) : null);
    }

    private string IdOf(string title) => Song.OurPrefix + PlaceOf(title);

    /// <summary>What a song.ini can say to be this song, or null if there is no such title. It is a place in the longest version, which the others know too.</summary>
    public string? PlaceOf(string title)
    {
        if (Longer is not null) return Longer.PlaceOf(title);
        for (var i = 0; i < Tiers.Count; i++)
        {
            var n = Array.FindIndex(Tiers[i].Songs, song => song.Title == title);
            if (n >= 0) return $"{Code}_{i + 1}.{n + 1}";
            if (Tiers[i].Encore?.Title == title) return $"{Code}_{i + 1}enc";
        }

        return null;
    }

    /// <summary>The place of a song or an encore of this career, not of a boss.</summary>
    private bool IsTierPlace(string place)
    {
        var match = Regex.Match(place, $@"^{Code}_([1-9][0-9]?)(?:\.([1-9][0-9]?)|enc)$", RegexOptions.IgnoreCase);
        if (!match.Success || int.Parse(match.Groups[1].Value) is var number && number > Tiers.Count) return false;
        var tier = Tiers[number - 1];
        return match.Groups[2].Success ? int.Parse(match.Groups[2].Value) <= tier.Songs.Length : tier.Encore is not null;
    }

    /// <summary>
    /// People write "Rock and Roll", "Rock & Roll" and "Rock 'n' Roll", leave out the dots on "Motörhead", and add who covered
    /// a song. Only the letters and numbers count.
    /// </summary>
    private static string Plain(string name)
    {
        // Normalize refuses a text with half a letter or this sign in it, and no title needs a letter that comes in halves.
        var text = string.Concat(name.Where(letter => letter != '\uFFFE' && !char.IsSurrogate(letter))).ToLowerInvariant().Normalize(NormalizationForm.FormD).Replace('\u2018', '\'').Replace('\u2019', '\'').Replace('\u0131', 'i').Replace("'ve ", " ");
        text = Regex.Replace(Regex.Replace(text, @"(?<=\w{3}in)g\b", ""), @"&|(?<=\s)'?n'?(?=\s)", " and ");
        text = Regex.Replace(text, @"\([^()]*\)|\bthe\b|[^\p{L}\p{N}]", "");
        return OtherTitles.GetValueOrDefault(text, text);
    }
}
