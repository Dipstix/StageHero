namespace StageHero.Play;

/// <summary>The cheats of old, for the songs of a career. The harder ones and the ones for the eye leave a song as it is, so it counts.</summary>
/// <param name="Hyperspeed">How much faster the notes come, from 0 to <see cref="Fastest"/>. They stay in time with the song.</param>
/// <param name="IsPrecise">Notes have to be hit twice as exactly.</param>
/// <param name="IsEasy">Notes can be hit earlier and later. With this a song does not count.</param>
/// <param name="HidesNotes">There is only the stage to see, so the song has to be played from memory.</param>
/// <param name="HidesGuitar">The player's performer plays on nothing.</param>
public sealed record Cheats(int Hyperspeed = 0, bool IsPrecise = false, bool IsEasy = false, bool HidesNotes = false, bool HidesGuitar = false)
{
    public const int Fastest = 5;

    public static readonly Cheats None = new();

    /// <summary>By how much the usual speed of the notes goes up. The fastest is twice as fast.</summary>
    public double Speed => 1 + 0.2 * Math.Clamp(Hyperspeed, 0, Fastest);

    /// <summary>How long a note can be hit, next to what is usual.</summary>
    public double HitWindow => IsPrecise ? 0.5 : IsEasy ? 1.5 : 1;

    /// <summary>It makes the song easier, so that it cannot count.</summary>
    public bool HelpsPlayer => HitWindow > 1;

    /// <summary>What the player should know before they play, or null.</summary>
    /// <param name="noFail">Stage Tour's own No Fail is on.</param>
    public static string? Warning(bool noFail, Cheats cheats) => (noFail, cheats.HelpsPlayer) switch
    {
        (true, true) => "No Fail and Easy Expert are on, so your songs do not count. Turn them off in Options, under Cheats.",
        (false, true) => "Easy Expert is on, so your songs do not count. You can turn it off in Options, under Cheats.",
        (true, false) => "No Fail is on in Stage Tour, so no song stops, but one where the crowd gives up does not count. You can turn it off in Options, under Cheats.",
        _ => null,
    };
}

/// <summary>
/// The game's fail menu comes in the middle of playing, and has a No Fail switch two strums down. That stays on for all songs, so a
/// player who is still strumming must not turn it on without seeing it.
/// </summary>
public static class StrayPress
{
    public const float Seconds = 1.5f;

    /// <param name="shownFor">For how many seconds the menu has been up.</param>
    public static bool IsOne(float shownFor) => shownFor is >= 0 and < Seconds;
}
