using StageHero.Play;
using StageHero.Songs;

namespace StageHero.Careers;

/// <summary>How the boss of a <see cref="Showdown"/> plays, on their own lane next to the player's.</summary>
/// <param name="Slips">How likely they are to miss a note on Hard. The other difficulties follow from it.</param>
/// <param name="Attacks">What they send, in turns.</param>
/// <param name="Beginner">Their mistakes on Easy and Medium are this many times as many, because the tricks are not equally hard there.</param>
/// <param name="CalmAtEnd">For how many seconds before the last note they do not send any more.</param>
public sealed record Contender(double Slips, IReadOnlyList<BossAttack>? Attacks = null, double CalmAtEnd = 10, double Beginner = 1)
{
    public Contender(double slips, Attack attack, string name) : this(slips, new BossAttack[] { new(attack, name) }) { }

    private static readonly ByLevel PerLevel = new(1.8, 1.45, 1, 0.8);

    private static readonly ByLevel Rattled = new(0.3, 0.25, 0.2, 0.15);

    /// <summary>How many of their mistakes are left if they keep the notes as they are, because their other attacks are weaker.</summary>
    public double SlipsKeepingNotes { get; init; } = 1;

    /// <summary>The same boss, without attacks that change what the player has to play.</summary>
    public Contender KeepingNotes() => this with { Slips = Slips * SlipsKeepingNotes, Attacks = Attacks?.Select(each => Duel.ChangesNotes(each.Attack) ? each.Instead : each).OfType<BossAttack>().ToList() };

    /// <summary>What they call one of their attacks.</summary>
    public string NameOf(Attack attack) => Attacks?.FirstOrDefault(each => each.Attack == attack)?.Name ?? Duel.NameOf(attack);

    public double SlipsOn(Level level) => Slips * PerLevel[level] * (level is Level.Easy or Level.Medium ? Beginner : 1);

    /// <summary>What Stage Power adds to it, apart from the attacks that go with it.</summary>
    public static double RattledOn(Level level) => Rattled[level];
}

/// <summary>An attack of a boss, under a name of their own. After a colon it says what it does.</summary>
public sealed record BossAttack(Attack Attack, string Name)
{
    /// <summary>What they send instead to a player who wants every note as it was written.</summary>
    public BossAttack? Instead { get; init; }
}
