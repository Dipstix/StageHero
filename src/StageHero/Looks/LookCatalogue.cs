namespace StageHero.Looks;

/// <summary>All looks of Stage Hero, also those that are still to be made.</summary>
public static class LookCatalogue
{
    public static readonly IReadOnlyList<Look> All = new Look[]
    {
        new("lane.garage", LookKind.Lane, "Main street", "Your own town in the rain. Every note wakes someone up.", Price: 250) { IsReady = true, Sold = "The whole street knows your name now.", Effects = new[] { "Lanes/Street" } },
        new("lane.bar", LookKind.Lane, "Dive bar", "Every hit lights a bottle. Mind the bell.", Price: 950) { IsReady = true, Sold = "The first round is on the house.", Effects = new[] { "Lanes/Bar" } },
        new("lane.static", LookKind.Lane, "Dead channel", "Nobody watches this channel. Something watches you.", Price: 1700) { IsReady = true, Sold = "It watched you choose.", Effects = new[] { "Lanes/Dead" } },
        new("lane.site", LookKind.Lane, "Building site", "The tower grows with your streak. Don't look down.", TrophyOf: "foreman") { IsReady = true, Effects = new[] { "Lanes/Site" } },
        new("lane.glass", LookKind.Lane, "Stained glass", "Every hit lights a pane. The rose waits for the choir.", TrophyOf: "choirmaster") { IsReady = true, Effects = new[] { "Lanes/Glass" } },
        new("lane.gold", LookKind.Lane, "Goldie's vault", "A gold record for a sun, and a sea of gold below it.", TrophyOf: "goldie") { IsReady = true, Effects = new[] { "Lanes/Gold" } },
        new("lane.deep", LookKind.Lane, "The deep", "Something huge swims under your notes. It likes the song.", Price: 3000) { IsReady = true, Sold = "Keep your feet out of the water.", Effects = new[] { "Lanes/Deep" } },
        new("lane.horizon", LookKind.Lane, "Event horizon", "Every note you hit falls into the black hole.", Price: 5400) { IsReady = true, Sold = "No returns. Nothing comes back out of there.", Effects = new[] { "Lanes/Horizon" } },
        new("power.signal", LookKind.Power, "The Signal", "Your sound runs up to a radio tower, and the tower answers.", Price: 1700) { IsReady = true, Sold = "The tower is listening.", Effects = new[] { "Power/Signal/Lane", "Power/Signal/Tower", "Power/Signal/Walls", "Power/Signal/Gates" } },
        new("power.bluefire", LookKind.Power, "Blue static fire", "Stage Power burns blue, with static in the flames.", Price: 2200) { IsReady = true, Sold = "Keep it away from the curtains.", Effects = new[] { "Power/BlueFire/Lane", "Power/BlueFire/Walls", "Power/BlueFire/Gates", "Power/BlueFire/Sparks" } },
        new("power.feedback", LookKind.Power, "Feedback", "Three stacks of amps rise at the end of your lane, and howl.", Price: 1250) { IsReady = true, Sold = "Your neighbours have been warned.", Effects = new[] { "Power/Feedback/Lane", "Power/Feedback/Stacks", "Power/Feedback/Walls", "Power/Feedback/Gates" } },
        new("notes.vinyl", LookKind.Notes, "Vinyl", "They spin, and every hit jumps on the meter.", Price: 750) { IsReady = true, Sold = "Hold them by the edges, please.", Effects = new[] { "Notes/Vinyl", "Hits/Vinyl" } },
        new("notes.picks", LookKind.Notes, "Worn picks", "Old pearl, worn at the edges. Every hit plucks a string.", Price: 500) { IsReady = true, Sold = "So that is where they all went.", Effects = new[] { "Notes/Picks", "Hits/Picks" } },
        new("notes.storm", LookKind.Notes, "Bottled lightning", "Hit one, and the bottle breaks.", Price: 1700) { IsReady = true, Sold = "Do not shake.", Effects = new[] { "Notes/Storm", "Hits/Storm" } },
        new("fire.arcade", LookKind.Fire, "Coin-op", "Your hands turn into pixels, and coins fly out of them.", Price: 450) { IsReady = true, Sold = "Player one is ready.", Effects = new[] { "Fire/Pixel" } },
        new("fire.ice", LookKind.Fire, "Cold hands", "Frost covers your hands, and needles of ice grow out.", Price: 1000) { IsReady = true, Sold = "You may want gloves for the way home.", Effects = new[] { "Fire/Ice" } },
        new("fire.ghost", LookKind.Fire, "Ghost light", "Your hands turn to mist, and small skulls rise from it.", Price: 1500) { IsReady = true, Sold = "They were here before you.", Effects = new[] { "Fire/Ghost" } },
        new("fire.bird", LookKind.Fire, "Firebird", "Your hand grows burning wings. Each hit makes them beat.", Price: 2300) { IsReady = true, Sold = "Miss a note. It will be back.", Effects = new[] { "Fire/Bird" } },
    };

    /// <summary>The fire that everybody has. It is free, so it is not in the shop.</summary>
    public static readonly Look OwnFire = new("fire.own", LookKind.Fire, "Stage Hero's own fire", "Orange, then red, then blue.") { Effects = new[] { "Fire/Own" } };

    /// <summary>What the player can see, buy or win.</summary>
    public static IEnumerable<Look> Ready => All.Where(look => look.IsReady);

    /// <summary>The look to show, or null for the game's own: there is no such look, it is of another kind, or it is still to be made.</summary>
    public static Look? Find(string? id, LookKind kind) => Ready.FirstOrDefault(look => look.Id == id && look.Kind == kind);
}
