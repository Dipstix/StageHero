using RebirthClient;
using RebirthClient.Common.Visuals.Highway;
using RebirthClient.Gameplay;
using RebirthClient.Gameplay.Controllers;
using RebirthCommon.Engine.Guitar;
using StageHero.Songs;
using UnityEngine;
using Object = UnityEngine.Object;

namespace StageHero.Play;

/// <summary>
/// A battle with a boss who plays on a lane of their own, in the song that is being played. This is what all of them have in common:
/// who is on stage, and how the battle ends. The rules are in <see cref="Duel"/> and <see cref="Showdown"/>.
/// </summary>
internal abstract class GuitarBattle
{
    private const double LatestStart = 5;

    private readonly RivalPlayer _boss;
    private DuelSide? _player;
    private DuelSide? _rival;
    private HUDPerformancePanelSwitcher? _scores;
    private GameObject? _hiddenScores;

    protected GuitarBattle(GameplayManager gameplay, RivalPlayer boss, string bossName, Level level)
    {
        Gameplay = gameplay;
        _boss = boss;
        BossName = bossName;
        Level = level;
    }

    public string BossName { get; }

    public abstract DuelResult Result { get; }

    /// <summary>What has just happened, in words.</summary>
    public abstract Call? Call { get; }

    /// <summary>The last attack.</summary>
    public abstract Shot? LastShot { get; }

    /// <summary>When one of them last took the lead, if there is one.</summary>
    public virtual LeadChange? LastLead => null;

    /// <summary>How long the stage is left alone once somebody has won.</summary>
    public virtual (double Win, double Loss) EndSeconds => (BattleEnd.UsualWin, BattleEnd.UsualLoss);

    /// <summary>The stars for a win.</summary>
    public abstract int Stars { get; }

    /// <summary>What the menu after a loss says about it.</summary>
    public virtual string HowItWasLost => $"{BossName} won the battle";

    /// <summary>It is nearly decided, and nobody wants to look at anyone else.</summary>
    public virtual bool IsClimax => false;

    /// <summary>The boss is so far behind that they have nothing to celebrate.</summary>
    public virtual bool IsLostCause => false;

    /// <summary>How long it still goes on, or null if nobody knows.</summary>
    public virtual double? SecondsLeft => null;

    /// <summary>Where the last part of the song begins, in seconds, if the player plays that alone after a win.</summary>
    public virtual double? LastPartAt => null;

    /// <summary>What the player is told as they play the last part of the song alone.</summary>
    public Call? LastPart { get; protected set; }

    /// <summary>Both sides, once both are on stage and as long as the battle is on.</summary>
    public (DuelSide Player, DuelSide Rival)? Sides => !HasStopped && _player is { } player && _rival is { } rival ? (player, rival) : null;

    /// <summary>In the song, in seconds.</summary>
    public double Time => Gameplay.SongTime.ToSeconds();

    /// <summary>The notes that the player hit and missed in the battle, and in what they play alone after it. The game also counts all others as missed.</summary>
    public (int Hit, int Missed) Notes { get; protected set; }

    public bool HasStopped { get; private set; }

    /// <summary>Why there can be no battle any more, or null. A guitar that drops out leaves the stage.</summary>
    public string? WhyNot =>
        Gameplay.IsPracticeMode ? "There are none in practice."
        : _player is null || _rival is null ? Time > LatestStart ? "The two guitarists did not both come on stage." : null
        : !IsOnStage(_player) ? "The player has left the stage."
        : !IsOnStage(_rival) ? "The boss has left the stage."
        : null;

    protected GameplayManager Gameplay { get; }

    protected Level Level { get; }

    /// <summary>The player, also after the battle.</summary>
    protected DuelSide? Player => _player;

    /// <summary>The player goes on after the battle, so their notes still count.</summary>
    protected virtual bool PlaysAlone => HasStopped && Duel.PlaysOn(Result, inLastPart: LastPart is not null);

    /// <summary>The game is about to see which notes are hit.</summary>
    public void BeforeHits(GuitarHitLogic logic) => Sides?.Player.BlockFrets(logic);

    /// <summary>The game is about to draw the notes of a highway.</summary>
    public void BeforeNotes(NoteRenderer renderer)
    {
        _player?.HideNotes(renderer);
        _rival?.HideNotes(renderer);
    }

    public void AfterNotes(NoteRenderer renderer)
    {
        _player?.ShowNotes(renderer);
        _rival?.ShowNotes(renderer);
    }

