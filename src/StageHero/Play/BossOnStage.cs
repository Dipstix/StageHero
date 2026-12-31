using System.Runtime.CompilerServices;
using HarmonyLib;
using RebirthClient;
using RebirthClient.Common.Cosmetics.Templates;
using RebirthClient.Common.Players;
using RebirthClient.Venues.Common;
using RebirthCommon.Info;
using RebirthCommon.Parsing;
using StageHero.Figures;
using UnityEngine;

namespace StageHero.Play;

/// <summary>Puts the boss of a song in the band, shows them often, and lets them act on what happens in the battle.</summary>
/// <remarks>
/// This is only for the eye. So nothing else in the mod uses the parts of the game that this does, and when a game update
/// changes those, there are no figures but everything else works.
/// </remarks>
internal sealed class BossOnStage : IBossOnStage
{
    private const float BlendSeconds = 0.45f;

    private static BossOnStage? _stage;
    private readonly SongPlayer _player;
    private readonly Spotlight _spotlight = new();
    private readonly BossCamera _camera;
    private readonly BossMoves _moves = new();
    private BossFigure? _figure;
    private Performer? _boss;
    private double? _restsAt;
    private double? _beatenAt;
    private bool _isActing;
    private bool _hasEnded;

    private BossOnStage(SongPlayer player)
    {
        _player = player;
        _camera = new BossCamera(part => _figure?.Brought(part) == true);
    }

    /// <summary>Throws if the game no longer has what this needs.</summary>
    public static void Apply(SongPlayer player)
    {
        foreach (var type in new[] { typeof(BossOnStage), typeof(BossCamera), typeof(ClearView), typeof(Performer) })
        foreach (var method in AccessTools.GetDeclaredMethods(type)) RuntimeHelpers.PrepareMethod(method.MethodHandle); // what the hooks call has to fit the game too

        Hooking.HookAll($"{Plugin.Id}.figures", typeof(BossOnStage), hook =>
        {
            hook(typeof(GuitaristPerformerTemplate), "OnInitialized", null, nameof(AfterPerformer));
            hook(typeof(GuitaristPerformerTemplate), "PlayOutroAnimation", nameof(BeforeEnd), null);
            hook(typeof(VenueCameraManager), "ActivateRandomCamera", nameof(BeforeCamera), null);
            hook(typeof(ChartGuitaristAnimationController), "OnCameraCut", nameof(MayChangeMove), null);
        });
        _stage = new BossOnStage(player);
        player.Stage = _stage;

        try { HookShots(); }
        catch (Exception error) { Plugin.Logger.LogWarning($"In a boss battle the camera can show the other guitarist in place of the boss. {error.Message}"); }
    }

    /// <summary>On its own, so that a part of the game that it needs is only looked for in here.</summary>
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static void HookShots() => BossShots.Apply(() => _stage?._spotlight.Figure, () => _stage is { _boss: { IsThere: true } boss, _player.Guitars.Battle: { Result: DuelResult.None } } ? boss.Template : null);

    public void Want(string? figure)
    {
        _camera.Hide();
        _spotlight.Begin(figure, _player.Profile?.Pointer ?? IntPtr.Zero);
        (_boss, _restsAt, _isActing, _beatenAt) = (null, null, false, null);
        _moves.Reset();
        if (figure is not null) return;
        try { ClearFigure(); }
        catch (Exception error) { Plugin.Logger.LogError($"The boss of the last song could not be cleared away. {error}"); }
    }

    public void Act(BossAct act, double now)
    {
        if (_boss is not { IsThere: true } boss) return;
        Try(() =>
        {
            var (shot, move, seconds) = _moves.For(act);
            var isSeen = _isActing && _camera.IsOn; // without a cut, a new move has to grow out of the last one
            _isActing = true;
            _restsAt = seconds is { } length ? now + length : null;
            _camera.Show(boss.Template.transform, boss.Chest, boss.Template.transform.forward, shot, now);
            _hasEnded = move is null;
            _beatenAt = null;
            if (move is null) boss.Template.PlayOutroAnimation(act == BossAct.Win);
            else if (boss.Do(move, isSeen ? BlendSeconds : 0f) && act == BossAct.Lose) _beatenAt = now; // or what the game does at the end is still to come
        });
    }

