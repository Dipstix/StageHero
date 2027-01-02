using Cysharp.Threading.Tasks;
using Il2CppInterop.Runtime;
using RebirthClient.Common;
using RebirthClient.Common.Loading;
using RebirthClient.Common.Localization;
using RebirthClient.Common.Menu.Dialogs;
using RebirthClient.Common.Players;
using RebirthClient.Common.Song;
using RebirthClient.Gameplay;
using RebirthClient.Gameplay.Controllers;
using RebirthClient.Venues.Common;
using RebirthCommon.Engine;
using RebirthCommon.Engine.Guitar;
using RebirthCommon.Info;
using RebirthCommon.Parsing;
using RebirthCommon.Parsing.Guitar;
using StageHero.Careers;
using StageHero.Characters;
using StageHero.Looks;
using StageHero.Songs;
using UnityEngine;
using Object = UnityEngine.Object;

namespace StageHero.Play;

/// <summary>Starts songs, and keeps them out of Stage Tour's saves and off its leaderboards.</summary>
/// <remarks>
/// The game sends a score only if the player was logged in while the song was being set up, and saves a result only if
/// the band allows it. The mod turns both off for its own songs, and leaves the song if that did not work. The player's
/// difficulty is part of their Stage Tour profile, but the game reads it only during that same set-up, so it is changed
/// for that moment and put straight back.
/// </remarks>
internal sealed class SongPlayer
{
    /// <summary>In seconds. A fret that is still down from the menu does not skip the intro.</summary>
    private const double SkipDelay = 0.4;

    // In the order the career visits them, with the kind of place where the name does not say it.
    private static readonly (VenueIndex Venue, string Kind)[] VenueOrder =
    {
        (VenueIndex.GibsonGarage, ""), (VenueIndex.Skatepark, " (skatepark)"), (VenueIndex.DiveBar, " (bar)"), (VenueIndex.SteelAndSound, " (docks)"),
        (VenueIndex.Cathedral, " (cathedral)"), (VenueIndex.Arena, ""), (VenueIndex.ArenaExt, ""),
    };

    private readonly SongRun _run = new();
    private readonly BossActs _acts = new();
    private readonly Dictionary<(string Song, Level Level), int> _losses = new(); // until the game closes
    private Action? _giveBack;
    private Action? _beginAsUsual;
    private bool _showFailed;
    private bool _hasGivenUp; // the crowd, in this song
    private readonly CheatsInSong _cheats = new();
    private double _shownFor;
    private double _lastFrame;
    private double _canSkipFrom;
    private bool _greenIsUnreadable;
    private bool _greenWasDown;
    private Shot? _lastHit;
    private bool _protected;
    private GameplayManager? _gameplay;
    private bool _notesAreUnreadable;
    private bool _bossFailed;
    private bool _bossHasNotes;
    private (EndMoment? Moment, bool IsCounted) _earlyWin;

    public SongPlayer()
    {
        Guitars.Lost = () =>
        {
            var lost = (_run.Choice!.Song.Id, _run.Choice.Level);
            _losses[lost] = _losses.GetValueOrDefault(lost) + 1;
            BattleLost?.Invoke(_run.Choice);
        };
        Guitars.WonEarly = () => _earlyWin = (CountSong(_gameplay!), true);
    }

    /// <summary>A song the mod started is being loaded, played or shown on the results screen.</summary>
    public bool Active => _run.Choice is not null;

    /// <summary>The song is still loading over the menu.</summary>
    public bool Starting => _run.Starting;

    /// <summary>
    /// Called when the player has played the last note of a song from the list or gives up after failing, but not when they
    /// quit before that. A battle can be won earlier, and then it is called at that moment. Without a SongEnd if that could not be read. Returns what to show on stage.
    /// </summary>
    public Func<SongChoice, SongEnd?, EndMoment?>? SongEnded { get; set; }

    /// <summary>Called once when the crowd gives up, with how much of the song was played by then, from 0 to 1. Not for a lost battle.</summary>
    public Action<SongChoice, double>? SongFailedAt { get; set; }

