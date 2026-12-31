using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using Il2CppInterop.Runtime.InteropTypes;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using RebirthClient.Common.Visuals.Highway;
using RebirthClient.Gameplay.Controllers;
using RebirthCommon.Engine;
using RebirthCommon.Engine.Guitar;
using RebirthCommon.Lists;
using RebirthCommon.Parsing.Guitar;
using StageHero.Guitar;
using StageHero.Songs;
using UnityEngine;

namespace StageHero.Play;

/// <summary>One half of a guitar battle in the game: reads how it goes there, and makes the attacks happen.</summary>
internal sealed class DuelSide
{
    private const float Shake = 0.09f;
    private const float ShakeSeconds = 0.05f;
    private const float Push = 0.45f;
    private const float PushSeconds = 0.1f;

    private readonly bool _isLefty;
    private readonly EngineConfig _config;
    private readonly GuitarHitLogic _logic;
    private readonly DuelNotes _notes;
    private readonly Flicker _flicker;
    private readonly List<int> _hidden = new();
    private readonly (int Hit, int HitInPower, int Miss, int StrayStrum) _crowd;
    private Vector3? _cameraPlace;
    private Action? _showScore;
    private bool _isFlipped;
    private bool _buttonWasHeld;
    private readonly TiltSwitch _tilt = new();
    private bool _whammyIsDown;
    private bool _powerWasOn;
    private long _powerBefore;
    private long? _powerLeft;
    private readonly bool _isBoss;
    private readonly List<int> _taps = new();
    private double _time;
    private int _decidedNote = -1;

    public DuelSide(FiveFretController controller, Duellist state, Level level, bool isBoss, bool isLeft)
    {
        IsLeft = isLeft;
        _isBoss = isBoss;
        State = state;
        Controller = controller;
        Highway = controller.Highway;
        _isLefty = controller.Player.Profile.LeftyFlip;
        _config = controller.EngineControl.GetConfig();
        _logic = controller._engine._hitLogic.Cast<GuitarHitLogic>();
        var health = _config.HealthBar;
        _crowd = (health.HealthOnNoteHit, health.HealthOnNoteHitSp, health.HealthOnNoteMiss, health.HealthOnOverhit);
        _notes = new DuelNotes(controller, _logic);
        _flicker = new Flicker(level, Environment.TickCount);
    }

    public FiveFretController Controller { get; }

    public Duellist State { get; }

    public Highway Highway { get; }

    /// <summary>The highway is the left one of the two.</summary>
    public bool IsLeft { get; }

    /// <summary>The frets that do nothing at the moment, in the way the game writes them.</summary>
    public GuitarLaneMask DeadFrets { get; private set; }

    public LiveNotes Notes => _notes.Now;

    public bool HasStopped { get; private set; }

    /// <summary>How many notes the boss was made to miss.</summary>
    public int LeftOut { get; private set; }

    /// <summary>The game is about to see which notes are hit. A dead fret counts as not pressed, but a new press is a tap.</summary>
    /// <returns>False if this is not about this side.</returns>
    public bool BlockFrets(GuitarHitLogic logic)
    {
        if (logic.Pointer != _logic.Pointer) return false;
        var pressed = logic._buttonMask & DeadFrets;
        if (pressed == 0) return true;
        logic._buttonMask &= ~pressed;
        for (var lane = 0; lane < 5; lane++) if ((pressed & Fret(lane)) != 0) _taps.Add(lane);
        return true;
    }

    public Tally Read()
    {
        var (hit, missed) = Count();
        return new Tally(hit, missed, Controller.EngineControl.GetStats().Overstrums, _config.StarPowerProvider.PhrasesHit);
    }

    /// <summary>The dead frets that were pressed since last time.</summary>
    public IReadOnlyCollection<int> TakeTaps()
    {
        var taps = _taps.ToArray();
        _taps.Clear();
        return taps;
    }

    /// <summary>The whammy bar has been pushed down since last time.</summary>
    public bool WhammyWasPushed()
    {
        var value = _config.WhammyProvider._currentWhammyValue;
        var wasDown = _whammyIsDown;
        _whammyIsDown = value > (wasDown ? 0.25f : 0.5f);
        return _whammyIsDown && !wasDown;
    }

    /// <summary>The player has just asked for Stage Power, which here means an attack. The button works while the guitar is still up.</summary>
    public bool WantsToFire()
    {
        var power = _config.StarPowerProvider;
        var button = power.IsStarPowerInputHeld;
        var isRaised = _tilt.IsRaised(power.IsTiltInputHeld, GuitarReader.Current?.tilt.ReadValue(), Time.unscaledTimeAsDouble);
        var wants = isRaised || (button && !_buttonWasHeld);
        _buttonWasHeld = button;
        return wants;
    }

    /// <summary>The song is paused, so the way in which the guitar is held then does not count.</summary>
    public void ForgetTilt() => _tilt.Forget();

    /// <summary>How long a note can be seen before it has to be played.</summary>
    public double Lead => Highway.SpawnTimeOffset.ToSeconds() + 0.1;

