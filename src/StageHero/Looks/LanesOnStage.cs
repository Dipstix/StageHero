using System.Runtime.CompilerServices;
using RebirthClient.Common;
using RebirthClient.Common.Players;
using RebirthClient.Common.Visuals.Highway;
using RebirthClient.Gameplay;
using RebirthClient.Gameplay.Controllers;
using RebirthCommon.Parsing;
using StageHero.Look;
using StageHero.Play;
using UnityEngine;

namespace StageHero.Looks;

/// <summary>
/// Gives the highways of a career song the looks that the player wears, and bosses a lane of their own. Only what is seen changes, and
/// only in songs that the mod started. Anything that does not fit is left out: the highway is the game's own then, and the song goes on.
/// </summary>
/// <remarks>A career song only starts for one player (see StartCheck), so there is one highway that is not the boss's, and at most one light.</remarks>
internal sealed class LanesOnStage
{
    private const double CheckAfter = 2;

    /// <summary>For trying out both ways to light up the lane. It is an environment variable, so that players have no file or setting that they do not need.</summary>
    private const string PulseByVariable = "STAGEHERO_PULSE_BY";

    private readonly PowerClock _clock;
    private readonly SignalPulse _pulse;
    private readonly Dictionary<string, LanePicture> _pictures = new();
    private readonly List<DressedLane> _lanes = new();
    private readonly HashSet<IntPtr> _known = new();
    private readonly StageMood _mood;
    private StageShow? _show; // our effects on the player's highway, if there are any
    private FiveFretController? _player;
    private bool _powerIsEffect;
    private bool _hasLivingGuitar;
    private LaneLight? _light;
    private DressedNotes? _notes;
    private LanePlan _plan = LanePlan.Nothing;
    private PulseBy _pulseBy;
    private double _shownFor;
    private double _nextSearch;
    private double? _notesAskedAt;
    private bool _isChecked;
    private int _timesOn;
    private int _hottest;
    private HandFire? _hands;
    private IntPtr _triedHands; // the performer whose hands burn, or could not
    private bool _cannotSeeFrets;
    private bool _wasOn;
    private bool _sawTop;
    private bool _byPicture;
    private bool _isOff;

    /// <param name="pulses">False for a light that does not pulse.</param>
    /// <param name="isSimple">See <see cref="StageMood"/>.</param>
    public LanesOnStage(bool pulses, bool? isSimple) => (_clock, _pulse, _mood) = (new PowerClock(pulses), new SignalPulse(pulses), new StageMood(pulses, isSimple));

    /// <summary>What the player wears. It is asked once, when a song starts.</summary>
    public Func<Worn>? Wears { get; set; }

    /// <summary>How much darker the lanes from the shop are, from 0 to 1. It is asked when a song starts.</summary>
    public Func<float>? Darkness { get; set; }

    /// <summary>The player's performer, whose fingers burn too, or null without one. After a restart another one comes.</summary>
    public Transform? Performer { get; set; }

    /// <summary>Someone on stage has a guitar with effects of its own, which also need to know how the song goes. It is asked once, when a song starts, with the name of the boss who is there.</summary>
    public Func<string?, bool>? HasLivingGuitar { get; set; }

    /// <summary>The mod is starting a song.</summary>
    /// <param name="boss">Who is on stage against the player, by the name of their files, or null.</param>
    public void Begin(string? boss)
    {
        _isOff = false;
        Try(() => Prepare(boss));
    }

    private void Prepare(string? boss)
    {
        Clear();
        var worn = Wears?.Invoke() ?? Worn.Nothing;
        _pulseBy = Enum.TryParse<PulseBy>(Environment.GetEnvironmentVariable(PulseByVariable), ignoreCase: true, out var by) ? by : PulseBy.Auto;
        _plan = LanePlan.For(worn, boss, GlobalVariables.Social.IsInRoom);
        foreach (var id in _plan.Pictures.Where(NeedsPicture)) _pictures[id] = new LanePicture(id);
        if (_plan is { Player: { } lane, Power: not null } && _pictures.ContainsKey(lane.Id) && _pulseBy is PulseBy.Picture or PulseBy.Both) _pictures[lane.Id].PrepareBrighter();

        _hasLivingGuitar = !GlobalVariables.Social.IsInRoom && (HasLivingGuitar?.Invoke(boss) ?? false);
        if (_plan.IsEmpty && worn == Worn.Nothing) return;
        Plugin.Logger.LogInfo($"Looks in this song: {NameOf(_plan.Player)} for the player's lane, {NameOf(_plan.Notes)} for their notes, {NameOf(_plan.Boss)} for the boss, {NameOf(_plan.Power)} for Stage Power, {(_plan.Fire is { } fire ? $"'{fire.Name}'" : "nothing")} for a long streak.");
        foreach (var kind in Enum.GetValues<LookKind>())
        {
            if (worn[kind] is { } id && LookCatalogue.Find(id, kind) is null) Plugin.Logger.LogWarning($"This version of Stage Hero cannot show '{id}', so that is the game's own.");
        }
    }