    /// <summary>Called when the player has lost a guitar battle. They can still try again from the stage.</summary>
    public Action<SongChoice>? BattleLost { get; set; }

    /// <summary>Called when a boss is about to be introduced. That does not happen when the player tries again from the stage.</summary>
    public Action<SongChoice>? BossMet { get; set; }

    /// <summary>What the boss of this song says if the player loses, with their name, or null.</summary>
    public (string Boss, string Words)? LastWord => _run.Choice is { LastWord: { } words } choice && (choice.Boss?.Name ?? choice.Rival?.Name) is { } boss ? (boss, words) : null;

    /// <summary>The boss on stage, if there can be one.</summary>
    public IBossOnStage? Stage { get; set; }

    /// <summary>How the boss is introduced before the song.</summary>
    public BossIntro Intro { get; } = new();

    /// <summary>For how many seconds that has been on, or null if it is not.</summary>
    public double? IntroAge => Active && GameScenes.InSong && _gameplay != null && _gameplay._songStarted ? Intro.AgeAt(_gameplay.SongTime.ToSeconds()) : null;

    /// <summary>The moment on stage at the end of the song.</summary>
    public Finale Finale { get; } = new();

    /// <summary>The boss of this song, from the moment it is set up.</summary>
    public BossBattle? Battle { get; private set; }

    /// <summary>Whoever plays this song, from the moment it is set up.</summary>
    public Profile? Profile { get; private set; }

    /// <summary>The guitar battle of this song.</summary>
    public BattleStage Guitars { get; } = new();

    /// <summary>Who plays in this song, or null for the same people as always.</summary>
    public Cast? Cast { get; private set; }

    /// <summary>Gives everyone on stage their role, or null if the game does not let the mod do that.</summary>
    public Casting? Casting { get; set; }

    /// <summary>Takes away what is left of the boss that the player was on stage, or null if the game does not let them be one.</summary>
    public Action? ClearPlayersBoss { get; set; }

    /// <summary>The same for the guitar of a boss that the player had.</summary>
    public Action? ClearPlayersGuitar { get; set; }

    /// <summary>The boss whose guitar the player has from the shop, or null.</summary>
    public Func<string?> WornGuitar { get; set; } = () => null;

    /// <summary>What the highways look like, or null if that is always the game's own.</summary>
    public LanesOnStage? Lanes { get; set; }

    /// <summary>What the player has turned on. It is asked for at the start of each song.</summary>
    public Func<Cheats> WantedCheats { get; set; } = () => Cheats.None;

    /// <summary>What is on in this song.</summary>
    public Cheats CheatsNow => _cheats.Now;

    /// <summary>All of the band is there, and the song counts in.</summary>
    public bool HasStarted => _gameplay != null && _gameplay._songStarted;

    /// <summary>The player has paused the song, so the game's own menu is up.</summary>
    public bool IsPaused => _gameplay != null && _gameplay.Paused;

    /// <summary>Everything the game draws over the stage: the notes, the scores and its menus.</summary>
    public Canvas? Hud => _gameplay != null ? _gameplay.GetComponent<Canvas>() : null;

    public static bool HasPlayer => GlobalVariables.Players.ActivePlayerCount > 0;

    public static bool VenuesAreOff => GlobalVariables.SettingsManager.Container.DisableVenues;

    public static IReadOnlyList<Venue> Venues() => VenueOrder.Select(place => new Venue((byte)place.Venue, Localize.ToLocalizedName(place.Venue) + place.Kind)).ToList();

    /// <summary>The difficulty the player last used, or the nearest one a career can be played on.</summary>
    public static Level PlayersLevel() =>
        (Level)Math.Clamp((int)GlobalVariables.Players.GetFirstValidPlayer().Profile.Difficulty - (int)Difficulty.Easy, (int)Level.Easy, (int)Level.Expert);