    /// <summary>Shows the meter of the battle in the game's own place for the crowd. The game itself no longer changes or uses it.</summary>
    public void TakeOverCrowd()
    {
        FreezeCrowd();
        var health = _config.HealthBar;
        health.TickAmount = Math.Max(1, (long)(State.Health * health.MaxTicks));
    }

    /// <summary>
    /// An attack comes with as much Stage Power as its phrase gave, also when that is less than the game asks for. It leaves
    /// the rest for the other attacks. Stage Power that the player has begun without an attack is used up as in any other song.
    /// </summary>
    public void UsePower()
    {
        var power = _config.StarPowerProvider;
        long part = power._measureTicksPerPhrase;
        power._isActivationInputNew = false; // it was for this attack, or the game would use it again once half of the meter is full
        if (_powerWasOn && power.IsStarPowerActive)
        {
            _powerLeft += part;
            return;
        }

        if (power.TickAmount < part) power.TickAmount = part;
        if (!power.IsStarPowerActive) power.ActivateStarPower();
        (_powerLeft, _powerBefore) = (part, power.TickAmount);
    }

    /// <summary>Call this every frame. It ends the Stage Power of an attack.</summary>
    public void SpendPower()
    {
        var power = _config.StarPowerProvider;
        _powerWasOn = power.IsStarPowerActive;
        if (!_powerWasOn) _powerLeft = null;
        var now = power.TickAmount;
        _powerLeft -= Math.Max(0, _powerBefore - now);
        _powerBefore = now;
        if (_powerLeft > 0 || _powerLeft is null) return;
        power.ReleaseStarPower(forced: true);
        power._isActivationInputNew = false;
        (_powerWasOn, _powerLeft) = (false, null);
    }

    /// <summary>This side has no Stage Power, because their phrases are for attacks.</summary>
    public void EmptyPower()
    {
        var power = _config.StarPowerProvider;
        if (power.TickAmount == 0) return;
        var before = power.TickAmount;
        power.TickAmount = 0;
        power.CheckForUnavailable(before, power.IsStarPowerActive);
    }

    /// <summary>The crowd loves the player, whatever they do.</summary>
    public void KeepCrowd()
    {
        FreezeCrowd();
        _config.HealthBar.TickAmount = _config.HealthBar.MaxTicks;
    }

    private void FreezeCrowd()
    {
        var health = _config.HealthBar;
        health.HealthOnNoteHit = health.HealthOnNoteHitSp = health.HealthOnNoteMiss = health.HealthOnOverhit = 0;
    }

    /// <summary>The score, streak and multiplier mean nothing in a battle, and are in the way.</summary>
    public void HideScore()
    {
        const HighwayHudVisibility Never = (HighwayHudVisibility)(1 << 30);
        foreach (var filter in Highway.GetComponentsInChildren<HighwayVisibilityFilter>(true))
        {
            // The game looks at this every frame, and shows a part of the highway if one of these is on in its settings.
            var usual = filter._visibilityFlags;
            if (usual is not (HighwayHudVisibility.Score or HighwayHudVisibility.Streak or HighwayHudVisibility.Messages)) continue;
            filter._visibilityFlags = Never;
            _showScore += () => filter._visibilityFlags = usual;
        }

        if (Highway.GetComponentInChildren<HighwayMultiplierColorizer>() is not { } multiplier || multiplier == null) return;
        multiplier.gameObject.SetActive(false);
        _showScore += () => multiplier.gameObject.SetActive(true);
    }

    /// <summary>Lets the computer play the next note, or leave it out.</summary>
    public void PlayAsBoss(double time, Func<int, bool> misses)
    {
        var next = _logic.NoteIndex;
        if (next == _decidedNote) return;
        var isClose = next < Notes.Count && Notes.TimeOf(next) - time < 0.12;
        var isLeftOut = isClose && misses(Notes.FretsOf(next));
        _config._IsBot_k__BackingField = !isLeftOut;
        if (isClose) _decidedNote = next;
        if (isLeftOut) LeftOut++;
    }

    /// <summary>What the attacks do to the highway and the frets now.</summary>
    public void Suffer(double time)
    {
        _time = time;
        while (State.NoteChanges.TryDequeue(out var change))
        {
            _notes.Change(change);
            if (change.Attack != Attack.DoubleNotes) continue;
            var (from, notes, tails) = (Notes.FirstFrom(change.From), _notes.Renderer.ActiveNotes, _notes.Renderer.ActiveSustains);
            MakeRoom(notes);
            MakeRoom(tails);
            notes._Count_k__BackingField = Drawn(notes).Follow(Notes, from);
            tails._Count_k__BackingField = DrawnTails(tails).Follow(Notes, from);
        }

        var flip = State.Suffers(Attack.LeftyFlip, time);
        if (flip != _isFlipped) Highway.SetLeftyFlip(flip != _isLefty);
        _isFlipped = flip;

        MoveHighway(State.Suffers(Attack.AmpOverload, time) ? (int)(time / ShakeSeconds) % 2 == 0 ? Shake : -Shake : 0f, PushAt(time));

        DeadFrets = GuitarLaneMask.None;
        foreach (var strike in State.Strikes)
        {
            if (!strike.IsOn(time)) continue;
            if (strike.Attack == Attack.BrokenString) DeadFrets |= Fret(strike.Lane);
            if (strike.Attack == Attack.WhammyBar) DeadFrets |= GuitarLaneMask.All & ~GuitarLaneMask.Open;
        }
    }