    /// <summary>The game is about to set the song up, for the first time or again. It makes new highways each time.</summary>
    public void Forget()
    {
        _lanes.Clear();
        _known.Clear();
        (_shownFor, _nextSearch, _notesAskedAt, _isChecked) = (0, 0, null, false);
        (_timesOn, _hottest, _wasOn, _sawTop) = (0, 0, false, false);
        _pulse.Reset();
        _clock.Reset();
        _mood.Reset();
        Undo.All(new Action[] { EndShow, PutOutLight, TakeOffNotes }, LogStuck);
    }

    /// <summary>Call this every frame of the song.</summary>
    public void Update(GameplayManager gameplay, Func<Player, bool> isBoss) => Try(() =>
    {
        if (_plan.IsEmpty && !_hasLivingGuitar) return;
        if (_shownFor >= _nextSearch) Dress(gameplay, isBoss);
        _lanes.RemoveAll(lane => !lane.IsThere);
        if (gameplay.Paused) return;

        _shownFor += Time.unscaledDeltaTime;
        if (!_isChecked && (_lanes.Count > 0 || _notes is not null) && _shownFor >= CheckAfter)
        {
            _isChecked = true;
            foreach (var lane in _lanes.ToList()) TryWith(lane, () => Plugin.Logger.LogInfo($"After {CheckAfter} seconds {WhoseIs(lane.IsBoss)} has {lane.Read()}."));
            if (_notes is not null) Plugin.Logger.LogInfo($"The player has {_notes.Read()}.");
        }

        if (_show is not null) Live(gameplay, _show);
        if (_plan.Power is not null && !_powerIsEffect && _lanes.Find(lane => !lane.IsBoss) is { } players) TryWith(players, () => Pulse(gameplay, players));
    });

    /// <summary>The song is over, and so are its pictures.</summary>
    public void Clear()
    {
        Forget();
        (_plan, _hasLivingGuitar, _cannotSeeFrets, Performer) = (LanePlan.Nothing, false, false, null);
        foreach (var picture in _pictures.Values) picture.Destroy();
        _pictures.Clear();
    }

    /// <summary>Highways come at the start of the song, and a guitar that was gone for a moment brings a new one.</summary>
    private void Dress(GameplayManager gameplay, Func<Player, bool> isBoss)
    {
        if (_pictures.Values.Any(picture => !picture.IsDrawn)) return; // they are still being drawn
        for (var i = 0; i < gameplay._controllers.Count; i++)
        {
            if (gameplay._controllers[i].TryCast<FiveFretController>() is not { } controller || controller.Highway == null || _known.Contains(controller.Highway.Pointer)) continue;
            var isBosses = isBoss(controller.Player);
            if (!isBosses && _plan.Notes is { } worn && !DressNotes(worn, controller.Highway) && !IsTooLate()) continue; // the game is not done with them, so next time
            _known.Add(controller.Highway.Pointer);
            if (!isBosses) _notesAskedAt = null;
            var look = isBosses ? _plan.Boss : _plan.Player;
            if (look is null && (isBosses || (_plan.Power is null && !_plan.Effects.Any() && !_hasLivingGuitar))) continue;

            DressedLane lane;
            try { lane = new DressedLane(controller.Highway, isBosses); }
            catch (Exception error)
            {
                LogLeftOut(isBosses, error);
                continue;
            }

            _lanes.Add(lane);
            TryWith(lane, () =>
            {
                var before = lane.Read();
                if (!isBosses) BeginShow(lane, controller);
                if (look is not null && _pictures.TryGetValue(look.Id, out var picture)) lane.Wear(picture.Usual!);
                Plugin.Logger.LogInfo($"{NameOf(look)} is on {WhoseIs(isBosses)}. Before that it had {before}.");
                if (!isBosses && _plan.Power is { } power && !_powerIsEffect && _pulseBy == PulseBy.Auto) AddLight(power, lane);
            });
        }

        if (_known.Count > 0) _nextSearch = _shownFor + 0.5;
    }

