namespace StageHero.Play;

/// <summary>What the game is doing, as far as starting a song is concerned.</summary>
public readonly record struct GameState(bool InMenu, bool Loading, bool DialogOpen, bool Online, int Players, bool OnGuitar);

public static class StartCheck
{
    /// <summary>What the player has to do before the mod can start a song, or null if it can start one now.</summary>
    public static string? FindProblem(GameState game) => game switch
    {
        { InMenu: false } or { Loading: true } => "Go to the main menu first.",
        { DialogOpen: true } => "Answer the game's message first.",
        { Online: true } => "Leave the online party first.",
        { Players: 0 } => "Press green on your guitar to join, then open Stage Hero.",
        { Players: > 1 } => "Stage Hero is for one player. The others need to leave first.",
        { OnGuitar: false } => "Choose lead guitar in the game first.",
        _ => null,
    };
}
