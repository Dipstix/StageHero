using StageHero.Achievements;

namespace StageHero.Careers;

/// <summary>What there is to go for in the careers of the Guitar Hero games. Each is only there with the songs for it.</summary>
public static class GhAchievements
{
    private const string Group = "Guitar Hero";

    /// <param name="career">The key of the campaign.</param>
    public static IEnumerable<Achievement> Of(string career) => career switch
    {
        "guitar-hero-1" => new Achievement[] { Complete(career, "Where it began", "Guitar Hero") },
        "guitar-hero-2" => new[] { Complete(career, "Difficult second album", "Guitar Hero II"), Encores(career, "gh2.encores", "One more song", "Guitar Hero II", 8) },
        "guitar-hero-3" => new[]
        {
            Complete(career, "Legend again", "Guitar Hero III"), Encores(career, "gh3.encores", "They won't go home", "Guitar Hero III", 7),
            new("gh3.bosses", Group, "Triple bill", "Win all three guitar battles of Guitar Hero III.", 3, record => record.Beaten(Gh3Story.Tiers.Select(tier => tier.Figure))),
        },
        _ => Array.Empty<Achievement>(),
    };

    private static Achievement Complete(string career, string name, string game) =>
        new($"{career}.any", Group, name, $"Complete the career of {game} on any difficulty.", 1, record => record.Complete(career));

    private static Achievement Encores(string career, string id, string name, string game, int count) =>
        new(id, Group, name, $"Pass all {count} encores of {game}. Any difficulty will do.", count, record => record.EncoresOf(career));
}
