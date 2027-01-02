namespace StageHero.Looks;

/// <summary>What the player has chosen, by the ids of the looks. Null, or an id that this version does not know, is the game's own look.</summary>
public sealed record Worn(string? Lane, string? Notes, string? Power, string? Fire = null)
{
    /// <summary>Everything as the game has it.</summary>
    public static readonly Worn Nothing = new(null, null, null);

    public string? this[LookKind kind] => kind switch { LookKind.Lane => Lane, LookKind.Notes => Notes, LookKind.Fire => Fire, _ => Power };

    /// <param name="id">Null for the game's own look.</param>
    public Worn With(LookKind kind, string? id) => kind switch
    {
        LookKind.Lane => this with { Lane = id },
        LookKind.Notes => this with { Notes = id },
        LookKind.Fire => this with { Fire = id },
        _ => this with { Power = id },
    };
}
