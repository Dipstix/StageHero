namespace StageHero.Characters;

/// <summary>Who the player wants to see on stage in a campaign.</summary>
/// <param name="Character">The game's Id for a person in one of their outfits, or null for the same as in Stage Tour.</param>
/// <param name="Guitar">The game's Id for a guitar, or null for the same as in Stage Tour. It only counts together with a character.</param>
public sealed record Pick(string? Character, string? Guitar);

/// <summary>Who plays in a song.</summary>
/// <param name="Campaign">The name of the campaign that the song belongs to.</param>
public sealed record Cast(string Campaign, Pick Pick);