    /// <summary>A look that is made of effects only needs its picture where those do not work. The newer ones have none.</summary>
    private static bool NeedsPicture(string id) => LookCatalogue.All.First(look => look.Id == id) is var look && (look.Effects.Count == 0 || (HasPicture(id) && !look.Effects.All(Effects.Has)));

    private static bool HasPicture(string id) => LaneArt.Ids.Contains(id) || NoteArt.Ids.Contains(id);

    /// <summary>Puts the effects of the looks on the player's highway. If those of one look do not work, the others still do.</summary>
    private void BeginShow(DressedLane lane, FiveFretController controller)
    {
        EndShow(); // of a highway that was there before
        if (!_plan.Effects.Any() && !_hasLivingGuitar) return;
        var show = new StageShow(_mood) { Darkness = Math.Clamp(Darkness?.Invoke() ?? 0f, 0f, 1f) };
        foreach (var look in new[] { _plan.Player, _plan.Notes, _plan.Power, _plan.Fire }.OfType<Look>())
        {
            var effects = look.Effects.Where(effect => !effect.StartsWith("Notes/")).ToList(); // notes are drawn by the game
            if (effects.Count == 0) continue;
            try
            {
                show.Add(effects, lane.Highway, lane.Renderer);
                if (look.Kind != LookKind.Power) continue;
                _powerIsEffect = true;
                show.HideUsualPower(lane.Highway);
            }
            catch (Exception error) { Plugin.Logger.LogWarning($"'{look.Name}' cannot be shown here, so that is plain in this song. {error}"); }
        }

        (_show, _player) = (show, controller);
        try { HitWatch.Follow(lane.Highway, _mood.Hit); }
        catch (Exception error) { Plugin.Logger.LogWarning($"Our effects do not notice the notes that are hit in this song. {error}"); }
        Plugin.Logger.LogInfo($"{show.Count} effects are on the player's highway{(_mood.IsCalm ? ", and all of them are calm" : "")}{(_mood.IsSimple ? ", in the simpler way" : "")}.");
    }

    private void Live(GameplayManager gameplay, StageShow show)
    {
        if (_player == null || _player.Highway is not { } highway || highway == null) return; // the guitar is gone for a moment
        var (beat, speed) = BeatOf(gameplay);
        var (wasSimple, wasOn) = (_mood.IsSimple, _mood.Power > 0);
        _mood.Update(highway.PowerActive, beat, speed, _player.EngineControl.GetStats().CurrentStreak, highway.VisualTime.ToSeconds() * highway.EffectiveTrackSpeed, Time.unscaledDeltaTime, isLoading: !gameplay._songStarted, held: HeldOn(highway));
        show.Show();
        LogFire();
        BurnHands();
        if (_mood.IsSimple && !wasSimple) Plugin.Logger.LogInfo("This computer is too slow for all of our effects, so they do less from now on.");
        if (_mood.Power > 0 && !wasOn && _powerIsEffect) Plugin.Logger.LogInfo($"Stage Power is on, at {speed:0.00} beats a second.");
    }

    /// <summary>The frets that the player holds. If a game update breaks this, only the hits light a fire at the frets, and everything else goes on.</summary>
    private int HeldOn(Highway highway)
    {
        if (_plan.Fire is null || _cannotSeeFrets) return 0;
        try { return PressedOn(highway); }
        catch (Exception error)
        {
            _cannotSeeFrets = true;
            Plugin.Logger.LogWarning($"The fire cannot see which frets you hold, so they only burn when you hit a note. {error}");
            return 0;
        }
    }

    /// <summary>On its own, because a method that asks for something the game no longer has fails as a whole.</summary>
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static int PressedOn(Highway highway) => highway.FretArray._pressedMask;

    /// <summary>Says once for each song and colour that there is one.</summary>
    private void LogFire()
    {
        var color = (int)_mood.Fire.Heat;
        if (color <= _hottest || _plan.Fire is null) return;
        _hottest = color;
        Plugin.Logger.LogInfo($"The streak is on fire, in colour {color} of 3.");
    }

