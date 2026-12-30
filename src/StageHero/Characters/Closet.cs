using StageHero.Careers;

namespace StageHero.Characters;

/// <summary>One of the outfits of a person. For the game each of them is a character of its own.</summary>
/// <param name="Name">Without the name of the person.</param>
/// <param name="About">What the game says about the person in this outfit, or an empty text.</param>
public sealed record Outfit(string Id, string Name, string About);

/// <param name="Outfits">Only those that the player has, so at least one.</param>
public sealed record Person(string Name, IReadOnlyList<Outfit> Outfits);

/// <param name="Kind">The same for all colours of one guitar.</param>
public sealed record OwnedGuitar(string Id, string Name, string Kind);

/// <summary>Who and what the player can pick from.</summary>
/// <param name="UsualCharacter">The name of the one that the player has in Stage Tour, in their outfit.</param>
/// <param name="UsualGuitar">The same for the guitar.</param>
public sealed record Closet(IReadOnlyList<Person> People, IReadOnlyList<OwnedGuitar> Guitars, string UsualCharacter, string UsualGuitar)
{
    /// <summary>The bosses of all careers, also those that the player has not beaten yet.</summary>
    public IReadOnlyList<StageBoss> Bosses { get; init; } = Array.Empty<StageBoss>();

    /// <summary>The person with the outfit that has this Id, and its place among their outfits. Null if the player does not have it.</summary>
    public (Person Person, int Place)? Find(string? id)
    {
        foreach (var person in People)
            for (var i = 0; i < person.Outfits.Count; i++) if (person.Outfits[i].Id == id) return (person, i);
        return null;
    }

    /// <summary>Null if the player has not beaten them.</summary>
    public StageBoss? FindBoss(string? id) => Bosses.FirstOrDefault(boss => boss.Id == id && boss.IsBeaten);

    public OwnedGuitar? FindGuitar(string? id) => Guitars.FirstOrDefault(guitar => guitar.Id == id);
}
