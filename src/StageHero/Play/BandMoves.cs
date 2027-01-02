using HarmonyLib;
using RebirthClient.Common.Cosmetics.Templates;
using RebirthClient.Venues.Common;
using RebirthCommon.Parsing;
using UnityEngine;

namespace StageHero.Play;

/// <summary>
/// Keeps the band from jumping. The game gives everyone another move at a cut, where nobody sees the change. But in a long shot, such as the
/// introduction of a boss, a move can come to its end. Then it starts again, and they are suddenly back where they began, up to two metres
/// away. So a little before that they go over into another move.
/// </summary>
internal sealed class BandMoves
{
    private static BandMoves? _active;

    private readonly Func<bool> _isOn;
    private readonly Dictionary<IntPtr, Performer> _band = new();
    private readonly Dictionary<IntPtr, Glide> _glides = new(); // for each IKAnimator
    private bool _isBlending;

    private BandMoves(Func<bool> isOn) => _isOn = isOn;

    /// <summary>Throws if the game no longer has what this needs.</summary>
    /// <param name="isOn">Whether this is a song of ours.</param>
    public static void Apply(Func<bool> isOn)
    {
        Hooking.HookAll($"{Plugin.Id}.moves", typeof(BandMoves), hook =>
        {
            hook(typeof(ChartGuitaristAnimationController), "PlayRandomBodyAnimMatchingMood", nameof(BeforeGuitaristMove), null);
            hook(typeof(ChartVocalistAnimationController), "PlayRandomBodyAnimMatchingMood", nameof(BeforeSingerMove), null);
            hook(typeof(ChartGuitaristAnimationController), "ChartUpdate", null, nameof(AfterGuitarist));
            hook(typeof(ChartVocalistAnimationController), "ChartUpdate", null, nameof(AfterSinger));
            hook(typeof(IKAnimator), "CrossFade", nameof(BeforeBlend), nameof(AfterBlend));
        });
        _active = new BandMoves(isOn);
    }

    private static void BeforeGuitaristMove(ChartGuitaristAnimationController __instance, Mood newMood) => Try(moves => moves.Of(__instance).Mood = newMood);

    private static void BeforeSingerMove(ChartVocalistAnimationController __instance, Mood newMood) => Try(moves => moves.Of(__instance).Mood = newMood);

    private static void AfterGuitarist(ChartGuitaristAnimationController __instance) => Try(moves =>
    {
        moves.Go(__instance._ikAnimator);
        var guitarist = moves.Of(__instance);
        if (!guitarist.HasToMove()) return;
        moves.Blend(() => __instance.PlayRandomBodyAnimMatchingMood(guitarist.Mood));
        if (__instance._frettingAnimationStates is { _targetAutoFrettingWeight: < 1 } hand) hand.AutoFretting(1); // the last move does not get to the point where it puts the hand back
    });

    private static void AfterSinger(ChartVocalistAnimationController __instance) => Try(moves =>
    {
        moves.Go(__instance._ikAnimator);
        var singer = moves.Of(__instance);
        if (singer.HasToMove()) moves.Blend(() => __instance.PlayRandomBodyAnimMatchingMood(singer.Mood));
    });

    /// <summary>The game begins each move at once. Ours grow out of the last one, and so do some of a boss.</summary>
    private static void BeforeBlend(IKAnimator __instance, ref float transitionDuration)
    {
        if (_active is not { } moves) return;
        try
        {
            moves._glides.Remove(__instance.Pointer, out var last);
            if (!moves._isOn() || (!moves._isBlending && !(transitionDuration > 0f)))
            {
                last?.Finish();
                return;
            }

            var length = Mathf.Max(0.1f, __instance.Animator.GetCurrentAnimatorStateInfo(0).length);
            if (moves._isBlending) transitionDuration = MoveEnd.BlendSeconds / length; // it counts in lengths of the last move
            moves._glides[__instance.Pointer] = new Glide(__instance.transform, transitionDuration * length); // from where it is now, also in the middle of the last one
            last?.Finish();
        }
        catch (Exception error) { TurnOff(error); }
    }

    private static void AfterBlend(IKAnimator __instance) => Try(moves =>
    {
        if (moves._glides.TryGetValue(__instance.Pointer, out var glide) && !glide.Begin()) moves._glides.Remove(__instance.Pointer);
    });

    private void Go(IKAnimator who)
    {
        if (_glides.Count > 0 && _glides.TryGetValue(who.Pointer, out var glide) && !glide.Go()) _glides.Remove(who.Pointer);
    }

    private void Blend(Action move)
    {
        _isBlending = true;
        try { move(); }
        finally { _isBlending = false; }
    }