    public static GameState ReadState()
    {
        var players = GlobalVariables.Players;
        var count = players.ActivePlayerCount;
        return new GameState(
            GameScenes.InMenu, GlobalVariables.LoadingManager.IsLoading, Object.FindAnyObjectByType<DialogManager>() is { IsDialogOpen: true }, GlobalVariables.Social.IsInRoom,
            count, count > 0 && players.GetFirstValidPlayer().Profile.Instrument == Instrument.FiveFretGuitar);
    }

    /// <summary>Starts one song or a playlist the way the game's own difficulty screen does.</summary>
    public static void StartInGame(SongSelection songs, VenueIndex venue)
    {
        var routines = new Il2CppSystem.Collections.Generic.List<ILoadingRoutine>();
        LoadingRoutineHelpers.EnqueueGameplayScene(routines, new GameplayParameters(IL2CPP.il2cpp_object_new(Il2CppClassPointerStore<GameplayParameters>.NativeClassPtr)) // new() would be ambiguous
        {
            Type = GameplayType.Quickplay,
            Venue = venue,
            SongSelection = songs,
            SpeedPercentage = 100,
        });
        GlobalVariables.LoadingManager.UnloadSceneAndLoad(routines.Cast<Il2CppSystem.Collections.Generic.IEnumerable<ILoadingRoutine>>()).Forget();
    }

    /// <summary>Starts a song that belongs to a career.</summary>
    public void Start(SongChoice choice, double now, Cast? cast = null)
    {
        var song = new SongSelection(GlobalVariables.Songs.Cache[choice.Song.Id]);

        _protected = false;
        Battle = null;
        Guitars.Reset();
        Finale.Reset();
        Intro.Forget();
        Cast = cast;
        Lanes?.Begin(choice.Figure);
        _run.Start(choice, now);
        StartInGame(song, (VenueIndex)choice.Venue.Id);
        Plugin.Logger.LogInfo($"Starting '{choice.Song.Title}' on {choice.Level} at {choice.Venue.Name}. It will not count in Stage Tour's saves or leaderboards.");
    }

    public RunChange Update(double now)
    {
        if (!Active) return RunChange.None;
        GiveBack(); // normally already done
        if (_run.MustLeave(GameScenes.InSong, _protected))
        {
            Object.FindAnyObjectByType<GameplayManager>().QuitSong(false);
            _run.WillEndAs(RunChange.Unprotected);
            Plugin.Logger.LogError("Stage Hero is leaving this song, because it could not keep it out of Stage Tour's saves and leaderboards. A game update may have changed how songs start.");
        }

        if (GameScenes.InSong && _gameplay != null)
        {
            _cheats.Update(this, PlayerPart(_gameplay), BossPart(_gameplay), mayHide: _run.Choice!.Boss is null && _run.Choice.Rival is null); // before the boss, who only speeds up notes that are slower
            UpdateFinale(_gameplay, now);
            TryShow(() => UpdateStage(_gameplay, now));
            Lanes?.Update(_gameplay, Guitars.IsBoss);
        }
        else if (GameScenes.InResults)
        {
            Lanes?.LeaveStage(); // the band is still there, and its hands would burn on as they were at the last note
            TryShow(() =>
            {
                _shownFor += now - _lastFrame;
                _lastFrame = now;
                Stage?.UpdateInResults(_shownFor);
            });
        }

        var change = _run.Update(GameScenes.InMenu, GlobalVariables.LoadingManager.IsLoading, now);
        if (change != RunChange.None)
        {
            Guitars.Reset();
            TryShow(BeginAsUsual);
            Want(null);
            ClearPlayersBoss?.Invoke();
            ClearPlayersGuitar?.Invoke();
            Lanes?.Clear();
        }

        return change;
    }

