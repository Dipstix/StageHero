using StageHero.Play;
using StageHero.Songs;

namespace StageHero.Careers;

/// <summary>A number that depends on the difficulty.</summary>
public readonly record struct ByLevel(double Easy, double Medium, double Hard, double Expert)
{
    public double this[Level level] => level switch { Level.Easy => Easy, Level.Medium => Medium, Level.Hard => Hard, _ => Expert };
}

/// <summary>A boss who plays the other half of the song, against the player.</summary>
/// <param name="Attacks">What both sides can win in this battle.</param>
/// <param name="DrainAt">When the player gets Death Drain, in seconds of the song. Until then the boss has to be out.</param>
/// <param name="Slips">How likely they are to get a fret of a note wrong under an attack that runs out by itself.</param>
/// <param name="SlipsOnBrokenString">The same while they have a broken string.</param>
/// <param name="PushSeconds">How long they take for each push of the whammy bar.</param>
/// <param name="TapSeconds">How long they take for each tap on a broken string.</param>
/// <param name="Gain">What a hit adds to their rock meter, which goes from 0 to 1.</param>
/// <param name="Loss">What a miss takes from it.</param>
/// <param name="CanBeSkipped">After enough lost battles the player may go on without beating them.</param>
/// <param name="LastPartAt">Where the last part of the song begins, in seconds, if the player plays that alone after beating them.</param>
public sealed record Rival(
    string Name, IReadOnlyList<Attack> Attacks, double DrainAt, ByLevel Slips, ByLevel SlipsOnBrokenString,
    ByLevel PushSeconds, ByLevel TapSeconds, ByLevel Gain, ByLevel Loss, bool CanBeSkipped = false, double? LastPartAt = null)
{
    /// <summary>The boss does not win attacks that change what the player has to play. The player still can.</summary>
    public bool KeepsNotes { get; init; }

    /// <summary>The attacks that the boss does not win, because the player does not want them. The player still can.</summary>
    public IReadOnlySet<Attack> Off { get; init; } = new HashSet<Attack>();

    /// <summary>The boss may do this to the player.</summary>
    public bool Sends(Attack attack) => !Off.Contains(attack) && !(KeepsNotes && Duel.ChangesNotes(attack));
}
