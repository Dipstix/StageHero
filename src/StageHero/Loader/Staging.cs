using System.Text.RegularExpressions;

namespace StageHero.Loader;

/// <summary>How the band feels, with the numbers of the game.</summary>
public enum Feeling { Light = 0, Excited = 1, Powerful = 3, Serious = 4, Heavy = 5 }

/// <summary>
/// What happens on stage during an added song. The game's own songs say when the camera cuts, and the game changes what the band
/// does at those moments, so that nobody sees them jump from one move into another. The files of added songs do not have that, so
/// this makes it from the beats and the sections. The same song always gets the same.
/// </summary>
public sealed class Staging
{
    /// <summary>How long the shots are, one after another, in microseconds. The game's own songs have one about every 2.4 seconds.</summary>
    private static readonly long[] Shots = { 2_800_000, 2_000_000, 3_200_000, 1_600_000, 2_400_000, 3_000_000, 1_800_000 };

    /// <summary>A shot can be this much shorter, if that puts the cut on the start of a bar.</summary>
    private const double Shortest = 0.7;

    /// <summary>A shot this close to a new section waits for it, or gives way to it.</summary>
    private const long NearSection = 900_000;

    /// <summary>Of songs without sections.</summary>
    private const long SectionLength = 20_000_000;

    private const int Anyone = 0, Guitarist = 1;

    public Staging(SongChart song) : this(song.Beats, song.Parts, song.End) { }

    /// <param name="end">When the song is over.</param>
    public Staging(IReadOnlyList<(long Time, bool IsBar)> beats, IReadOnlyList<(long Time, string Name)> sections, long end)
    {
        var parts = sections.Where(section => section.Time >= 0 && section.Time < end).OrderBy(section => section.Time).ToList();
        if (parts.Count == 0) for (long time = 0; time < end; time += SectionLength) parts.Add((time, ""));

        Cuts = CutsOf(beats, parts.Select(part => part.Time).ToList(), end);
        for (var i = 0; i < parts.Count; i++)
        {
            var (feeling, light, inFocus) = Of(parts[i].Name.ToLowerInvariant(), i);
            Add(Feelings, parts[i].Time, feeling);
            Add(Lights, parts[i].Time, light);
            Add(InFocus, parts[i].Time, inFocus);
        }
    }

    public IReadOnlyList<long> Cuts { get; }

    public List<(long Time, Feeling Feeling)> Feelings { get; } = new();

    /// <summary>The names of the game's own light shows. None of them flashes.</summary>
    public List<(long Time, string Light)> Lights { get; } = new();

    /// <summary>Who the camera looks for: 1 is the guitarist, and 0 is anyone.</summary>
    public List<(long Time, int Who)> InFocus { get; } = new();

    private static List<long> CutsOf(IReadOnlyList<(long Time, bool IsBar)> beats, IReadOnlyList<long> sections, long end)
    {
        var cuts = new List<long>();
        var next = 0;
        foreach (var (time, isBar) in beats)
        {
            if (time < 0 || time >= end) continue;
            while (next < sections.Count && sections[next] < time - NearSection) next++;
            var toSection = next < sections.Count ? sections[next] - time : long.MaxValue;
            var isSection = Math.Abs(toSection) < 50_000;
            var since = cuts.Count == 0 ? long.MaxValue : time - cuts[^1];
            var length = Shots[cuts.Count % Shots.Length];
            var isDue = since >= length || (isBar && since >= length * Shortest);
            if (isSection ? since < NearSection : !isDue || (toSection > 0 && toSection < NearSection)) continue;
            cuts.Add(time);
        }

        return cuts;
    }

    /// <param name="number">Which part of the song it is. So parts whose name says nothing still differ.</param>
    private static (Feeling, string Light, int InFocus) Of(string name, int number)
    {
        if (Has("solo", "lead", "shred")) return (Feeling.Powerful, number % 2 == 0 ? "harmonious_1" : "harmonious_2", Guitarist);
        if (Has("chorus", "hook")) return (number % 2 == 0 ? Feeling.Excited : Feeling.Heavy, number % 2 == 0 ? "pop_chorus" : "metal_chorus", Anyone);
        if (Has("verse")) return (number % 2 == 0 ? Feeling.Light : Feeling.Serious, number % 2 == 0 ? "pop_verse" : "metal_verse", Anyone);
        if (Has("intro", "start")) return (Feeling.Serious, "neutral_verse", Anyone);
        if (Has("break", "bridge", "quiet", "slow")) return (Feeling.Serious, "cool_blend", Anyone);
        if (Has("outro", "end", "final", "big")) return (Feeling.Excited, "metal_chorus", Anyone);
        return (number % 4) switch
        {
            0 => (Feeling.Light, "pop_verse", Anyone),
            1 => (Feeling.Powerful, "warm_blend", Anyone),
            2 => (Feeling.Heavy, "metal_verse", Guitarist),
            _ => (Feeling.Excited, "pop_chorus", Anyone),
        };

        bool Has(params string[] words) => Staging.Has(name, words);
    }

    /// <summary>The start of a word is enough, as in "verses" or "solo2". But "end" is not in "bend".</summary>
    /// <param name="name">In small letters.</param>
    internal static bool Has(string name, IEnumerable<string> words) => words.Any(word => Regex.IsMatch(name, $@"(?<![a-z]){word}"));

    /// <summary>Only what changes.</summary>
    private static void Add<T>(List<(long, T Value)> list, long time, T value)
    {
        if (list.Count == 0 || !Equals(list[^1].Value, value)) list.Add((time, value));
    }
}
