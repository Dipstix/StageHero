namespace StageHero.Looks;

/// <summary>Something of our own that a song can look like. It never changes how a song plays, and has nothing to do with what Stage Tour sells.</summary>
/// <param name="Id">What the player's file knows it by, so this never changes.</param>
/// <param name="About">One line for the player.</param>
/// <param name="Price">In hundreds of dollars, or null if it cannot be bought.</param>
/// <param name="TrophyOf">The boss that the player has to beat for it, by the name of their files (see <see cref="Careers.StageBoss.Id"/>), or null.</param>
/// <remarks>Stage Hero also has a namespace called Look, which would win. So put the using for this one inside your own namespace.</remarks>
public sealed record Look(string Id, LookKind Kind, string Name, string About, int? Price = null, string? TrophyOf = null)
{
    /// <summary>It can be shown. Until then nobody may see it, buy it or win it.</summary>
    public bool IsReady { get; init; }

    /// <summary>What the shop says when the player buys it, or null for a trophy.</summary>
    public string? Sold { get; init; }

    /// <summary>What it is made of on the graphics card (see tools/effects), or nothing for a look that is only a picture.</summary>
    public IReadOnlyList<string> Effects { get; init; } = Array.Empty<string>();
}
