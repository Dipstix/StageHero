using StageHero.Play;
using StageHero.Songs;

namespace StageHero.Careers;

/// <summary>How the boss of a <see cref="Showdown"/> plays, on their own lane next to the player's.</summary>
/// <param name="Slips">How likely they are to miss a note.</param>
/// <param name="Attacks">What they send, in turns.</param>
/// <param name="CalmAtEnd">For how many seconds before the last note they do not send any more.</param>
public sealed record Contender(ByLevel Slips, IReadOnlyList<BossAttack>? Attacks = null, double CalmAtEnd = 10)
{
    /// <param name="slips">How likely they are to miss a note on Hard. The other difficulties follow from it.</param>
    /// <param name="beginner">Their mistakes on Easy and Medium are this many times as many, because the tricks are not equally hard there.</param>
    public Contender(double slips, IReadOnlyList<BossAttack>? attacks = null, double calmAtEnd = 10, double beginner = 1)
        : this(new ByLevel(slips * 1.8 * beginner, slips * 1.45 * beginner, slips, slips * 0.8), attacks, calmAtEnd) { }

    public Contender(double slips, Attack attack, string name, double beginner = 1) : this(slips, new BossAttack[] { new(attack, name) }, beginner: beginner) { }

    private static readonly ByLevel Rattled = new(0.3, 0.25, 0.2, 0.15);

    /// <summary>What they call one of their attacks.</summary>
    public string NameOf(Attack attack) => Attacks?.FirstOrDefault(each => each.Attack == attack)?.Name ?? Duel.NameOf(attack);

    /// <summary>What Stage Power adds to it, apart from the attacks that go with it.</summary>
    public static double RattledOn(Level level) => Rattled[level];
}

/// <summary>An attack of a boss, under a name of their own. After a colon it says what it does.</summary>
public sealed record BossAttack(Attack Attack, string Name);
