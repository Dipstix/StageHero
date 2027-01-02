using BepInEx;
using BepInEx.Unity.IL2CPP;
using StageHero.Careers;
using StageHero.Looks;
using StageHero.Options;
using StageHero.Play;
using StageHero.Songs;
using StageHero.Updates;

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

        var options = new OptionList(Config);
        var (listKey, panelKey) = (new Hotkey(options.ListKey.Value), new Hotkey(options.GuitarKey.Value));
        var (pulses, simpleLooks) = (options.PulsingLane.Value, Look.Effects.AreSimple(options.Effects.Value)); // these two count from the start of the game

        // Away from the game folder, so that removing the mod or the game does not take the player's career with it.
        var saves = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "StageHero");

#if GUITAR_HERO
        var songsFolder = Config.Bind(
            "Guitar Hero", "SongsFolder", Loader.SongsNote.Folder,
            "The folder with your own Guitar Hero songs, for example C:\\Music\\Guitar Hero. They can be up to four folders deep in it. A name without a drive is a folder next to StageTour.exe. Put a | between two folders, and then write / instead of \\ in all of them. The game can find them for you: open Stage Hero, then Options and Your songs.");
        var library = new SongLibrary { Loader = StartLoader(songsFolder.Value) };
#else
        var library = new SongLibrary();
#endif
        var guitarTest = new GuitarPanel(panelKey, options.GuitarAtStart.Value);
        var notice = new Notice();
        var parts = new ModParts(library, guitarTest, notice, Tweaks.Apply(options.SkipIntro.Value, () => options.SteadyFrets.Value));
        AddComponent<ModHost>().Parts = parts;

        try
        {
            var player = new SongPlayer { Lanes = new LanesOnStage(pulses, simpleLooks) { Darkness = () => options.LaneDarkness }, WantedCheats = () => options.Cheats };
            GameHooks.Apply(player);
            GameHooks.Keys = new[] { listKey, panelKey };
            parts.AddReconnect(GameHooks.Reconnect = new Guitar.Reconnect(() => options.KeepsPlaces.Value));
            var list = new SongListPanel(library, player, listKey, guitarTest, notice, saves, () => options.Rules, options.ShowScenes.Value, pulses, simpleLooks, () => options.MovingPictures.Value);
            parts.AddCareers(player, list, () => options.PlayPreviews.Value, () => options.StorySounds.Value, pulses);
            list.ListsStepBack = () => options.ListsStepBack.Value;
            list.Updates = new UpdatePanel(new UpdateSetting(() => options.UpdateCheck.Value, () => options.UpdateCheck.Value = false), saves, notice);
            var rules = options.Rules.Key;
            list.LaneDarkness = () => options.LaneDarkness;
            list.Options = new OptionsPanel(options.All, () =>
            {
                list.OptionsChanged(rules != options.Rules.Key, options.ShowScenes.Value);
                rules = options.Rules.Key;
            }, notice);
#if GUITAR_HERO
            list.YourSongs = new Loader.ImportPanel(songsFolder.Value, value => songsFolder.Value = value, Paths.GameRootPath, notice);
#endif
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
    private static Loader.AddedSongs StartLoader(string songsFolder)
    {
        var songs = new Loader.AddedSongs(songsFolder, Paths.GameRootPath);
        try { Loader.LoaderHooks.Apply(songs); }
        catch (Exception error) { songs.Fail("It does not fit this version of Stage Tour. Look for a newer Stage Hero.", error.ToString()); }
        return songs;
    }
#endif
}