    private Performer Of(ChartGuitaristAnimationController who) => Known(who.Pointer) ?? Add(who.Pointer, new Performer(who._animator, new[]
    {
        who._moodLightAnimations, who._moodExcitedAnimations, who._moodNeutralAnimations, who._moodPowerfulAnimations, who._moodSeriousAnimations, who._moodHeavyAnimations,
    }));

    private Performer Of(ChartVocalistAnimationController who) => Known(who.Pointer) ?? Add(who.Pointer, new Performer(who._animator, new[]
    {
        who._moodLightAnimations, who._moodExcitedAnimations, who._moodNeutralAnimations, who._moodPowerfulAnimations, who._moodSeriousAnimations, who._moodHeavyAnimations,
    }));

    private Performer? Known(IntPtr who) => _band.TryGetValue(who, out var known) && known.IsThere ? known : null;

    private Performer Add(IntPtr who, Performer performer)
    {
        if (_band.Values.All(each => !each.IsThere)) _glides.Clear();
        foreach (var gone in _band.Where(each => !each.Value.IsThere).Select(each => each.Key).ToList()) _band.Remove(gone); // the band of the last song
        return _band[who] = performer;
    }

    private static void Try(Action<BandMoves> act)
    {
        if (_active is not { } moves) return;
        try
        {
            if (moves._isOn()) act(moves);
        }
        catch (Exception error) { TurnOff(error); }
    }

    private static void TurnOff(Exception error)
    {
        _active = null;
        Plugin.Logger.LogWarning($"The band can be seen jumping in a long shot, until the game is restarted. {error}");
    }

    /// <summary>
    /// For some moves the game puts a part of the body elsewhere, such as the hand for a certain guitar, and once the singer as a whole. It does
    /// that at once, also when the move itself is a blend. So that part goes back to where it was, and gets there together with the rest.
    /// </summary>
    private sealed class Glide
    {
        private readonly float _seconds;
        private readonly Transform[] _all;
        private readonly (Vector3 At, Quaternion Turn)[] _before;
        private readonly List<(Transform Part, Vector3 From, Quaternion FromTurn, Vector3 To, Quaternion ToTurn)> _parts = new();
        private float _began;

        /// <summary>Right before the game changes the move.</summary>
        public Glide(Transform performer, float seconds)
        {
            _seconds = seconds;
            _all = performer.GetComponentsInChildren<Transform>(true).ToArray();
            _before = _all.Select(part => (part.localPosition, part.localRotation)).ToArray();
        }

        /// <summary>Right after it. Nothing has moved since then but what this is about.</summary>
        /// <returns>False if there is nothing to do.</returns>
        public bool Begin()
        {
            for (var i = 0; i < _all.Length; i++)
            {
                var (part, (at, turn)) = (_all[i], _before[i]);
                var (to, toTurn) = (part.localPosition, part.localRotation);
                if ((to - at).sqrMagnitude > 1e-6f || Quaternion.Angle(turn, toTurn) > 0.1f) _parts.Add((part, at, turn, to, toTurn));
            }

            _began = Time.time;
            return _parts.Count > 0 && Go();
        }

        /// <returns>False once everything is where the game wants it.</returns>
        public bool Go() => MoveTo(Mathf.Clamp01((Time.time - _began) / Mathf.Max(0.01f, _seconds)));

        /// <summary>Before another move. The game expects to find everything where it has put it.</summary>
        public void Finish() => MoveTo(1f);

        private bool MoveTo(float way)
        {
            foreach (var (part, from, fromTurn, to, toTurn) in _parts)
            {
                if (part == null) continue;
                part.localPosition = Vector3.Lerp(from, to, way);
                part.localRotation = Quaternion.Slerp(fromTurn, toTurn, way);
            }

            return way < 1f;
        }
    }

    private sealed class Performer
    {
        private readonly Animator _animator;
        private readonly HashSet<int> _moves;
        private bool _hasAsked; // while the game is paused nothing moves, and once is enough

        public Performer(Animator animator, IEnumerable<IEnumerable<string>?> moves)
        {
            _animator = animator;
            _moves = moves.SelectMany(names => names ?? Enumerable.Empty<string>()).Select(name => Animator.StringToHash(name)).ToHashSet();
        }

        public bool IsThere => _animator != null;

        public Mood Mood { get; set; } = Mood.Neutral;

        /// <summary>Only from what they do during a song. What they do at its end, and what a boss does, has its own way to go on.</summary>
        public bool HasToMove()
        {
            if (_animator.IsInTransition(0)) return false;
            var state = _animator.GetCurrentAnimatorStateInfo(0);
            if (!MoveEnd.IsNear(state.normalizedTime, state.length)) return _hasAsked = false;
            if (_hasAsked || !_moves.Contains(state.shortNameHash)) return false;
            return _hasAsked = true;
        }
    }
}
