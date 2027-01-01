namespace StageHero.Looks;

/// <summary>What the highways of one song look like. Null is always the game's own look.</summary>
/// <param name="Player">The lane of the player.</param>
/// <param name="Boss">The lane of the boss, if they have one of their own.</param>
/// <param name="Power">What the player's lane does while Stage Power is on.</param>
/// <param name="Notes">The notes of the player. A boss always has the game's own.</param>
/// <param name="Fire">What burns at the player's frets during a long streak. Null is no fire.</param>
public sealed record LanePlan(Look? Player, Look? Boss, Look? Power, Look? Notes, Look? Fire)
{
    public static readonly LanePlan Nothing = new(null, null, null, null, null);

    /// <summary>The game is left alone in this song.</summary>
    public bool IsEmpty => this == Nothing;

    /// <summary>The pictures that are needed for it.</summary>
    public IEnumerable<string> Pictures => new[] { Player, Boss, Notes }.OfType<Look>().Select(look => look.Id).Distinct();

    /// <summary>What the graphics card needs for the player's side of it. A boss has only pictures.</summary>
    public IEnumerable<string> Effects => new[] { Player, Power, Notes, Fire }.OfType<Look>().SelectMany(look => look.Effects);

    /// <param name="boss">Who is on stage against the player, by the name of their files, or null for nobody. Bosses play on the lane that they are the owner of.</param>
    /// <param name="isOnline">The player is in an online room, where everything stays as the game has it.</param>
    /// <param name="burns">The player wants a fire. Without one from the shop it is the one that everybody has.</param>
    public static LanePlan For(Worn worn, string? boss, bool isOnline, bool burns) => isOnline ? Nothing : new(
        LookCatalogue.Find(worn.Lane, LookKind.Lane),
        boss is null ? null : LookCatalogue.Ready.FirstOrDefault(look => look.Kind == LookKind.Lane && look.TrophyOf == boss),
        LookCatalogue.Find(worn.Power, LookKind.Power),
        LookCatalogue.Find(worn.Notes, LookKind.Notes),
        burns ? LookCatalogue.Find(worn.Fire, LookKind.Fire) ?? LookCatalogue.OwnFire : null);
}
