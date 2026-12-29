namespace StageHero.Characters;

/// <summary>One of the looks of a person. For the game each of them is a character of its own.</summary>
/// <param name="Name">Without the name of the person.</param>
public sealed record Outfit(string Id, string Name);

/// <param name="About">What the game says about them, or an empty text.</param>
/// <param name="Looks">Only those that the player has, so at least one.</param>
public sealed record Person(string Name, string About, IReadOnlyList<Outfit> Looks);

/// <param name="Kind">The same for all colours of one guitar.</param>
public sealed record OwnedGuitar(string Id, string Name, string Kind);

/// <summary>Who and what the player can pick from.</summary>
/// <param name="UsualCharacter">The name of the one that the player has in Stage Tour, in their look.</param>
/// <param name="UsualGuitar">The same for the guitar.</param>
public sealed record Closet(IReadOnlyList<Person> People, IReadOnlyList<OwnedGuitar> Guitars, string UsualCharacter, string UsualGuitar)
{
    /// <summary>The person and the look with this Id, or null if the player does not have it.</summary>
    public (Person Person, Outfit Look)? Find(string? id)
    {
        foreach (var person in People) if (person.Looks.FirstOrDefault(look => look.Id == id) is { } look) return (person, look);
        return null;
    }

    public OwnedGuitar? FindGuitar(string? id) => Guitars.FirstOrDefault(guitar => guitar.Id == id);
}
