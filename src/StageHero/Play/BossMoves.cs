namespace StageHero.Play;

/// <summary>One of the game's own animations for guitarists.</summary>
/// <param name="From">Where the good part begins, as a part of its length.</param>
/// <param name="Strums">Whether they go on playing during it.</param>
internal sealed record Move(string Name, float From, bool Strums = true);

/// <summary>What a boss does at each moment, and how they are shown. The moves take turns, so that a battle does not repeat itself too soon.</summary>
internal sealed class BossMoves
{
    /// <summary>From below, with room on the left for who they are.</summary>
    private static readonly BossShot Introduced = new(3.1f, 0.5f, -0.05f, Room: 0.8f, Closer: 0.05f);
    private static readonly BossShot Warned = new(2.7f, 0.9f, 0.12f, Room: 0.7f, Closer: 0.05f);
    private static readonly BossShot Struck = new(3.4f, -0.4f, -0.1f);
    private static readonly BossShot Hurt = new(3.6f, 0.5f, 0.25f);
    private static readonly BossShot AtEnd = new(3.6f, 0.3f, 0f, Closer: 0.015f); // the results can be open for a long time

    public static readonly Move Kneel = new("Fail_Outro_Generic_02", Defeat.From, Strums: false);

    private static readonly Move[] Taunts = { new("PointCrowd_01_002", 0.22f, Strums: false), new("Horns_01", 0.18f, Strums: false), new("Horns_02", 0.17f, Strums: false), new("DropToKnees_01", 0.065f) };
    private static readonly Move[] Attacks = { new("HighKick_01", 0.10f), new("Jump_02", 0.27f), new("Kick_01", 0.11f), new("Jump_01", 0.10f), new("LeanBack_03", 0.06f) };
    private static readonly Move[] Staggers = { new("Fail_Outro_Generic_01", 0.46f, Strums: false), new("Fail_Outro_Generic_01", 0.14f, Strums: false) }; // hands to the head, and bent double. Knees are for the end

    private static readonly Move Dared = new("Point_01", 0.17f, Strums: false);

    private int _entered;
    private int _showedOff = 2; // not the one from the introduction
    private int _attacked;
    private int _suffered;

    public void Reset() => _attacked = _suffered = 0;

    /// <returns>No move means what the game does at the end of a song. No length means that it stays until the song is left.</returns>
    public (BossShot Shot, Move? Move, double? Seconds) For(BossAct act) => act switch
    {
        BossAct.Enter => (Introduced, Next(Taunts, ref _entered), BossIntro.Seconds - BossIntro.NameAt),
        BossAct.Threaten => (Warned, Next(Attacks, ref _attacked), BossIntro.Seconds - BossIntro.RuleAt),
        BossAct.Dare => (Introduced, Dared, BossIntro.Seconds - BossIntro.DareAt),
        BossAct.Attack => (Struck, Next(Attacks, ref _attacked), 2.4),
        BossAct.ShowOff => (Struck, Next(Taunts, ref _showedOff), 2.4), // never a kick, because that means trouble
        BossAct.Suffer => (Hurt, Next(Staggers, ref _suffered), 3.4),
        BossAct.Win => (AtEnd, null, 3.8), // the player can choose to play on after losing
        _ => (AtEnd, Kneel, null), // at once, because what the game does at the end starts slowly
    };

    private static Move Next(IReadOnlyList<Move> moves, ref int turn) => moves[turn++ % moves.Count];
}
