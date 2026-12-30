namespace StageHero.Shop;

using StageHero.Looks; // in here because there is a namespace called Look, which would win over the type

/// <summary>What is in the window of the shop: the selected thing, and if that is a look also what the player wears around it. Null is the usual one.</summary>
public sealed record LookScene(string Selected, string? Lane, string? Notes, string? Power)
{
    /// <summary>Stage Power is only on if that is what the player looks at.</summary>
    public static LookScene For(Look look, Worn worn)
    {
        var shown = (worn with { Power = null }).With(look.Kind, look.Id);
        return new LookScene(look.Id, shown.Lane, shown.Notes, shown.Power);
    }
}
