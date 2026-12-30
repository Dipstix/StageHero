using RebirthClient.Gameplay;
using RebirthClient.Gameplay.Controllers;
using RebirthCommon.Parsing;
using StageHero.Careers;
using StageHero.Songs;

namespace StageHero.Play;

/// <summary>A guitar battle as in Guitar Hero III. The rules are in <see cref="Duel"/>.</summary>
internal sealed class DuelBattle : GuitarBattle
{
    private int _leftOut;

    public DuelBattle(GameplayManager gameplay, RivalPlayer boss, Rival rival, Level level) : base(gameplay, boss, rival.Name, level)
    {
        LastPartAt = rival.LastPartAt;
        Duel = new Duel(rival, level, Environment.TickCount);
    }

    public Duel Duel { get; }

    public override DuelResult Result => Duel.Result;

    public override Call? Call => Duel.Call;

    public override Shot? LastShot => Duel.LastShot;

    public override int Stars => Duel.Stars;

    public override double? LastPartAt { get; }

    /// <summary>Seconds until Death Drain comes.</summary>
    public double Remaining => Duel.RemainingAt(Time);

    public override double? SecondsLeft => Remaining;

    public override void RunOut() => Duel.RunOut();

    /// <summary>They cannot lose any more. The game sees the notes in between as missed, so the stars are those of the battle.</summary>
    public override void PlayLastPart(double from)
    {
        if (Player is not { } player) return;
        var target = Math.Max(from, Time);
        Gameplay._songPlayer.SetRelativeInputTime(Microseconds.FromSeconds(target));
        Gameplay._songPlayer.SetAudioPosition(target);
        _leftOut = Math.Max(0, player.Notes.FirstFrom(target) - player.NextNote);
        LastPart = new Call("Now finish the song!", true, target, Detail: "The last part is all yours. You cannot fail any more.");
        HideScores();
    }

    protected override (DuelSide Player, DuelSide Rival) Begin(FiveFretController player, FiveFretController rival, bool playerIsLeft)
    {
        var sides = (new DuelSide(player, Duel.Player, Level, isBoss: false, playerIsLeft), new DuelSide(rival, Duel.Rival, Level, isBoss: true, !playerIsLeft));
        sides.Item1.HideScore();
        sides.Item2.HideScore();
        return sides;
    }

    protected override void Follow(DuelSide player, DuelSide rival, double time)
    {
        var fires = player.WantsToFire();
        var pushed = player.WhammyWasPushed();
        Duel.Update(new DuelMoment(time, player.Read(), rival.Read(), player.Lead, fires, player.TakeTaps(), pushed ? 1 : 0));
        foreach (var side in new[] { player, rival })
        {
            side.TakeOverCrowd();
            side.EmptyPower();
        }
    }

    protected override bool BossMisses(double time, int lanes) => Duel.BossMisses(time, lanes);

    protected override void CountAlone(DuelSide player)
    {
        if (LastPart is not null) HideScores(); // the game's stars count all the notes in between as missed
        var (hit, missed) = player.Count();
        Notes = (hit, Math.Max(Notes.Missed, missed - _leftOut));
    }

    protected override string Describe() => $"Rock meters {Duel.Player.Health:0.00} and {Duel.Rival.Health:0.00}.";
}