    public void Update()
    {
        if (PlaysAlone && _player is { } alone && alone.Controller != null) CountAlone(alone);
        if (Gameplay.Paused) _player?.ForgetTilt();
        if (HasStopped || Gameplay.Paused || Time < BossIntro.UsualStart || !FindSides() || Sides is not var (player, rival)) return;

        var time = Time;
        Follow(player, rival, time);
        player.Suffer(time);
        rival.Suffer(time);
        rival.PlayAsBoss(time, lanes => BossMisses(time, lanes));
        HideScores();
    }

    /// <summary>The song has come to its end before the battle has.</summary>
    public abstract void RunOut();

    /// <summary>Nothing is changed about the song any more. The boss stays on stage.</summary>
    public void Stop()
    {
        if (HasStopped) return;
        HasStopped = true;
        if (_player is null || _rival is null) return;
        Notes = _player.Count();
        var goesOn = Result != DuelResult.Won;
        try { _player.Stop(goesOn); }
        finally { _rival.Stop(goesOn); }
        if (goesOn) ShowScores();
        else _player.KeepCrowd(); // the notes that are left are not played, and must not count against them
        Plugin.Logger.LogInfo($"The battle with {BossName} is over: {Result}. {Describe()} The boss left out {_rival.LeftOut} notes.");
    }

    /// <summary>The boss is beaten and has no highway any more, and the player finishes the song alone.</summary>
    public virtual void PlayLastPart(double from) => throw new NotSupportedException();

    /// <summary>The player gives up on stage, with the game's own menu for that.</summary>
    public void FailPlayer()
    {
        if (_player is { } player && player.Controller != null) player.Controller.EngineControl.GetConfig().HealthBar.InstantlyFail(Gameplay.SongTime);
    }

    /// <summary>Lets the rules follow the song, and shows the meters.</summary>
    protected abstract void Follow(DuelSide player, DuelSide rival, double time);

    protected abstract bool BossMisses(double time, int lanes);

    /// <summary>Both have just come on stage.</summary>
    protected abstract (DuelSide Player, DuelSide Rival) Begin(FiveFretController player, FiveFretController rival, bool playerIsLeft);

    protected virtual void CountAlone(DuelSide player) => Notes = player.Count();

    /// <summary>How it went, for the log.</summary>
    protected abstract string Describe();

    /// <summary>The game's stars and score are for both of them together, as if they were a band. It shows them again when it counts its players, so this has to go on.</summary>
    protected void HideScores()
    {
        foreach (var panel in ScorePanels().Where(panel => panel.activeSelf))
        {
            panel.SetActive(false);
            _hiddenScores = panel;
        }
    }

    /// <summary>Unless the game has already done that itself.</summary>
    private void ShowScores()
    {
        if (_hiddenScores != null && !ScorePanels().Any(panel => panel.activeSelf)) _hiddenScores.SetActive(true);
    }

    private IEnumerable<GameObject> ScorePanels() =>
        _scores == null ? Array.Empty<GameObject>() : new[] { _scores._singlePlayerPanel, _scores._multiPlayerPanel }.Where(panel => panel != null);

    private bool IsOnStage(DuelSide side)
    {
        if (side.Controller == null) return false;
        for (var i = 0; i < Gameplay._controllers.Count; i++) if (Gameplay._controllers[i].Pointer == side.Controller.Pointer) return true;
        return false;
    }

    /// <summary>Whether both are on stage. They come at the start of the song, and after that nobody new joins the battle.</summary>
    private bool FindSides()
    {
        if (_player is not null) return true;
        FiveFretController? player = null, rival = null;
        bool? isLeft = null;
        for (var i = 0; i < Gameplay._controllers.Count; i++)
        {
            if (Gameplay._controllers[i].TryCast<FiveFretController>() is not { } controller || controller.Highway == null) continue;
            if (_boss.Is(controller.Player)) rival = controller;
            else player ??= controller;
            isLeft ??= player is not null; // the first seat is on the left, and the player can have another
        }

        if (player is null || rival is null || isLeft is not { } playerIsLeft) return false;
        (_player, _rival) = Begin(player, rival, playerIsLeft); // only once there are both, because until then nothing would be put back
        _scores = Object.FindAnyObjectByType<HUDPerformancePanelSwitcher>();
        Plugin.Logger.LogInfo($"The battle with {BossName} begins. {NotesOf("The player", _player.Notes)} {NotesOf(BossName, _rival.Notes)}");
        return true;

        // If the notes were read wrongly, this is where it shows.
        static string NotesOf(string who, LiveNotes notes) => $"{who} has {notes.Count} notes, first at {notes.TimeOf(0):0.0} s and last at {notes.TimeOf(notes.Count - 1):0.0} s.";
    }
}
