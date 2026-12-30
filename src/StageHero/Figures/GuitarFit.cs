using System.Numerics;

namespace StageHero.Figures;

/// <summary>Moves something a little.</summary>
/// <param name="Place">In metres.</param>
/// <param name="Turn">In degrees around each axis.</param>
public readonly record struct Shift(Vector3 Place, Vector3 Turn);

/// <summary>
/// How a performer holds the guitar of a boss. The game has numbers for each of its own instruments and each size of body: how the
/// instrument hangs, and where the left hand goes on the low and on the high frets. So a guitar of ours says which of those it is most like,
/// and what has to change after that.
/// </summary>
/// <param name="Boss">The name of the files with the guitar in them.</param>
/// <param name="HeldLike">How the name of the game's instrument starts.</param>
/// <param name="Hang">Of the whole instrument.</param>
/// <param name="LowFrets">Of the left hand near the head.</param>
/// <param name="HighFrets">Of the left hand near the body.</param>
public sealed record GuitarFit(string Boss, string HeldLike, Shift Hang = default, Shift LowFrets = default, Shift HighFrets = default)
{
    /// <summary>A guitar with six strings and a short neck.</summary>
    private const string SixStrings = "LPCustom";

    /// <summary>All of them were built around the same neck, so they start out the same. Keith's is not here, because a trophy needs a shape of its own.</summary>
    public static IReadOnlyList<GuitarFit> All { get; } = new GuitarFit[]
    {
        new("lorraine", SixStrings),
        new("kickflip", SixStrings),
        new("foreman", SixStrings),
        new("choirmaster", SixStrings),
        new("goldie", SixStrings),
        new("headliner", SixStrings),
        new("protello", SixStrings),
        new("chopula", SixStrings),
        new("fyre", SixStrings),
    };

    /// <param name="text">The name of a boss. After a space can come the start of the name of another instrument to hold it like, to try that out.</param>
    /// <returns>Null if there is no such guitar.</returns>
    public static GuitarFit? Find(string? text)
    {
        var words = (text ?? "").Split(' ', StringSplitOptions.RemoveEmptyEntries);
        if (words.Length == 0 || All.FirstOrDefault(one => one.Boss.Equals(words[0], StringComparison.OrdinalIgnoreCase)) is not { } fit) return null;
        return words.Length > 1 ? fit with { HeldLike = words[1] } : fit;
    }
}