    public void Jolt(double at) => _camera.Jolt(at);

    public void Rest()
    {
        if (!_isActing) return;
        (_isActing, _restsAt, _beatenAt) = (false, null, null);
        _camera.Hide();
        if (_boss is { IsThere: true } boss) Try(() => boss.PlayOn(wasAtEnd: _hasEnded)); // the cut to another camera hides the change
    }

    public void Update(double now)
    {
        if (now >= _restsAt) Rest();
        else if (_isActing && _boss is not { IsThere: true }) Rest();
        else Try(() =>
        {
            if (!_isActing && _boss is { IsThere: true } boss && _player.HasStarted) _camera.LookAround(boss.Template.transform); // before the first note, because it can cost a frame
            _camera.Follow(now);
            if (_beatenAt is { } at) _boss?.StayDown(now - at);
        });
    }

    public void UpdateInResults(double now)
    {
        if (_beatenAt is not null) Update(now);
    }

    /// <summary>Without its acts a boss still plays, and the song goes on.</summary>
    private void Try(Action act)
    {
        try { act(); }
        catch (Exception error)
        {
            (_boss, _isActing, _restsAt, _beatenAt) = (null, false, null, null);
            _camera.Hide();
            Plugin.Logger.LogError($"The boss cannot act in this song. {error}");
        }
    }

    /// <summary>Someone with a guitar or a bass has come on stage.</summary>
    private void PutOn(GuitaristPerformerTemplate performer)
    {
        if (performer.GetComponent<PersonaProfileReference>() is not { } who || _spotlight.FigureFor(who.Profile?.Pointer) is not { } figure) return;
        ClearFigure();
        _figure = new BossFigure(performer.transform, figure);
        _figure.BringSet();
        _figure.PutOn();
        _figure.Wake();
        _boss = new Performer(performer);
        Plugin.Logger.LogInfo($"On stage against the player: the boss '{figure}'. Boss figures now: {BossFigure.Count}. {_figure.Took}");
    }

    private void ClearFigure()
    {
        _figure?.Clear();
        _figure = null;
    }

    /// <summary>The place in the band to show next, or null if the game can choose.</summary>
    private PerformerKindFlag? ToShow()
    {
        if (_boss is not { IsThere: true } boss) return null;
        var battle = _player.Guitars.Battle;
        return _spotlight.TakesNextShot(battle is { Result: DuelResult.Won }, battle is { IsClimax: true }) ? boss.Kind : null;
    }

    private static void AfterPerformer(GuitaristPerformerTemplate __instance)
    {
        try { _stage?.PutOn(__instance); }
        catch (Exception error) { Plugin.Logger.LogError($"The boss could not be put on stage, so there is someone else in their place. {error}"); }
    }

    /// <summary>The band is about to cheer or to hang their heads. What is good for the player is bad for the boss, who can be on their knees already.</summary>
    private static bool BeforeEnd(GuitaristPerformerTemplate __instance, ref bool songFailed)
    {
        try
        {
            if (_stage?._boss is not { IsThere: true } boss || boss.Template.Pointer != __instance.Pointer) return true;
            songFailed = _stage._player.Guitars.Battle is { Result: DuelResult.Won };
            return _stage._beatenAt is null;
        }
        catch (Exception error)
        {
            Plugin.Logger.LogError($"The boss does what the band does at the end. {error}");
            return true;
        }
    }

