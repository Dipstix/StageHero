namespace StageHero.Looks;

/// <summary>All looks of Stage Hero, also those that are still to be made.</summary>
public static class LookCatalogue
{
    public static readonly IReadOnlyList<Look> All = new Look[]
    {
        new("lane.garage", LookKind.Lane, "Garage floor", "Oil stains, old tape and your very first cable.", Price: 100) { IsReady = true },
        new("lane.static", LookKind.Lane, "Dead channel", "What the TV plays when everyone has gone to bed.", Price: 150) { IsReady = true },
        new("lane.bar", LookKind.Lane, "Dive bar boards", "Worn wood that has heard every song there is.", Price: 200) { IsReady = true },
        new("lane.site", LookKind.Lane, "Building site", "Solid concrete. The Foreman checked it twice.", TrophyOf: "foreman") { IsReady = true },
        new("lane.glass", LookKind.Lane, "Stained glass", "The choir's own window, with the lights down low.", TrophyOf: "choirmaster") { IsReady = true },
        new("lane.gold", LookKind.Lane, "Gold record", "It went gold. Goldie would like it back.", TrophyOf: "goldie") { IsReady = true },
        new("power.signal", LookKind.Power, "The Signal", "Your lane pulses with the signal while Stage Power is on.", Price: 300) { IsReady = true },
        new("power.bluefire", LookKind.Power, "Blue static fire", "Stage Power burns blue, with static in the flames.", Price: 400) { IsReady = true },
        new("power.feedback", LookKind.Power, "Feedback", "Your amp howls, and you can see it all along your lane.", Price: 500) { IsReady = true },
        new("notes.vinyl", LookKind.Notes, "Vinyl", "Notes with the grooves of an old record.", Price: 350) { IsReady = true },
        new("notes.picks", LookKind.Notes, "Worn picks", "Scratched and matt, like the pick you never lose.", Price: 250) { IsReady = true },
    };

    /// <summary>What the player can see, buy or win.</summary>
    public static IEnumerable<Look> Ready => All.Where(look => look.IsReady);

    /// <summary>The look to show, or null for the game's own: there is no such look, it is of another kind, or it is still to be made.</summary>
    public static Look? Find(string? id, LookKind kind) => Ready.FirstOrDefault(look => look.Id == id && look.Kind == kind);
}
