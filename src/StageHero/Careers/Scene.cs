namespace StageHero.Careers;

/// <summary>How the band is doing.</summary>
/// <param name="Static">What the signal in the amp is up to.</param>
/// <param name="Strength">How strong that signal is, from 0 to 1.</param>
public sealed record BandLife(long Fans, string Wheels, string Cash, string Static, float Strength);

/// <summary>A page of the story, between two stages.</summary>
/// <param name="Place">Where the band is now.</param>
/// <param name="Lines">What happened. They come one after another.</param>
/// <param name="Gossip">What people say about the next boss, or the very last line of the story.</param>
public sealed record Scene(string Title, string Place, IReadOnlyList<string> Lines, BandLife Band, string Gossip);

/// <summary>A scene with what is around it.</summary>
/// <param name="Before">How the band was doing one scene earlier.</param>
/// <param name="Next">The stage that comes now, or null at the end of the story.</param>
/// <param name="Cleared">How many stages the band has behind it, of all <paramref name="Stages"/>.</param>
public sealed record ScenePage(Scene Scene, BandLife? Before, Stage? Next, int Cleared, int Stages);
