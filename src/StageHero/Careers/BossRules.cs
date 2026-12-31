using StageHero.Play;

namespace StageHero.Careers;

/// <summary>What the player lets the bosses do to them. What they do to a boss is not changed by it.</summary>
/// <param name="KeepsNotes">The bosses may not change what the player has to play.</param>
/// <param name="Off">The attacks that no boss may send.</param>
public sealed record BossRules(bool KeepsNotes, IReadOnlySet<Attack> Off)
{
    private static readonly Attack[] Spare = { Attack.BrokenString, Attack.AmpOverload, Attack.WhammyBar, Attack.LeftyFlip };

    /// <summary>The same for the same rules, because two sets are never equal.</summary>
    public string Key => $"{KeepsNotes} {string.Join(" ", Off.OrderBy(attack => attack))}";

    public bool Allows(Attack attack) => !Off.Contains(attack) && !(KeepsNotes && Duel.ChangesNotes(attack));

    public Campaign For(Campaign campaign) => KeepsNotes || Off.Count > 0 ? campaign with { Stages = campaign.Stages.Select(For).ToList() } : campaign;

    private StageStory For(StageStory stage)
    {
        if (KeepsNotes) stage = stage.KeepingNotes();
        if (Off.Count == 0) return stage;
        return stage with { Contender = stage.Contender is { } contender ? For(contender) : null, Rival = stage.Rival is { } rival ? rival with { Off = Off } : null };
    }

    /// <summary>A boss who has nothing left sends one of the others, so that there still is a battle.</summary>
    private Contender For(Contender contender)
    {
        if (contender.Attacks is not { Count: > 0 } all) return contender;
        var left = all.Where(each => Allows(each.Attack)).ToList();
        if (left.Count == 0) left.AddRange(Spare.Where(Allows).Take(1).Select(attack => new BossAttack(attack, Duel.NameOf(attack))));
        return contender with { Attacks = left };
    }
}