    /// <summary>The game is about to set up a song the mod started, for the first time or after a restart.</summary>
    public void BeforeSetUp()
    {
        _protected = false;
        _gameplay = null;
        _hasGivenUp = false;
        Battle = null;
        _earlyWin = default;
        Guitars.Reset(); // after a restart
        Finale.Reset();
        Lanes?.Forget();

        var server = GlobalVariables.GameServer;
        var loggedIn = server.IsLoggedIn;
        _giveBack = () => server.IsLoggedIn = loggedIn;
        server.IsLoggedIn = false;

        _cheats.Begin(WantedCheats());
        var profile = GlobalVariables.Players.GetFirstValidPlayer().Profile; // the boss of a guitar battle joins later, and can come before the player
        Profile = profile; // before anything asks who the player is
        Casting?.Begin(profile.Pointer);
        var difficulty = profile._difficulty;
        _giveBack += () => profile._difficulty = difficulty;
        profile._difficulty = InGame(_run.Choice!.Level);

        _acts.Reset();
        TryShow(BeginAsUsual);
        TryShow(() =>
        {
            if (!Intro.Begin(_run.Choice.Intro)) return;
            BeginEarlier();
            BossMet?.Invoke(_run.Choice);
        });
        Want(_run.Choice.Figure);
        _bossHasNotes = false;
        if (_run.Choice.Boss is { } boss) TryBoss(() =>
        {
            if (BossBattle.ChangeNotes(profile, boss) is not { } undo) return;
            _giveBack += undo;
            _bossHasNotes = true;
        });
        if (_run.Choice.Boss is { Contender: not null } contender) Guitars.Join(contender.Name, playsLead: true, profile);
        if (_run.Choice.Rival is { } rival) Guitars.Join(rival.Name, playsLead: false, profile);
    }

    /// <summary>The game could not load or set up the song, and is on its way back to the menu.</summary>
    public void SongFailed() => _run.WillEndAs(RunChange.FailedToStart);

    public void AfterSetUp(GameplayManager gameplay)
    {
        GiveBack();

        // When the set-up fails, the game switches this off and goes back to the menu by itself.
        if (!gameplay.enabled)
        {
            Guitars.SendBossAway();
            SongFailed();
            return;
        }

        // Check the results instead of trusting the steps. The game creates the token when it starts sending a score.
        gameplay._band.DisableSaves();
        _protected = gameplay._band.SaveAllowance == StatSaveAllowance.CompletelyDisabled && gameplay._trackerToken is null;
        _gameplay = gameplay;
        if (_run.Choice!.Boss is { } boss) TryBoss(() => Battle = new BossBattle(gameplay, boss, _run.Choice.Level, () => PlayerPart(gameplay), () => BossPart(gameplay), isKnown: Intro.Card is not null || _losses.GetValueOrDefault((_run.Choice.Song.Id, _run.Choice.Level)) > 0));
        var level = _run.Choice.Level;
        if (_run.Choice is { Boss: { Contender: not null } contender }) Guitars.Begin(guest => new ShowdownBattle(gameplay, guest, contender, level, () => Battle?.Turn, _losses.GetValueOrDefault((_run.Choice.Song.Id, level))));
        if (_run.Choice.Rival is { } rival) Guitars.Begin(guest => new DuelBattle(gameplay, guest, rival, level));
    }

    /// <summary>The game wants to go to its results screen, and can ask more than once.</summary>
    public bool MayFinish(GameplayManager gameplay)
    {
        if (!Guitars.MaySongEnd()) return false;
        var now = Time.unscaledTimeAsDouble;
        if (!Finale.HasBegun) EndSong(gameplay, now);
        if (!Finale.MayFinish(now)) return false;
        Guitars.SendBossAway(); // the results are the player's own
        return true;
    }

