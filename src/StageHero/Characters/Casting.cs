namespace StageHero.Characters;

/// <summary>What happens to someone who is about to come on stage.</summary>
public enum Role
{
    AsAlways,

    /// <summary>The player, who is now the character that they picked.</summary>
    Picked,

    /// <summary>Someone who is on stage already, so another one has to come.</summary>
    StandIn,
}

/// <summary>Gives everyone who comes on stage in a song their role, so that the character of the player is there and nobody is there twice.</summary>
public sealed class Casting
{
    private readonly HashSet<string> _onStage = new();
    private IntPtr _player;

    /// <summary>A song is about to be set up.</summary>
    /// <param name="player">The profile of the player.</param>
    public void Begin(IntPtr player)
    {
        _player = player;
        _onStage.Clear();
    }

    /// <param name="profile">That of whoever is coming, or null if it is someone the game has made up.</param>
    public bool IsPlayer(IntPtr? profile) => profile == _player;

    /// <param name="profile">As in <see cref="IsPlayer"/>.</param>
    /// <param name="person">Who that would be. The same person in another outfit is still the same person.</param>
    /// <param name="picked">The person that the player picked.</param>
    public Role RoleOf(IntPtr? profile, string person, string picked)
    {
        if (IsPlayer(profile)) return Role.Picked;
        return person != picked && _onStage.Add(person) ? Role.AsAlways : Role.StandIn;
    }

    /// <summary>Who comes in place of someone who is on stage already: the player's usual character if they are free, or else anyone.</summary>
    /// <param name="people">Everyone there is, with the usual character first.</param>
    /// <param name="chance">From 0 to 1.</param>
    /// <returns>Their place in the list, or null if nobody is free.</returns>
    public int? StandIn(IReadOnlyList<string> people, string picked, double chance)
    {
        var free = Enumerable.Range(0, people.Count).Where(i => people[i] != picked && !_onStage.Contains(people[i])).ToList();
        if (free.Count == 0) return null;
        var place = free[0] == 0 ? 0 : free[Math.Min(free.Count - 1, (int)(chance * free.Count))];
        _onStage.Add(people[place]);
        return place;
    }
}
