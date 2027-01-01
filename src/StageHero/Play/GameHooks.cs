using System.Runtime.CompilerServices;
using RebirthClient.Common.Achievements;
using RebirthClient.Common.Input;
using RebirthClient.Common.Visuals.Highway;
using RebirthClient.Gameplay;
using RebirthClient.Gameplay.Menu;
using RebirthCommon.Engine.Guitar;
using UnityEngine.InputSystem;
using InputManager = RebirthClient.Common.Input.InputManager;

namespace StageHero.Play;

using StageHero.Songs; // in here because the game has a namespace called Song, which would win over ours

/// <summary>
/// The places where the mod steps into the game's own code. Every hook leaves the game alone unless the mod has the menu
/// or started the song. An error in a hook would make the game skip its own code, so none is let out.
/// </summary>
/// <remarks>
/// Errors cannot pass from a hooked method back to the game code that called it. So a song is hooked at Awake, which
/// handles its own errors, and not at the SpawnPlayers step inside it, which leaves that to Awake.
/// </remarks>
internal static class GameHooks
{
    private static SongPlayer? _player;
    private static bool _isCustomSong;

    /// <summary>Gets each menu button first, and says whether to keep it from the game.</summary>
    public static Func<int, MenuButton, MenuPhase, bool>? MenuInput { get; set; }

    /// <summary>Why the mod stopped getting menu buttons.</summary>
    public static Exception? MenuInputError { get; private set; }

    /// <summary>The game could not load or set up a song, and goes back to the menu by itself.</summary>
    public static Action? SongFailed { get; set; }

    /// <summary>Keeps the place of a player whose guitar drops out.</summary>
    public static Guitar.Reconnect? Reconnect { get; set; }

    /// <summary>The keys the mod uses itself.</summary>
    public static IReadOnlyList<Hotkey> Keys { get; set; } = Array.Empty<Hotkey>();

    /// <summary>Throws if the game no longer has one of the places that the careers need, for example after an update. If one is missing that only the guitar battles, the figures of the bosses or the picked characters need, only those are off.</summary>
    public static void Apply(SongPlayer player)
    {
        Hooking.HookAll(Plugin.Id, typeof(GameHooks), hook =>
        {
            hook(typeof(InputManager), "SendMenuInput", nameof(OnMenuInput), null);
            hook(typeof(InputManager), "JoinPlayer", nameof(BeforeJoinPlayer), nameof(AfterJoinPlayer));
            hook(typeof(GameplayManager), "Awake", nameof(BeforeSetUp), nameof(AfterSetUp));
            hook(typeof(GameplayManager), "Awake", null, nameof(RememberSong));
            hook(typeof(GameplayManager), "QuitSong", nameof(NoticeFailure), null);
            hook(typeof(GameplayManager), "FinishSong", nameof(MayFinishSong), null);
            hook(typeof(GameplayManager), "UpdateSectionStats", nameof(UnlessCareerSong), null);
            hook(typeof(GameplayAnalyticsReporter), "TrySubmit", nameof(UnlessModSong), null);

            // The game can complete an achievement in the middle of a song, whether the song may be saved or not. It does
            // all of that through these three.
            hook(typeof(CheckboxAchievement), "MarkCompletion", nameof(UnlessModSong), null);
            hook(typeof(CountedAchievement), "set_Progression", nameof(UnlessModSong), null);
            hook(typeof(SongTrackingAchievement), "AddSong", nameof(UnlessModSong), null);
        });
        _player = player;
        HookBattles(player);
        try { HookFigures(player); }
        catch (Exception error) { Plugin.Logger.LogError($"The bosses will not be on stage, because they do not fit this version of the game. {error}"); }
        try { HookCharacters(player); }
        catch (Exception error) { Plugin.Logger.LogError($"You cannot pick a character for a campaign, because that does not fit this version of the game. {error}"); }
        try { HookBossAsPlayer(player); }
        catch (Exception error) { Plugin.Logger.LogError($"You cannot pick a boss that you have beaten, because that does not fit this version of the game. {error}"); }
        try { HookMoves(player); }
        catch (Exception error) { Plugin.Logger.LogWarning($"The band can be seen jumping in a long shot, because our moves do not fit this version of the game. {error}"); }
        try { Hooking.HookAll($"{Plugin.Id}.fails", typeof(GameHooks), hook => hook(typeof(FailMenu), "OnEnable", null, nameof(AfterFailMenu))); }
        catch (Exception error) { Plugin.Logger.LogWarning($"The achievements do not notice a failed song, because that does not fit this version of the game. {error}"); }
        try { HookHits(); }
        catch (Exception error) { Plugin.Logger.LogError($"Our lanes do not notice the notes that you hit, because that does not fit this version of the game. {error}"); }
        try { HookGuitar(player); }
        catch (Exception error) { Plugin.Logger.LogError($"You cannot play the guitar of a boss, because that does not fit this version of the game. {error}"); }
        try { HookHands(player); }
        catch (Exception error) { Plugin.Logger.LogWarning($"The hands on stage do not burn during a long streak, because that does not fit this version of the game. {error}"); }
    }

    /// <summary>On its own, so that a part of the game that it needs is only looked for in here.</summary>
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static void HookFigures(SongPlayer player) => BossOnStage.Apply(player);

    /// <inheritdoc cref="HookFigures"/>
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static void HookCharacters(SongPlayer player) => Characters.CharacterOnStage.Apply(player);

