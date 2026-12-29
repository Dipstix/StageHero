namespace StageHero.Play;

/// <summary>What the signs over the two highways say.</summary>
public static class DuelWords
{
    private static readonly string[] Frets = { "green", "red", "yellow", "blue", "orange" };

    /// <param name="strikes">One attack, or all broken strings together.</param>
    /// <param name="atPlayer">Then it also says what to do about it.</param>
    /// <param name="isOn">It has hit, and is not only on its way.</param>
    /// <param name="usedName">What it is called in this battle, if that is not its usual name.</param>
    public static string Sign(IReadOnlyList<Strike> strikes, bool atPlayer, bool isOn, string? usedName = null)
    {
        var strike = strikes[0];
        var name = usedName ?? Duel.NameOf(strike.Attack);
        var shortName = name.Split(':')[0]; // what comes after it is what it does
        if (!isOn) return usedName is null || !atPlayer ? $"{shortName} coming" : strike.Attack switch // what will happen, so that they can be ready
        {
            Attack.BrokenString => $"{shortName}: {Frets[strike.Lane]}",
            Attack.WhammyBar => $"{shortName}: get ready to whammy", // a push only counts once it is there
            Attack.LeftyFlip => $"{shortName}: frets will flip",
            Attack.AmpOverload => $"{shortName}: notes will flicker",
            _ => $"{shortName} coming",
        };
        if (!atPlayer) return strikes.Count == 1 ? name : $"{strikes.Count} broken strings";
        return strike.Attack switch
        {
            Attack.BrokenString when strikes.Count == 1 => $"Tap {Frets[strike.Lane]}: {strike.Left} left",
            Attack.BrokenString => $"Tap {string.Join(", ", strikes.OrderBy(each => each.Lane).Select(each => $"{Frets[each.Lane]} {each.Left}"))}",
            Attack.WhammyBar => $"Push whammy: {strike.Left} left",
            _ => name,
        };
    }
}
