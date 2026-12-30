using StageHero.Play;

namespace StageHero.Backdrops;

/// <summary>All paintings: one for each kind of page, and one for each scene of the story.</summary>
public static class Gallery
{
    public static readonly Painting LastSignal = new("last-signal", new View(0.485, 0.505, 0.955), new View(0.515, 0.49, 0.93)) { Glow = 0.45f, HasSignal = true };

    public static readonly Painting Backstage = new("backstage", new View(0.49, 0.5, 0.95), new View(0.52, 0.5, 0.93));

    private static readonly Dictionary<string, Painting> Careers = new()
    {
        ["career"] = LastSignal,
        ["guitar-hero-1"] = new("guitar-hero-1", new View(0.485, 0.5, 0.95), new View(0.515, 0.505, 0.935)) { Flicker = 0.75f },
        ["guitar-hero-2"] = new("guitar-hero-2", new View(0.515, 0.5, 0.95), new View(0.485, 0.495, 0.935)),
        ["guitar-hero-3"] = new("guitar-hero-3", new View(0.49, 0.515, 0.95), new View(0.51, 0.485, 0.93)) { Flicker = 0.85f, Haze = 1f },
    };

    /// <summary>For pages. Those of the scenes are in <see cref="SceneDirections"/>.</summary>
    public static IEnumerable<Painting> Pages => Careers.Values.Append(Backstage);

    /// <param name="career">The key of the campaign that is open. Its own painting is only behind its songs, because the other pages are the same for all.</param>
    public static Painting For(ModPage page, string career) => page == ModPage.Campaign && Careers.TryGetValue(career, out var painting) ? painting : Backstage;
}