    /// <inheritdoc cref="HookFigures"/>
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static void HookBossAsPlayer(SongPlayer player) => Characters.BossAsPlayer.Apply(player);

    /// <inheritdoc cref="HookFigures"/>
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static void HookMoves(SongPlayer player) => BandMoves.Apply(() => player.Active);

    /// <inheritdoc cref="HookFigures"/>
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static void HookHits() => Looks.HitWatch.Apply();

    /// <inheritdoc cref="HookFigures"/>
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static void HookGuitar(SongPlayer player) => Characters.GuitarOnStage.Apply(player);

    /// <inheritdoc cref="HookFigures"/>
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static void HookHands(SongPlayer player) => Characters.HandsOnStage.Apply(player);

    private static void HookBattles(SongPlayer player)
    {
        try
        {
            Hooking.HookAll($"{Plugin.Id}.battles", typeof(GameHooks), hook =>
            {
                hook(typeof(GuitarHitLogic), "UpdateHitLogic", nameof(BeforeHits), null);
                hook(typeof(NoteRenderer), "HighwayLateUpdate", nameof(BeforeNotes), nameof(AfterNotes));
                hook(typeof(FailMenu), "Quit", nameof(BeforeQuit), null);
            });
        }
        catch (Exception error)
        {
            player.Guitars.TurnOff();
            Plugin.Logger.LogError($"The guitar battles are off, because they do not fit this version of the game. Their songs can still be played. {error}");
        }
    }

    private static bool OnMenuInput(int playerIndex, MenuAction action, MenuInputState state)
    {
        if (_player?.Guitars.IsBoss(playerIndex) == true) return false; // the player has pressed it, and gets it too
        try { return MenuInput?.Invoke(playerIndex, (MenuButton)action, (MenuPhase)state) != true; }
        catch (Exception error)
        {
            MenuInput = null;
            MenuInputError = error;
            return true;
        }
    }

    /// <summary>On the title screen any key joins its keyboard as the player, in place of the guitar. The mod's own keys must not. And in a battle, the boss must not get it.</summary>
    private static bool BeforeJoinPlayer(InputManager __instance, InputDevice device)
    {
        try { return (device.TryCast<Keyboard>() is null || !Keys.Any(key => key.IsDown)) && _player?.Guitars.LetsJoin(__instance, device) != false && Reconnect?.MayJoin(__instance, device) != false; }
        catch (Exception error)
        {
            Plugin.Logger.LogError($"Stage Hero could not check who is joining. {error}");
            return true;
        }
    }

    private static void AfterJoinPlayer(InputManager __instance)
    {
        try { _player?.Guitars.AfterJoin(__instance); }
        catch (Exception error) { Plugin.Logger.LogError($"The boss still has a device of somebody else. {error}"); }
    }

    private static void BeforeSetUp() => Run(player => player.BeforeSetUp());

    private static void AfterSetUp(GameplayManager __instance) => Run(player => player.AfterSetUp(__instance));

    /// <summary>The game does this many times a frame, also in songs that are not ours.</summary>
    private static void BeforeHits(GuitarHitLogic __instance)
    {
        if (_player?.Guitars is { Battle: not null } stage) stage.InBattle(battle => battle.BeforeHits(__instance));
    }

    private static void BeforeNotes(NoteRenderer __instance)
    {
        if (_player?.Guitars is { Battle: not null } stage) stage.InBattle(battle => battle.BeforeNotes(__instance));
    }

    private static void AfterNotes(NoteRenderer __instance)
    {
        if (_player?.Guitars is { Battle: not null } stage) stage.InBattle(battle => battle.AfterNotes(__instance), always: true);
    }

    private static void AfterFailMenu() => Run(player => player.CrowdGaveUp());

    private static void BeforeQuit() => Run(player => player.Guitars.GiveUp());

    /// <summary>The song is over. The game goes to its results screen, unless the mod still shows something on stage.</summary>
    private static bool MayFinishSong(GameplayManager __instance)
    {
        var may = true;
        // Already done during set-up. This is in case the game allowed saving again during the song, and it stands alone so
        // that nothing else can stop it.
        Run(_ => __instance._band.DisableSaves());
        Run(player => may = player.MayFinish(__instance));
        return may;
    }

    /// <summary>When a song cannot be loaded or set up, the game switches this off and quits. When the player quits, it is still on.</summary>
    private static void NoticeFailure(GameplayManager __instance)
    {
        try
        {
            if (!__instance.enabled) SongFailed?.Invoke();
        }
        catch (Exception error) { Plugin.Logger.LogError($"Stage Hero could not see why the song ends. {error}"); }
    }

    private static void RememberSong(GameplayManager __instance)
    {
        try
        {
            _isCustomSong = Song.IsCustom(__instance.Song.Id);
        }
        catch (Exception error)
        {
            _isCustomSong = false;
            Plugin.Logger.LogError($"Stage Hero could not see which song this is. {error}");
        }
    }

    /// <summary>
    /// Skips the game's method during a song the mod started. Also during any song that was added to the game, up to and
    /// including its results: achievements and the game's statistics are for its own songs.
    /// </summary>
    private static bool UnlessModSong() => UnlessCareerSong() && !(_isCustomSong && !GameScenes.InMenu);

    private static bool UnlessCareerSong() => _player?.Active != true;

    private static void Run(Action<SongPlayer> action)
    {
        if (_player is not { Active: true } player) return;
        try { action(player); }
        catch (Exception error) { Plugin.Logger.LogError($"Stage Hero could not do its part for this song. {error}"); }
    }
}
