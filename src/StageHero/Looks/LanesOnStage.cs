using RebirthClient.Common;
using RebirthClient.Common.Players;
using RebirthClient.Gameplay;
using RebirthClient.Gameplay.Controllers;
using RebirthCommon.Parsing;
using UnityEngine;

namespace StageHero.Looks;

/// <summary>
/// Gives the highways of a career song the looks that the player wears, and bosses a lane of their own. Only what is seen changes, and
/// only in songs that the mod started. Anything that does not fit is left out: the highway is the game's own then, and the song goes on.
/// </summary>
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
    private LaneLight? _light;
    private LanePlan _plan = LanePlan.Nothing;
    private PulseBy _pulseBy;
    private double _shownFor;
    private double _nextSearch;
    private bool _isChecked;
    private int _timesOn;
    private bool _wasOn;
    private bool _sawTop;
    private bool _byPicture;
    private bool _isOff;

    /// <param name="pulses">False for a light that does not pulse.</param>
    public LanesOnStage(bool pulses) => (_clock, _pulse) = (new PowerClock(pulses), new SignalPulse(pulses));

    /// <summary>What the player wears. It is asked once, when a song starts.</summary>
    public Func<Worn>? Wears { get; set; }

    /// <summary>The mod is starting a song.</summary>
    /// <param name="boss">Who is on stage against the player, by the name of their files, or null.</param>
    public void Begin(string? boss) => Try(() =>
    {
        Clear();
        var worn = Wears?.Invoke() ?? Worn.Nothing;
        _pulseBy = Enum.TryParse<PulseBy>(Environment.GetEnvironmentVariable(PulseByVariable), ignoreCase: true, out var by) ? by : PulseBy.Auto;
        _plan = LanePlan.For(worn, boss, GlobalVariables.Social.IsInRoom);
        foreach (var id in _plan.Pictures) _pictures[id] = new LanePicture(id);
        if (_plan is { Player: { } lane, Power: not null } && _pulseBy is PulseBy.Picture or PulseBy.Both) _pictures[lane.Id].PrepareBrighter();

        if (_plan.IsEmpty && worn == Worn.Nothing) return;
        Plugin.Logger.LogInfo($"Looks in this song: {NameOf(_plan.Player)} for the player, {NameOf(_plan.Boss)} for the boss, {NameOf(_plan.Power)} for Stage Power.");
        foreach (var kind in Enum.GetValues<LookKind>())
        {
            if (worn[kind] is { } id && LookCatalogue.Find(id, kind) is null) Plugin.Logger.LogWarning($"This version of Stage Hero cannot show '{id}', so that is the game's own.");
        }
    });

    /// <summary>The game is about to set the song up, for the first time or again. It makes new highways each time.</summary>
    public void Forget()
    {
        _lanes.Clear();
        _known.Clear();
        (_shownFor, _nextSearch, _isChecked) = (0, 0, false);
        (_timesOn, _wasOn, _sawTop) = (0, false, false);
        _pulse.Reset();
        _clock.Reset();
        _light?.Destroy();
        _light = null;
    }

    /// <summary>Call this every frame of the song.</summary>
    public void Update(GameplayManager gameplay, Func<Player, bool> isBoss) => Try(() =>
    {
        if (_plan.IsEmpty) return;
        if (_shownFor >= _nextSearch) Dress(gameplay, isBoss);
        _lanes.RemoveAll(lane => !lane.IsThere);
        if (gameplay.Paused) return;

        _shownFor += Time.unscaledDeltaTime;
        if (!_isChecked && _lanes.Count > 0 && _shownFor >= CheckAfter)
        {
            _isChecked = true;
            foreach (var lane in _lanes) Plugin.Logger.LogInfo($"After {CheckAfter} seconds {WhoseIs(lane)} has {lane.Read()}.");
        }

        if (_plan.Power is not null && _lanes.Find(lane => !lane.IsBoss) is { } players) Pulse(gameplay, players);
    });

    /// <summary>The song is over, and so are its pictures.</summary>
    public void Clear()
    {
        Forget();
        _plan = LanePlan.Nothing;
        foreach (var picture in _pictures.Values) picture.Destroy();
        _pictures.Clear();
    }

    /// <summary>Highways come at the start of the song, and a guitar that was gone for a moment brings a new one.</summary>
    private void Dress(GameplayManager gameplay, Func<Player, bool> isBoss)
    {
        if (_pictures.Values.Any(picture => picture.Usual is null)) return; // they are still being drawn
        for (var i = 0; i < gameplay._controllers.Count; i++)
        {
            if (gameplay._controllers[i].TryCast<FiveFretController>() is not { } controller || controller.Highway == null || !_known.Add(controller.Highway.Pointer)) continue;
            var isBosses = isBoss(controller.Player);
            var look = isBosses ? _plan.Boss : _plan.Player;
            if (look is null && (isBosses || _plan.Power is null)) continue;

            var lane = new DressedLane(controller.Highway, isBosses);
            _lanes.Add(lane);
            var before = lane.Read();
            if (look is not null) lane.Wear(_pictures[look.Id].Usual!);
            Plugin.Logger.LogInfo($"{NameOf(look)} is on {WhoseIs(lane)}. Before that it had {before}.");
            if (!isBosses && _plan.Power is { } power && _pulseBy == PulseBy.Auto) AddLight(power, lane);
        }

        if (_known.Count > 0) _nextSearch = _shownFor + 0.5;
    }

    /// <summary>If the game does not let us draw on the lane, there is still the pulse of its colour.</summary>
    private void AddLight(Look power, DressedLane lane)
    {
        _light?.Destroy(); // of a highway that was there before
        _light = null;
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
            Plugin.Logger.LogInfo($"In the light of the pulse {WhoseIs(lane)} has {lane.Read()}.");
        }

        if (!isOn && _pulse.Level == 0) Plugin.Logger.LogInfo($"Stage Power is over, and {WhoseIs(lane)} has {lane.Read()}.");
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
            light.Destroy();
            (_light, _wasOn) = (null, false);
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

    private static string WhoseIs(DressedLane lane) => lane.IsBoss ? "the boss's lane" : "the player's lane";

    private static string NameOf(Look? look) => look is null ? "the game's own look" : $"'{look.Name}'";

    private void Try(Action action)
    {
        if (_isOff) return;
        try { action(); }
        catch (Exception error)
        {
            _isOff = true;
            Plugin.Logger.LogError($"The highways have the game's own look until the game is restarted, because ours do not fit. The song goes on. {error}");
            foreach (var lane in _lanes)
            {
                try { lane.TakeOff(); }
                catch (Exception another) { Plugin.Logger.LogError($"A highway could not get its own look back. {another}"); }
            }
        }
    }
}