    /// <summary>The game is about to show the stage from another side.</summary>
    private static bool BeforeCamera(ref PerformerKindFlag prioritizedFlags, ref PerformerKindFlag avoidedFlags)
    {
        try
        {
            if (_stage is { _isActing: true, _camera.IsOn: true }) return false; // it also changes what everyone does, and they would be seen jumping
            if (_stage?.ToShow() is { } shown)
            {
                prioritizedFlags = shown;
                avoidedFlags &= ~shown;
            }
            else if (_stage is { _boss.IsThere: true, _player.Guitars.Battle: { Result: DuelResult.None } })
            {
                // Whoever stands there with another guitar would look like the one to beat, and the boss has had their turn.
                const PerformerKindFlag others = PerformerKindFlag.Guitarist | PerformerKindFlag.Bassist;
                prioritizedFlags &= ~others;
                avoidedFlags |= others;
            }
        }
        catch (Exception error)
        {
            _stage = null;
            Plugin.Logger.LogError($"The camera cannot look for the bosses, so there are none on stage until the game is restarted. {error}");
        }

        return true;
    }

    /// <summary>At a cut the game gives everyone something else to do. The boss is busy while they act.</summary>
    private static bool MayChangeMove(ChartGuitaristAnimationController __instance)
    {
        try { return _stage is not { _isActing: true, _boss: { IsThere: true } boss } || boss.Template.gameObject.Pointer != __instance.gameObject.Pointer; }
        catch (Exception error)
        {
            Plugin.Logger.LogError($"The boss may be seen jumping. {error}");
            return true;
        }
    }

    /// <summary>The one of the band who is the boss.</summary>
    private sealed class Performer
    {
        private readonly ChartGuitaristAnimationController _controller;
        private readonly Animator _animator;

        public Performer(GuitaristPerformerTemplate template)
        {
            Template = template;
            _controller = template.GetComponent<ChartGuitaristAnimationController>();
            _animator = template.GetComponent<Animator>();
            Chest = template.GetComponentsInChildren<Transform>(true).FirstOrDefault(bone => bone.name == "Chest_M") ?? template.transform;
        }

        public GuitaristPerformerTemplate Template { get; }

        public Transform Chest { get; }

        public bool IsThere => Template != null && Chest != null;

        public PerformerKindFlag Kind => Template._isBassist ? PerformerKindFlag.Bassist : PerformerKindFlag.Guitarist;

        /// <param name="blend">In how many seconds the last move becomes this one.</param>
        /// <returns>False if the game does not have the move any more.</returns>
        public bool Do(Move move, float blend)
        {
            if (!_animator.HasState(0, Animator.StringToHash(move.Name))) return false;
            _controller._ikAnimator.CrossFade(move.Name, blend / Mathf.Max(0.1f, _animator.GetCurrentAnimatorStateInfo(0).length), 0, move.From); // it counts in lengths of the last move
            _controller._autoStrum?.SetAutoStrumActive(move.Strums);
            if (move.Strums) HoldNeck();
            return true;
        }

        /// <summary>Some moves take the left hand off the guitar and put it back when they end. After one that did not get that far, the hand hangs in the air.</summary>
        private void HoldNeck()
        {
            if (_controller._frettingAnimationStates is { _targetAutoFrettingWeight: < 1 } hand) hand.AutoFretting(1);
        }

        /// <param name="since">In seconds, since they lost.</param>
        public void StayDown(double since)
        {
            var move = Animator.StringToHash(BossMoves.Kneel.Name);
            var state = _animator.GetCurrentAnimatorStateInfo(0);
            HoldNeck();
            if (state.shortNameHash == move && Defeat.PartAt(since, state.length) is { } part) _animator.Play(move, 0, part);
        }

        /// <summary>Back to playing the song. At its next camera cut the game chooses a move that fits the song.</summary>
        public void PlayOn(bool wasAtEnd)
        {
            if (wasAtEnd) Template.StopOutroAnimations(); // or the game goes on to the next one
            _controller._autoStrum?.SetAutoStrumActive(true);
            HoldNeck(); // the next move takes it off again if it needs to
            _controller.PlayRandomBodyAnimMatchingMood(Mood.Powerful);
        }
    }
}
