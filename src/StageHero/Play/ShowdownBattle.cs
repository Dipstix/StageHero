using RebirthClient.Gameplay;
using RebirthClient.Gameplay.Controllers;
using StageHero.Careers;
using StageHero.Songs;

namespace StageHero.Play;

/// <summary>A boss battle of The Last Signal: both play the same part, for the same crowd. The rules are in <see cref="Showdown"/>.</summary>
internal sealed class ShowdownBattle : GuitarBattle
{
    private readonly Boss _boss;
    private readonly Func<BossTurn?> _trick;
    private readonly int _losses;

    /// <param name="trick">What the boss does to the player's notes now.</param>
    /// <param name="losses">How often the player has already lost to them.</param>
    public ShowdownBattle(GameplayManager gameplay, RivalPlayer rival, Boss boss, Level level, Func<BossTurn?> trick, int losses) : base(gameplay, rival, boss.Name, level)
    {
        _boss = boss;
        _trick = trick;
        _losses = losses;
    }

    /// <summary>The rules, once both are on stage.</summary>
    public Showdown? Rules { get; private set; }

    public override LeadChange? LastLead => Rules?.LastLead;

    /// <summary>Whoever has won is worth a look.</summary>
    public override (double Win, double Loss) EndSeconds => (1.8, 2.6);

    public string NameOf(Attack attack) => _boss.Contender!.NameOf(attack);

    public override DuelResult Result => Rules?.Result ?? DuelResult.None;

    public override Call? Call => Rules?.Call;

    public override Shot? LastShot => Rules?.LastShot;

    /// <summary>The whole song is played, so these are the player's own. They are known at the end of it.</summary>
    public override int Stars => PlayerStars;

    public int PlayerStars { get; set; }

    /// <summary>How close it was, because a near miss is a reason to try again.</summary>
    public override string HowItWasLost => Rules?.Crowd switch
    {
        null or <= 0 => $"{BossName} won every last fan",
        >= 0.5 => $"{BossName} wins a tie. You need more than half",
        { } crowd => $"{BossName} won. You had {Math.Floor(100 * crowd):0}% of the crowd",
    };

    public override bool IsClimax => Rules?.RemainingAt(Time) < 20;

    public override double? SecondsLeft => Rules?.RemainingAt(Time);

    public override bool IsLostCause => Rules?.Crowd > 0.7;

    public override void RunOut() => Rules?.RunOut();

    protected override (DuelSide Player, DuelSide Rival) Begin(FiveFretController player, FiveFretController rival, bool playerIsLeft)
    {
        var end = Gameplay._chart.GetNoteEndTime().ToSeconds();
        var notes = Math.Max(1, player.EngineControl.NoteCount);
        var rules = new Showdown(BossName, _boss.Contender!, Level, notes, end, Environment.TickCount, _losses);
        var sides = (new DuelSide(player, rules.Player, Level, isBoss: false, playerIsLeft), new DuelSide(rival, rules.Rival, Level, isBoss: true, !playerIsLeft));
        Gameplay._stems.RemovePlayer(rival.Player); // it is the same guitar in the song, and only the player's mistakes silence it
        sides.Item2.HideScore(); // the boss stands there, and the crowd says how they do
        Rules = rules;
        return sides;
    }

    protected override void Follow(DuelSide player, DuelSide rival, double time)
    {
        var engine = player.Controller.EngineControl;
        var isOver = engine.NoteCount > 0 && engine.NoteIndex >= engine.NoteCount && engine.GetStats().PendingScore == 0;
        var (rules, fires) = (Rules!, player.WantsToFire());
        var sent = rules.Sent;
        var pushed = player.WhammyWasPushed();
        rules.Update(new ShowdownMoment(time, player.Read(), rival.Read(), engine.GetConfig().StarPowerProvider.IsStarPowerActive, _trick(), player.TakeTaps(), isOver, fires, pushed ? 1 : 0));
        if (rules.Sent > sent) player.UsePower();
        player.SpendPower();
        player.TakeOverCrowd();
        rival.TakeOverCrowd();
        rival.EmptyPower(); // the boss has their own use for it
    }

    protected override bool BossMisses(double time, int lanes) => Rules!.BossMisses(time, lanes);

    protected override string Describe() => $"The player had {Rules!.Crowd:0.00} of the crowd.";
}
