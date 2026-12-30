using BepInEx;
using BepInEx.Unity.IL2CPP;
using StageHero.Careers;
using StageHero.Looks;
using StageHero.Play;
using StageHero.Songs;
using StageHero.Updates;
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
        var storySounds = Config.Bind(
            "Story", "StorySounds", true,
            "The scenes of the story have sounds of their own, such as rain, a van and gulls. Set this to false for scenes with only the music.").Value;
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

        var moves = Config.Bind(
            "Looks", "MovingPictures", true,
            "The pictures behind the pages and in the story move slowly, and the lists step back for them now and then. Set this to false for pictures that stand still and lists that stay.").Value;
        var pulses = Config.Bind(
            "Looks", "PulsingLane", true,
            "Some looks from the shop pulse with the song, and have lightning and waves of light when Stage Power starts, but never more than two flashes a second. Set this to false to keep them calm and slow. Then the clock and the crowd at the end of a boss battle do not beat either.").Value;
        var simpleLooks = Look.Effects.AreSimple(Config.Bind(
            "Looks", "Effects", Look.EffectWork.Auto,
            "How much the looks from the shop may do on your graphics card. Auto does less if the game gets slow. Full never does, and Simple always does.").Value);

        var updates = Config.Bind(
            "Updates", "Check", true,
            "Ask GitHub once a day, after the game has started, whether there is a newer Stage Hero, and say so on its first page. It sends nothing about you, your PC, your version or your songs, but GitHub sees your IP address, as with any visit. It never downloads or changes anything. Set this to false to never ask.");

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
            var player = new SongPlayer { Lanes = new LanesOnStage(pulses, simpleLooks) };
            GameHooks.Apply(player);
            GameHooks.Keys = new[] { listKey, panelKey };
            parts.AddCareers(player, new SongListPanel(library, player, listKey, guitarTest, notice, saves, keepsNotes: !bossesChangeNotes, showScenes, pulses, simpleLooks, moves), playPreviews, storySounds, pulses);
            parts.List!.Updates = new UpdatePanel(new UpdateSetting(() => updates.Value, () => updates.Value = false), saves, notice);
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
