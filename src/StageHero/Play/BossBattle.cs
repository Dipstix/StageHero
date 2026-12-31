using RebirthClient.Common.Players;
using RebirthClient.Common.Visuals.Highway;
using RebirthClient.Gameplay;
using RebirthClient.Gameplay.Controllers;
using RebirthCommon.Engine;
using RebirthCommon.Engine.Stats;
using StageHero.Careers;
using StageHero.Songs;

namespace StageHero.Play;

/// <summary>Lets a boss loose on the song that is being played. The rules are in <see cref="BossFight"/>.</summary>
internal sealed class BossBattle
{
    private const double FasterNotes = 1.35;
    private const double FastestNotes = 24; // for players who have made them fast themselves; the game's own setting gives 15

    private const double LightSeconds = 0.3; // until it is light again after the battle

    private readonly GameplayManager _gameplay;
    private readonly Func<PlayerController?> _player;
    private readonly Func<PlayerController?> _rival;
    private readonly List<(Highway Highway, double Speed)> _sped = new();
    private readonly BossFight _fight;
    private (int Hit, int HitInPower, int Miss, int StrayStrum)? _crowd;
    private bool _rivalIsSped;
    private double _crowdLoss;
    private double? _decidedAt;

    /// <param name="player">What the player plays, and not the boss.</param>
    /// <param name="rival">What the boss plays, or null if they do not.</param>
    public BossBattle(GameplayManager gameplay, Boss boss, Level level, Func<PlayerController?> player, Func<PlayerController?> rival, bool isKnown)
    {
        _gameplay = gameplay;
        _player = player;
        _rival = rival;
        Boss = boss;
        _fight = new BossFight(boss, gameplay._chart.GetNoteEndTime().ToSeconds(), isKnown, level);
    }

    public Boss Boss { get; }

    /// <summary>What the boss does now, or null if there is no battle at the moment.</summary>
    public BossTurn? Turn { get; private set; }

    public Highway? Highway { get; private set; }

    public bool PlayerHasFailed { get; private set; }

    /// <summary>Changes the notes of the next song that is set up. The game reads this from the player's profile.</summary>
    /// <returns>Gives the profile back what it had, or null if this boss leaves the notes alone.</returns>
    public static Action? ChangeNotes(Profile profile, Boss boss)
    {
        var notes = NotesFor(boss);
        if (notes == NoteModifier.None) return null;

        var before = profile._modifiers;
        profile._modifiers = NoteModifierSets.ResolveConflicts(before | notes, preferred: notes);
        return () => profile._modifiers = before;
    }

    /// <summary>The song was played with the boss's notes. Someone who joins in halfway has their own.</summary>
    public static bool HadNotes(PlayerResultStats player, Boss boss) => (player.Modifiers & NotesFor(boss)) == NotesFor(boss);

    /// <param name="crowdIsShared">The boss plays too, and the rules of that battle move the crowd.</param>
    /// <param name="isDecided">Somebody has won, and both can be seen again.</param>
    /// <param name="hasAttack">The player has an attack that Stage Power would send.</param>
    /// <param name="isUnderAttack">The boss has sent them something.</param>
    public void Update(bool crowdIsShared, bool isDecided = false, bool hasAttack = false, bool isUnderAttack = false)
    {
        // A guitar that drops out takes its player away until it is back.
        var player = _player();
        if (player?.EngineControl is not { } engine)
        {
            Turn = null;
            return;
        }

        if (Highway == null)
        {
            Highway = player.TryCast<FiveFretController>()?.Highway;
            SpeedUp(Highway);
        }

        // Both lanes look the same, so the boss's notes come in as fast.
        if (!_rivalIsSped && _rival()?.TryCast<FiveFretController>()?.Highway is { } other && other != null)
        {
            _rivalIsSped = true;
            SpeedUp(other);
        }

        var stats = engine.GetStats();
        var config = engine.GetConfig();
        var (health, power) = (config.HealthBar, config.StarPowerProvider);
        Turn = _fight.Update(_gameplay.SongTime.ToSeconds(), new Playing(
            stats.NotesHit + stats.NotesMissed, engine.NoteCount - engine.NoteIndex, stats.CurrentStreak, power.CanActivate || hasAttack, power.IsStarPowerActive, isUnderAttack));

        var time = _gameplay.SongTime.ToSeconds();
        _decidedAt = isDecided ? _decidedAt ?? time : null;
        if (time - _decidedAt is { } since) Turn = Turn with { Darkness = Turn.Darkness * Math.Clamp(1 - since / LightSeconds, 0, 1), Alert = null };

        PlayerHasFailed = health.HasFailed;

        if (!crowdIsShared) MoveCrowd(health, Turn);
        if (Turn.PowerLoss > 0 && !power.IsStarPowerActive)
        {
            var before = power.TickAmount;
            power.TickAmount = (long)(before * (1 - Turn.PowerLoss));
            power.CheckForUnavailable(before, wasActive: false); // or it still looks ready to use
        }
    }

    private void SpeedUp(Highway? highway)
    {
        if (highway == null || Boss.Gimmick.Trick is not (Trick.FastTaps or Trick.FastNotes)) return;
        _sped.Add((highway, highway._trackSpeedMultiplier));
        highway._trackSpeedMultiplier *= Math.Clamp(FastestNotes / highway.EffectiveTrackSpeed, 1, FasterNotes);
    }

    /// <summary>What the trick does with the game's own crowd meter.</summary>
    private void MoveCrowd(HealthBar health, BossTurn turn)
    {
        // These are for the next note. Hits during Stage Power never count for less, because it is there to help.
        _crowd ??= (health.HealthOnNoteHit, health.HealthOnNoteHitSp, health.HealthOnNoteMiss, health.HealthOnOverhit);
        health.HealthOnNoteHitSp = (int)(_crowd.Value.HitInPower * Math.Max(1, turn.CrowdPerHit));
        health.HealthOnNoteHit = (int)(_crowd.Value.Hit * turn.CrowdPerHit);
        health.HealthOnOverhit = (int)(_crowd.Value.StrayStrum * turn.CrowdPerSlip);
        health.HealthOnNoteMiss = (int)(_crowd.Value.Miss * turn.CrowdPerSlip);

        _crowdLoss += turn.CrowdLoss * health.MaxTicks;
        var loss = (long)_crowdLoss;
        _crowdLoss -= loss;
        if (loss > 0 && health.TickAmount - loss > health.MaxTicks / 10) health.TickAmount -= loss; // only the player's own mistakes can end the song
    }

    /// <summary>The boss leaves the player alone from now on.</summary>
    public void Stop()
    {
        Turn = null;
        foreach (var (highway, speed) in _sped) if (highway != null) highway._trackSpeedMultiplier = speed;
        _sped.Clear();
        if (_crowd is not { } crowd || _gameplay == null || _player()?.EngineControl is not { } engine) return;

        var health = engine.GetConfig().HealthBar;
        (health.HealthOnNoteHit, health.HealthOnNoteHitSp, health.HealthOnNoteMiss, health.HealthOnOverhit) = crowd;
    }

    private static NoteModifier NotesFor(Boss boss) => boss.Gimmick.Trick switch
    {
        Trick.FastTaps => NoteModifier.AllTaps,
        Trick.AllStrums => NoteModifier.AllStrums,
        Trick.ExtraNotes => NoteModifier.DoubleNotes,
        _ => NoteModifier.None,
    };
}
