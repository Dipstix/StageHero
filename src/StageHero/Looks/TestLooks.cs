using System.Text.Json;
using System.Text.Json.Serialization;

namespace StageHero.Looks;

/// <summary>How the lane gets its light while Stage Power is on.</summary>
public enum PulseBy
{
    /// <summary>With the game's own colour for the lane, or with other pictures if this version of the game does not have that.</summary>
    Auto,

    /// <summary>Only with the game's own colour for the lane.</summary>
    Tint,

    /// <summary>Only with other pictures.</summary>
    Picture,

    /// <summary>In turns, one for each time that Stage Power goes on.</summary>
    Both,
}

/// <summary>Looks to try out, for as long as there is no place in the game to choose them.</summary>
/// <param name="PulseBy">To see if both ways work.</param>
public sealed record TestLooks(string? Lane = null, string? Notes = null, string? Power = null, PulseBy PulseBy = PulseBy.Auto)
{
    /// <summary>The file is not there unless somebody makes it. For example: { "lane": "lane.garage", "power": "power.signal", "pulseBy": "both" }</summary>
    public const string FileName = "looks-test.json";

    private static readonly JsonSerializerOptions Options = new() { PropertyNameCaseInsensitive = true, Converters = { new JsonStringEnumConverter() } };

    [JsonIgnore]
    public Worn Worn => new(Lane, Notes, Power);

    /// <param name="folder">The one with the player's files. It is read again for each song.</param>
    public static TestLooks Read(string folder, Action<string> logError)
    {
        var path = Path.Combine(folder, FileName);
        try { return File.Exists(path) ? JsonSerializer.Deserialize<TestLooks>(File.ReadAllText(path), Options) ?? new TestLooks() : new TestLooks(); }
        catch (Exception error)
        {
            logError($"The looks in '{path}' cannot be read, so the game's own are shown. {error.Message}");
            return new TestLooks();
        }
    }
}
