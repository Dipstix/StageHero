using BepInEx;
using BepInEx.Unity.IL2CPP;
using StageHero.Careers;
using StageHero.Looks;
using StageHero.Play;
using StageHero.Songs;
using UnityEngine.InputSystem;

namespace StageHero;

[BepInPlugin(Id, "Stage Hero", LoadedAs)]
[BepInProcess("StageTour.exe")]
public sealed class Plugin : BasePlugin
{
    public const string Id = "com.stagehero.mod";

    // BepInEx loads only the newest of two mods with the same id. When a player has both versions of the mod, that has to be
    // the one with more in it, so the core mod counts as a little older.
#if GUITAR_HERO
    private const string LoadedAs = BuildInfo.Version;
#else
    private const string LoadedAs = BuildInfo.Version + "-core";
#endif

    internal static PlayerLog Logger { get; private set; } = null!;

    public override void Load()
    {
        Logger = new PlayerLog(Log);

        var listKey = new Hotkey(Config.Bind(
            "Song list", "OpenKey", Key.F9,
            "Keyboard key that opens or closes the Stage Hero page in the menus. None means no key.").Value);
        var playPreviews = Config.Bind(
            "Song list", "PlayPreviews", true,
            "Play a part of the selected song on the Stage Hero page, as in the game's own song list.").Value;
        var bossesChangeNotes = Config.Bind(
            "Boss battles", "ChangeYourNotes", true,
            "Bosses may change what you have to play: flipped frets, extra notes, harder notes, all taps or all strums. Set this to false to play every note as it was written. Then they leave that out or do something else. Kid Kickflip's notes still come in faster.").Value;
        var showScenes = Config.Bind(
            "Story", "ShowScenes", true,
            "Show each new scene of The Last Signal's story when you get to it. Set this to false to go straight to the songs. You can still read the scenes with orange and yellow.").Value;
        var panelKey = new Hotkey(Config.Bind(
            "Guitar panel", "ToggleKey", Key.F8,
            "Keyboard key that shows or hides the guitar test. None means no key.").Value);
        var showOnStart = Config.Bind(
            "Guitar panel", "ShowAtStart", false,
            "Show the guitar test when the game starts.").Value;
        var skipIntro = Config.Bind(
            "Tweaks", "SkipIntroVideos", true,
            "Go straight to the title screen when the game starts.").Value;
        var steadyFrets = Config.Bind(
            "Tweaks", "SteadyFrets", true,
            "Frets that are held down stay lit and down, instead of jumping up with each strum and hit.").Value;

        var pulses = Config.Bind(
            "Looks", "PulsingLane", true,
            "With some looks your highway slowly pulses while Stage Power is on, never more than three times in two seconds. Set this to false for a light that stays as it is.").Value;

        // Away from the game folder, so that removing the mod or the game does not take the player's career with it.
        var saves = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "StageHero");

#if GUITAR_HERO
        var library = new SongLibrary { Loader = StartLoader() };
#else
        var library = new SongLibrary();
#endif
        var guitarTest = new GuitarPanel(panelKey, showOnStart);
        var notice = new Notice();
        var parts = new ModParts(library, guitarTest, notice, Tweaks.Apply(skipIntro, steadyFrets));
        AddComponent<ModHost>().Parts = parts;

        try
        {
            TestLooks Test() => TestLooks.Read(saves, Logger.LogWarning);
            var player = new SongPlayer { Lanes = new LanesOnStage(pulses) { Wears = () => Test().Worn, PulsesBy = () => Test().PulseBy } };
            GameHooks.Apply(player);
            GameHooks.Keys = new[] { listKey, panelKey };
            parts.AddCareers(player, new SongListPanel(library, player, listKey, guitarTest, notice, saves, keepsNotes: !bossesChangeNotes, showScenes), playPreviews);
        }
        catch (Exception error)
        {
#if GUITAR_HERO
            library.Loader!.Fail("The Stage Hero page is off.", "So its songs are not added.");
#endif
            Logger.LogError($"The in-game song list is off, because Stage Hero could not connect to the game. A game update may have changed it. {error}");
            notice.Show("The Stage Hero song list is off, because it does not fit this version of Stage Tour. Look for a newer Stage Hero.", Careers.Tone.Problem, 15);
        }

        Logger.LogInfo($"Stage Hero {BuildInfo.Version} by {BuildInfo.Author} loaded.");
    }

#if GUITAR_HERO
    private Loader.AddedSongs StartLoader()
    {
        var folder = Config.Bind(
            "Guitar Hero", "SongsFolder", Loader.SongsNote.Folder,
            "The folder with your own Guitar Hero songs, for example C:\\Music\\Guitar Hero. They can be up to four folders deep in it. A name without a drive is a folder next to StageTour.exe.").Value;
        folder = folder.Trim().Trim('"');
        var isOurs = folder.Equals(Loader.SongsNote.Folder, StringComparison.OrdinalIgnoreCase);
        var songs = new Loader.AddedSongs(Path.Combine(Paths.GameRootPath, folder), isOurs);
        try { Loader.LoaderHooks.Apply(songs); }
        catch (Exception error) { songs.Fail("It does not fit this version of Stage Tour. Look for a newer Stage Hero.", error.ToString()); }
        return songs;
    }
#endif
}
