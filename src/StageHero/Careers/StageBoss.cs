namespace StageHero.Careers;

/// <summary>A boss that the player can be on stage, once they have beaten them.</summary>
/// <param name="Id">The name of the files with what they look like.</param>
/// <param name="About">Who they are, as the campaign page says it.</param>
/// <param name="Career">The name of the one that they are in.</param>
/// <param name="IsBeaten">On any difficulty. Going past them does not count.</param>
public sealed record StageBoss(string Id, string Name, string About, string Career, bool IsBeaten);
