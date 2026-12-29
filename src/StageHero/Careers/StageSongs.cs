namespace StageHero.Careers;

using System.Text.Json.Serialization;
using StageHero.Songs; // in here because the game has a namespace called Song, which would win over ours

/// <summary>
/// The Ids of one stage's songs. They are saved with the player's progress, so a game update that adds or re-rates songs
/// cannot move the others to another stage.
/// </summary>
/// <param name="Encore">The song after the boss, or null if the campaign has none.</param>
public sealed record StageSongs(
    IReadOnlyList<string> Songs, string? Boss, IReadOnlyList<string> Secrets,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? Encore = null)
{
    private const int MostSongs = 12;

    /// <summary>
    /// Divides songs evenly over the stages. The hardest song of each stage goes to its boss, and what is left after
    /// twelve others is secret.
    /// </summary>
    /// <param name="easiestFirst">The songs, already in order.</param>
    public static IReadOnlyList<StageSongs> Divide(IReadOnlyList<Song> easiestFirst, int stages) => Enumerable.Range(0, stages).Select(stage =>
    {
        var ids = easiestFirst.Take(End(stage)).Skip(End(stage - 1)).Select(song => song.Id).ToList();
        var others = ids.SkipLast(1).ToList();
        return new StageSongs(others.Take(MostSongs).ToList(), ids.LastOrDefault(), others.Skip(MostSongs).ToList());

        int End(int number) => (int)Math.Round((number + 1) * easiestFirst.Count / (double)stages, MidpointRounding.AwayFromZero);
    }).ToList();

    /// <summary>All of them in the order of the career.</summary>
    [JsonIgnore]
    public IEnumerable<string> All => Songs.Append(Boss).Append(Encore).OfType<string>().Concat(Secrets);

    /// <summary>The one that opens the next stage.</summary>
    [JsonIgnore]
    public string? Last => Encore ?? Boss;

    public bool Has(string id) => All.Contains(id);
}