    private void UpdateFinale(GameplayManager gameplay, double now)
    {
        if (!Finale.HasBegun && !_notesAreUnreadable && !Guitars.HoldsTheSong && LastNoteIsOver(gameplay)) EndSong(gameplay, now);
        if (Battle is { } battle) TryBoss(Finale.HasBegun || Guitars.Battle is ShowdownBattle { HasStopped: true, Result: not DuelResult.None } ? battle.Stop : () => battle.Update(crowdIsShared: Guitars.Battle is { HasStopped: false }, isDecided: Guitars.Battle is ShowdownBattle { Result: not DuelResult.None }, hasAttack: Guitars.Battle is ShowdownBattle { Rules.Player.Held.Count: > 0 }, isUnderAttack: Guitars.Battle?.Sides?.Player.State.Strikes.Count > 0));
        if (Guitars.Battle is { Result: DuelResult.Won }) _losses.Remove((_run.Choice!.Song.Id, _run.Choice.Level));
        Guitars.Update(gameplay, Finale.HasBegun);
        Finale.Tick(now, gameplay.Paused);
        if (Finale.HasBegun && !gameplay.Paused && GreenHurries(gameplay)) Finale.Hurry(now); // asked from the start, so that a fret that is still held does not count
        if (Finale.LetsGameGoOn(now)) gameplay.FinishSong();
    }

    /// <summary>Lets the boss be introduced, and act on what happens in the battle.</summary>
    private void UpdateStage(GameplayManager gameplay, double now)
    {
        if (gameplay._songStarted) BeginAsUsual();
        var passed = now - _lastFrame;
        _lastFrame = now;
        if (gameplay.Paused)
        {
            _canSkipFrom = _shownFor + SkipDelay;
            Stage?.Update(_shownFor); // holds a boss who is down where they are
            return;
        }

        _shownFor += passed; // without the pauses, so that nothing on stage ends during one
        if (IntroAge is null) _canSkipFrom = _shownFor + SkipDelay;
        else if (GreenIsPressed(gameplay) && _shownFor >= _canSkipFrom)
        {
            Intro.Skip();
            Stage?.Rest();
            gameplay._songPlayer.SetRelativeInputTime(Microseconds.FromSeconds(BossIntro.UsualStart));
        }

        var battle = Guitars.Battle;
        if (battle?.LastPart is not null) Stage?.Rest(); // the player is on their own now
        if (battle?.LastShot is { ByPlayer: true } hit && hit != _lastHit) Stage?.Jolt(_shownFor + Duel.BoltSeconds);
        _lastHit = battle?.LastShot;
        if (_acts.Next(gameplay.SongTime.ToSeconds(), IntroAge, battle?.LastShot, battle?.Result ?? DuelResult.None, battle?.LastLead, mayShowOff: battle is { HasStopped: false, IsLostCause: false } && !Finale.HasBegun) is { } act) Stage?.Act(act, _shownFor);
        Stage?.Update(_shownFor);
    }

    /// <summary>Also after the acts have failed, so that a boss is never left on stage in a song without one.</summary>
    private void Want(string? figure)
    {
        try { Stage?.Want(figure); }
        catch (Exception error)
        {
            Stage = null;
            Plugin.Logger.LogError($"There are no bosses on stage until the game is restarted. Their songs can still be played. {error}");
        }
    }

    /// <summary>The intro and the acts are only for the eye, so a song goes on without them.</summary>
    private void TryShow(Action action)
    {
        if (_showFailed) return;
        try { action(); }
        catch (Exception error)
        {
            _showFailed = true;
            Intro.Forget();
            Plugin.Logger.LogError($"The bosses are not introduced and do not act until the game is restarted. Their songs can still be played. {error}");
            try { _beginAsUsual?.Invoke(); }
            catch (Exception another) { Plugin.Logger.LogError($"The start of the songs could not be put back. {another}"); }
            try { Stage?.Rest(); }
            catch (Exception another) { Plugin.Logger.LogError($"The boss could not go back to playing. {another}"); }
        }
    }

    /// <summary>The player has just pressed green, on the guitar that they play with.</summary>
    private bool GreenHurries(GameplayManager gameplay)
    {
        if (_greenIsUnreadable) return false;
        try { return GreenIsPressed(gameplay); }
        catch (Exception error)
        {
            _greenIsUnreadable = true;
            Plugin.Logger.LogWarning($"The end of a song cannot be hurried with green, so it takes the time that it takes. {error}");
            return false;
        }
    }