    /// <summary>The player's own hits and misses, from the start of the song until the battle is over.</summary>
    public (int Hit, int Missed) Count()
    {
        var stats = Controller.EngineControl.GetStats();
        return (stats.NotesHit, stats.NotesMissed);
    }

    /// <summary>The number of the next note to play.</summary>
    public int NextNote => _logic.NoteIndex;

    /// <summary>The song goes on like any other.</summary>
    /// <param name="withScore">The player's score counts again.</param>
    public void Stop(bool withScore)
    {
        HasStopped = true;
        DeadFrets = GuitarLaneMask.None;
        var health = _config.HealthBar;
        (health.HealthOnNoteHit, health.HealthOnNoteHitSp, health.HealthOnNoteMiss, health.HealthOnOverhit) = _crowd;
        if (_isBoss) _config._IsBot_k__BackingField = true;
        if (Highway == null) return;
        if (withScore) _showScore?.Invoke();
        if (_isFlipped) Highway.SetLeftyFlip(_isLefty);
        _isFlipped = false;
        MoveHighway(0f, 0f);
    }

    /// <summary>The game is about to draw its notes. An overloaded amp hides some, which it does with notes that are hit.</summary>
    public void HideNotes(NoteRenderer renderer)
    {
        if (renderer.Pointer != _notes.Renderer.Pointer) return;
        if (HasStopped || !State.Suffers(Attack.AmpOverload, _time))
        {
            _flicker.Stop();
            return;
        }

        foreach (var note in Drawn(renderer.ActiveNotes).All)
        {
            if (DrawnNotes.StateOf(note) != (byte)RenderNoteState.Idle || !_flicker.Hides(DrawnNotes.NumberOf(note), _time)) continue;
            DrawnNotes.SetState(note, (byte)RenderNoteState.Hit);
            _hidden.Add(DrawnNotes.NumberOf(note));
        }
    }

    /// <summary>The notes are drawn. The game may have cleared some away, so they are found by their numbers.</summary>
    public void ShowNotes(NoteRenderer renderer)
    {
        if (_hidden.Count == 0 || renderer.Pointer != _notes.Renderer.Pointer) return;
        foreach (var note in Drawn(renderer.ActiveNotes).All) if (_hidden.Contains(DrawnNotes.NumberOf(note))) DrawnNotes.SetState(note, (byte)RenderNoteState.Idle);
        _hidden.Clear();
    }

    private static DrawnNotes Drawn(ManagedList<RenderNote> list)
    {
        if (Unsafe.SizeOf<RenderNote>() != DrawnNotes.Size) throw new InvalidOperationException("The way the game draws notes has changed.");
        return new DrawnNotes(Contents(list._buffer), list.Count, list._buffer.Length);
    }

    private static DrawnTails DrawnTails(ManagedList<RenderSustain> list)
    {
        if (Unsafe.SizeOf<RenderSustain>() != Play.DrawnTails.Size) throw new InvalidOperationException("The way the game draws held notes has changed.");
        return new DrawnTails(Contents(list._buffer), list.Count, list._buffer.Length);
    }

    /// <summary>Twice as much as there is now, as the game does it itself when a list is full.</summary>
    private static void MakeRoom<T>(ManagedList<T> list) where T : unmanaged
    {
        var (old, count) = (list._buffer, list.Count);
        if (count * 2 <= old.Length) return;
        var bigger = new Il2CppStructArray<T>(count * 2);
        var bytes = new byte[count * Unsafe.SizeOf<T>()];
        Marshal.Copy(Contents(old), bytes, 0, bytes.Length);
        Marshal.Copy(bytes, 0, Contents(bigger), bytes.Length);
        list._buffer = bigger;
    }

    /// <summary>What is in an array of the game comes after its head.</summary>
    private static IntPtr Contents(Il2CppObjectBase array) => IntPtr.Add(array.Pointer, 4 * IntPtr.Size);

    private static GuitarLaneMask Fret(int lane) => (GuitarLaneMask)((int)GuitarLaneMask.Green << lane);

    /// <summary>An attack that hits knocks the highway aside, away from the one who sent it.</summary>
    private float PushAt(double time)
    {
        var age = (float)(time - State.HitAt);
        var part = age is >= 0f and < 2f * PushSeconds ? 1f - Math.Abs(age / PushSeconds - 1f) : 0f;
        return part * (IsLeft ? Push : -Push);
    }

    /// <summary>What is moved is the camera, so that everything on the highway goes along.</summary>
    private void MoveHighway(float up, float aside)
    {
        var isMoved = up != 0f || aside != 0f;
        if (!isMoved && _cameraPlace is null) return;
        var camera = Highway.Camera.Camera.transform;
        var place = _cameraPlace ??= camera.localPosition;
        camera.localPosition = place + new Vector3(aside, up, 0f);
        if (!isMoved) _cameraPlace = null;
    }
}