    /// <summary>The performer comes when the venue is ready, which can be after the highway.</summary>
    private void BurnHands()
    {
        if (_plan.Fire is not { } fire || Performer is not { } performer || performer == null) return;
        try
        {
            if (_triedHands != performer.Pointer)
            {
                _triedHands = performer.Pointer;
                PutOutHands();
                _hands = new HandFire(fire.Effects[0], performer);
                Plugin.Logger.LogInfo($"The fire is ready for the hands on stage, with {_hands.Skins} pieces of skin.");
            }

            _hands?.Show(_mood.Fire, (float)_mood.Clock);
        }
        catch (Exception error)
        {
            Plugin.Logger.LogWarning($"The hands on stage do not burn in this song, only the frets do. {error}");
            PutOutHands();
        }
    }

    /// <summary>The song is over, and the band takes its applause.</summary>
    public void LeaveStage() => Try(PutOutHands);

    private void PutOutHands()
    {
        var hands = _hands;
        _hands = null;
        hands?.Destroy();
    }

    private void EndShow()
    {
        _triedHands = IntPtr.Zero;
        PutOutHands();
        var show = _show;
        (_show, _player, _powerIsEffect) = (null, null, false);
        HitWatch.Stop();
        show?.Destroy();
    }

    /// <summary>If our notes do not fit, the player has the game's own, and the lane can still have its look.</summary>
    /// <returns>False if it is too early.</returns>
    private bool DressNotes(Look look, Highway highway)
    {
        TakeOffNotes(); // of a highway that was there before
        try
        {
            var notes = DuelNotes.NotesOn(highway).Renderer;
            if (!DressedNotes.AreReady(notes)) return false;
            _notes = !NeedsPicture(look.Id) ? new DressedNotes(notes, look.Effects[0]) : new DressedNotes(notes, _pictures[look.Id].Usual!);
            Plugin.Logger.LogInfo($"{NameOf(look)} is on {_notes.Read()}.");
        }
        catch (Exception error) { Plugin.Logger.LogError($"The player has the game's own notes in this song, because ours do not fit. The song goes on. {error}"); }

        return true;
    }

    /// <summary>The lane and the light do not wait for notes that never get ready.</summary>
    private bool IsTooLate()
    {
        _notesAskedAt ??= _shownFor;
        if (_shownFor - _notesAskedAt < CheckAfter) return false;
        Plugin.Logger.LogWarning($"The player has the game's own notes in this song, because the game did not get them ready within {CheckAfter} seconds.");
        return true;
    }

    /// <summary>If the game does not let us draw on the lane, there is still the pulse of its colour.</summary>
    private void AddLight(Look power, DressedLane lane)
    {
        PutOutLight(); // of a highway that was there before
        try { if (PowerArt.Ids.Contains(power.Id)) _light = new LaneLight(power.Id, lane.Renderer); }
        catch (Exception error) { Plugin.Logger.LogWarning($"There can be no light on the lane, so only its colour changes with Stage Power. {error}"); }
    }

    private void Pulse(GameplayManager gameplay, DressedLane lane)
    {
        var isOn = lane.Highway.PowerActive;
        if (_light is not null)
        {
            Shine(gameplay, _light, isOn);
            return;
        }

        if (!isOn && !_wasOn && _pulse.Level == 0) return;
        var (beat, speed) = BeatOf(gameplay);
        if (isOn && !_wasOn) Start(lane, speed);
        _wasOn = isOn;
        _pulse.Update(isOn, beat, speed, Time.unscaledDeltaTime);
        if (_byPicture) { if (_plan.Player is { } look && _pictures[look.Id].At(_pulse.Level) is { } picture) lane.Wear(picture); }
        else if (lane.CanBeTinted) lane.Light(_pulse.Light);

        if (!_sawTop && _pulse.Level > 0.5)
        {
            _sawTop = true;
            Plugin.Logger.LogInfo($"In the light of the pulse {WhoseIs(lane.IsBoss)} has {lane.Read()}.");
        }

        if (!isOn && _pulse.Level == 0) Plugin.Logger.LogInfo($"Stage Power is over, and {WhoseIs(lane.IsBoss)} has {lane.Read()}.");
    }