    private bool GreenIsPressed(GameplayManager gameplay)
    {
        var isDown = PlayerPart(gameplay)?.TryCast<FiveFretController>() is { } player && (player._engine._hitLogic.Cast<GuitarHitLogic>()._buttonMask & GuitarLaneMask.Green) != 0;
        var wasDown = _greenWasDown;
        _greenWasDown = isDown;
        return isDown && !wasDown;
    }

    /// <summary>The start of a song is the same for all of the game, so it only is another one while a boss's song is set up.</summary>
    private void BeginEarlier()
    {
        var start = EngineConfig.START_TIME;
        _beginAsUsual = () => EngineConfig.START_TIME = start;
        EngineConfig.START_TIME = Microseconds.FromSeconds(BossIntro.Start);
    }

    private void BeginAsUsual()
    {
        _beginAsUsual?.Invoke();
        _beginAsUsual = null;
    }

    /// <summary>Without its boss a song can still be played and passed.</summary>
    private void TryBoss(Action action)
    {
        if (_bossFailed) return;
        try { action(); }
        catch (Exception error)
        {
            StopBosses();
            Plugin.Logger.LogError($"The boss battles failed and are off until the game is restarted. Boss songs can still be played. {error}");
        }
    }

    /// <summary>Something about the bosses does not work, so there are none until the game is restarted.</summary>
    public void StopBosses()
    {
        _bossFailed = true;
        try { Battle?.Stop(); }
        catch (Exception error) { Plugin.Logger.LogError($"The boss could not be stopped. {error}"); }
        Battle = null;
    }

    /// <summary>
    /// The player's part is over, also a last note that is held. The song itself can go on for a while. Practice repeats, so
    /// it has no last note. If this cannot be read, the moment comes when the game ends the song.
    /// </summary>
    private bool LastNoteIsOver(GameplayManager gameplay)
    {
        try
        {
            if (gameplay.IsPracticeMode || PlayerPart(gameplay) is not { } controller) return false;
            var part = controller.EngineControl;
            var nothingLeft = part is not null && part.NoteCount > 0 && part.NoteIndex >= part.NoteCount && part.GetStats().PendingScore == 0;
            return Finale.LastNoteIsOver(nothingLeft, gameplay.SongTime.ToSeconds());
        }
        catch (Exception error)
        {
            _notesAreUnreadable = true;
            Plugin.Logger.LogError($"Stage Hero cannot see when the last note is over, so it waits for the end of each song. {error}");
            return false;
        }
    }

    /// <summary>What the player plays, and not the boss of a guitar battle.</summary>
    private PlayerController? PlayerPart(GameplayManager gameplay) => Part(gameplay, ofBoss: false);

    private PlayerController? BossPart(GameplayManager gameplay) => Part(gameplay, ofBoss: true);

    private PlayerController? Part(GameplayManager gameplay, bool ofBoss)
    {
        for (var i = 0; i < gameplay._controllers.Count; i++) if (Guitars.IsBoss(gameplay._controllers[i].Player) == ofBoss) return gameplay._controllers[i];
        return null;
    }

    /// <summary>Counts the song now, so that what the player is told on stage is true even if they quit before the results screen.</summary>
    private void EndSong(GameplayManager gameplay, double now)
    {
        Finale.Begin(null, now); // first, so that an error below cannot make this happen again
        Finale.Begin(_earlyWin.IsCounted ? _earlyWin.Moment : CountSong(gameplay), now);
    }

    private EndMoment? CountSong(GameplayManager gameplay)
    {
        // The player must hear that a song does not count, also if a game update has changed the results.
        SongEnd? end = null;
        try { end = ReadEnd(gameplay, InGame(_run.Choice!.Level)); }
        catch (Exception error) { Plugin.Logger.LogError($"Stage Hero could not read how this song went, so it does not count. {error}"); }
        return SongEnded?.Invoke(_run.Choice!, end);
    }