    private void Shine(GameplayManager gameplay, LaneLight light, bool isOn)
    {
        if (!isOn && !_wasOn) return;
        try
        {
            var (beat, speed) = BeatOf(gameplay);
            _clock.Update(isOn, beat, speed, Time.unscaledDeltaTime);
            light.Show(_clock.Now);
            if (isOn && !_wasOn) (_sawTop, _timesOn) = (false, _timesOn + 1);
            _wasOn = isOn || _clock.Now.Strength > 0;
            if (!_sawTop && _clock.Now.Since > 0.5)
            {
                _sawTop = true;
                Plugin.Logger.LogInfo($"Stage Power is on ({_timesOn}), at {speed:0.00} beats a second. The player's lane has {light.Read()}.");
            }

            if (!_wasOn) Plugin.Logger.LogInfo("Stage Power is over, and so is the light on the lane.");
        }
        catch (Exception error)
        {
            Plugin.Logger.LogWarning($"The light on the lane does not work, so only its colour changes with Stage Power in this song. {error}");
            PutOutLight();
            _wasOn = false;
        }
    }

    private void Start(DressedLane lane, double speed)
    {
        _sawTop = false;
        _byPicture = _pulseBy switch { PulseBy.Tint => false, PulseBy.Picture => true, PulseBy.Both => _timesOn % 2 == 1, _ => !lane.CanBeTinted };
        _timesOn++;
        if (_byPicture && _plan.Player is { } look) _pictures[look.Id].PrepareBrighter();
        var way = !_byPicture ? lane.CanBeTinted ? "by its tint" : "not at all, because it has no tint" : _plan.Player is null ? "not at all, because the game's own picture has no brighter ones" : "by its picture";
        Plugin.Logger.LogInfo($"Stage Power is on ({_timesOn}), at {speed:0.00} beats a second. The lane pulses {way}. Before that it had {lane.Read()}.");
    }

    /// <summary>Where the song is, and how fast, in beats. If the game cannot say, one a second.</summary>
    private static (double Beat, double ASecond) BeatOf(GameplayManager gameplay)
    {
        var time = gameplay.SongTime.ToSeconds();
        if (gameplay._chart?.BeatMap is not { } beats) return (time, 1);
        var (now, next) = (beats.TimeToBeats(gameplay.SongTime), beats.TimeToBeats(Microseconds.FromSeconds(time + 1)));
        return double.IsFinite(now) && double.IsFinite(next) && next > now ? (now, next - now) : (time, 1);
    }

    private static string WhoseIs(bool isBoss) => isBoss ? "the boss's lane" : "the player's lane";

    private static string NameOf(Look? look) => look is null ? "the game's own look" : $"'{look.Name}'";

    private void Try(Action action)
    {
        if (_isOff) return;
        try { action(); }
        catch (Exception error)
        {
            _isOff = true;
            Plugin.Logger.LogError($"The highways have the game's own look in this song, because ours do not fit. The song goes on. {error}");
            Undo.All(new Action[] { EndShow, TakeOffNotes }, LogStuck);
            TakeOff(_lanes.ToList(), withLight: true);
        }
    }

    /// <summary>If something goes wrong with one lane, only that one gets the game's own look.</summary>
    private void TryWith(DressedLane lane, Action action)
    {
        try { action(); }
        catch (Exception error)
        {
            LogLeftOut(lane.IsBoss, error);
            TakeOff(new[] { lane }, withLight: !lane.IsBoss);
        }
    }

    /// <param name="withLight">The light is on the player's lane, so it goes with that.</param>
    private void TakeOff(IReadOnlyCollection<DressedLane> lanes, bool withLight)
    {
        var steps = lanes.Select(lane => (Action)lane.TakeOff);
        if (withLight) steps = steps.Prepend(PutOutLight).Prepend(EndShow);
        Undo.All(steps.ToList(), LogStuck);
        _lanes.RemoveAll(lanes.Contains);
    }

    private void TakeOffNotes()
    {
        var notes = _notes;
        _notes = null;
        notes?.TakeOff();
    }

    private static void LogStuck(Exception error) => Plugin.Logger.LogError($"A part of our looks could not be taken off. {error}");

    private void PutOutLight()
    {
        var light = _light;
        _light = null;
        light?.Destroy();
    }

    private static void LogLeftOut(bool isBoss, Exception error) =>
        Plugin.Logger.LogError($"The game's own look is on {WhoseIs(isBoss)} in this song, because ours does not fit. The song goes on. {error}");
}