    private SongEnd ReadEnd(GameplayManager gameplay, Difficulty chosen)
    {
        var results = gameplay._band.CreateResultStats();
        var boss = Guitars.HasBoss ? BossIn(gameplay, results.Players.Count) : -1;
        var player = results.Players.Where((_, i) => i != boss).FirstOrDefault(player => player.Instrument == Instrument.FiveFretGuitar);
        if (Guitars.Battle is ShowdownBattle showdown) showdown.PlayerStars = (int)(player?.Stars ?? 0);
        var parameters = gameplay._gameplayParameters;
        return new PlayedSong(
            results.Players.Select((each, i) => new PlayedPart(each.Instrument == Instrument.FiveFretGuitar, each.Difficulty == chosen, IsBoss: i == boss)).ToList(),
            HasFailed: results.Failed, HasFailedBefore: gameplay._hasBandFailedPreviously, IsPractice: parameters.Type != GameplayType.Quickplay,
            IsByBot: (PlayerPart(gameplay)?.Player.Profile ?? Profile!).IsBot, parameters.SpeedPercentage, (int)results.BandStars)
        {
            WithBoss = Guitars.HasBoss,
            HasLostBattle = Guitars.IsLost,
            Numbers = ReadNumbers(gameplay),
            HadHelp = _cheats.Now.HelpsPlayer,
            HadNoFail = NoFail.IsOn && !Guitars.IsLost, // a lost battle is not up to the crowd
            Battle = Guitars.Battle is { } duel ? (duel.Result == DuelResult.Won, duel.Stars) : null,
        }.ToEnd(HadBossNotes);

        // If this cannot be read, the player gets the benefit of the doubt.
        bool HadBossNotes()
        {
            var had = true;
            if (_bossHasNotes) TryBoss(() => had = BossBattle.HadNotes(player!, _run.Choice!.Boss!));
            return had;
        }
    }

    /// <summary>Only achievements and the sign of a full combo ask for this, so a song counts also if it cannot be read.</summary>
    private SongNumbers ReadNumbers(GameplayManager gameplay)
    {
        try
        {
            if (PlayerPart(gameplay) is not { EngineControl: { } part } player || part.GetStats() is not { } stats) return default;
            return new(stats.Score, stats.MaxStreak, stats.NotesHit, stats.NotesMissed, stats.Overstrums, stats.PowerActivations, player.Player.Profile.LeftyFlip) { HasNotesLeft = part.NoteIndex < part.NoteCount, IsOneStreak = stats.FullCombo };
        }
        catch (Exception error)
        {
            Plugin.Logger.LogWarning($"Stage Hero cannot see how many notes and points there were in this song. {error}");
            return default;
        }
    }

    /// <summary>The fail menu has come up. The player can still try again from there, so this is not the end of the song.</summary>
    public void CrowdGaveUp()
    {
        if (_hasGivenUp || _gameplay == null || _gameplay.IsPracticeMode || Guitars.IsLost || PlayerPart(_gameplay)?.EngineControl is not { NoteCount: > 0 } part) return;
        _hasGivenUp = true;
        SongFailedAt?.Invoke(_run.Choice!, Math.Clamp(part.NoteIndex / (double)part.NoteCount, 0, 1));
    }

    /// <summary>The place of the boss among the results, which are in the order of the players on stage, or -1.</summary>
    private int BossIn(GameplayManager gameplay, int results)
    {
        for (var i = 0; i < gameplay._controllers.Count && gameplay._controllers.Count == results; i++) if (Guitars.IsBoss(gameplay._controllers[i].Player)) return i;
        return -1;
    }

    public static Difficulty InGame(Level level) => level switch
    {
        Level.Easy => Difficulty.Easy,
        Level.Medium => Difficulty.Medium,
        Level.Hard => Difficulty.Hard,
        _ => Difficulty.Expert,
    };

    private void GiveBack()
    {
        var giveBack = _giveBack;
        _giveBack = null;
        foreach (var step in giveBack?.GetInvocationList().Cast<Action>() ?? Array.Empty<Action>())
        {
            try { step(); }
            catch (Exception error) { Plugin.Logger.LogError($"Stage Hero could not give back something it had changed for a song. {error}"); }
        }
    }
}
