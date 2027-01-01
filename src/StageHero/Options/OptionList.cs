using BepInEx.Configuration;
using StageHero.Careers;
using StageHero.Look;
using StageHero.Play;
using UnityEngine.InputSystem;

namespace StageHero.Options;

/// <summary>Every setting of the mod, in its settings file and as a line of the options page. Both have the same names for things, and the same values.</summary>
internal sealed class OptionList
{
    // Names in the settings file, which stay as they are so that nobody loses a setting.
    private const string Battles = "Boss battles", Tale = "Story", List = "Song list", Tweaks = "Tweaks", Looks = "Looks", Panel = "Guitar panel";

    // The tabs of the page, in this order. All options of a tab are next to each other.
    private const string Songs = "Songs", Bosses = "Bosses", Scenes = "Story", Shine = "Looks", Guitar = "Guitar", Tricks = "Cheats", Game = "Game";

    private static readonly Key[] Keys = { Key.None, Key.F1, Key.F2, Key.F3, Key.F4, Key.F5, Key.F6, Key.F7, Key.F8, Key.F9, Key.F10, Key.F11 };

    private static readonly int[] Brightness = { 100, 80, 60, 40, 20 }; // in percent

    private readonly List<Option> _all = new();
    private readonly List<(Attack Attack, ConfigEntry<bool> IsOn)> _attacks = new();
    private ConfigEntry<int> _speed = null!;
    private ConfigEntry<bool> _isPrecise = null!, _isEasy = null!, _hidesNotes = null!, _hidesGuitar = null!;

    public OptionList(ConfigFile config)
    {
#if GUITAR_HERO
        _all.Add(new Option(Songs, "Your songs", "Bring in your own Guitar Hero songs",
            "Stage Hero can look for your songs on this PC, or you add their folder yourself. It also shows how much of each career you have.\n\nThe songs are read where they are. Nothing is copied or changed.", () => "Open", null));
#endif
        PlayPreviews = Bind(Songs, config, List, "PlayPreviews", "Song previews", "Hear a part of the selected song",
            "Play a part of the selected song on the Stage Hero page, as in the game's own song list.",
            "Stay on a song in Stage Hero to hear a part of it, as in the game's own song list.");

        ChangeNotes = Bind(Bosses, config, Battles, "ChangeYourNotes", "Bosses may change your notes", "Flipped frets, extra notes, all taps, all strums",
            "Bosses may change what you have to play: flipped frets, extra notes, harder notes, all taps or all strums. Set this to false to play every note as it was written. Then they leave that out or do something else. Kid Kickflip's notes still come in faster.",
            "Off means that you play every note as it was written. The bosses then leave those tricks out, or do something else. Kid Kickflip's notes still come in faster.");
        AddAttack(config, Attack.BrokenString, "One fret is dead until you tap it a few times.");
        AddAttack(config, Attack.WhammyBar, "All frets are dead until you push the whammy bar. Turn this off if your guitar has none that works.");
        AddAttack(config, Attack.AmpOverload, "Your notes flicker for a while. Turn this off if flickering bothers you.");
        AddAttack(config, Attack.LeftyFlip, "Your highway is turned around, left to right.", changesNotes: true);
#if GUITAR_HERO
        AddAttack(config, Attack.DoubleNotes, "Single notes become chords. Only the bosses of Guitar Hero III send this.", changesNotes: true);
        AddAttack(config, Attack.DifficultyUp, "You get the notes of the next difficulty. Only the bosses of Guitar Hero III send this.", changesNotes: true);
#endif

        ShowScenes = Bind(Scenes, config, Tale, "ShowScenes", "New scenes", "The story between the stages",
            "Show each new scene of The Last Signal's story when you get to it. Set this to false to go straight to the songs. You can still read the scenes with orange and yellow.",
            "Each new scene of The Last Signal comes when you get to it. Off takes you straight to the songs. You can still read the scenes there: hold orange and press yellow.");
        StorySounds = Bind(Scenes, config, Tale, "StorySounds", "Sounds in the scenes", "Such as rain, a van and gulls",
            "The scenes of the story have sounds of their own, such as rain, a van and gulls. Set this to false for scenes with only the music.",
            "The scenes have sounds of their own. Off leaves only the music.");

        MovingPictures = Bind(Shine, config, Looks, "MovingPictures", "Moving pictures", "The paintings behind the pages move slowly",
            "The pictures behind the pages and in the story move slowly. Set this to false for pictures that stand still.",
            "The paintings behind the pages and in the story move slowly. Off keeps all of it still.");
        ListsStepBack = Bind(Shine, config, Looks, "ListsStepBack", "Lists step back", "They make way for the painting when you wait",
            "When a page opens, and when you do not touch the guitar for a while, the lists go away so that you can see the painting behind them. Set this to false for lists that are always there.",
            "When a page opens, and when you do not touch the guitar for a while, the lists go away so that you can see the painting behind them. Any button brings them back. Off keeps the lists there all the time.");
        LaneBrightness = config.Bind(Looks, "LaneBrightness", 100, new ConfigDescription("How bright the living lanes from the shop are in a song, in percent. Notes, hits and fire stay as they are.", new AcceptableValueList<int>(Brightness)));
        _all.Add(Option.Choice(Shine, "Lane brightness", "Make the living lanes darker and calmer",
            "For the living lanes from the shop. A darker one keeps your eyes on the notes, which stay as bright as they are, and so do hits and fire. The shop always shows the lanes at their brightest. It counts from the next song.",
            Brightness, () => LaneBrightness.Value, value => LaneBrightness.Value = value, value => $"{value}%"));
        PulsingLane = Bind(Shine, config, Looks, "PulsingLane", "Pulsing lights", "Looks from the shop beat with the song",
            "Some looks from the shop pulse with the song, and have lightning and waves of light when Stage Power starts, but never more than two flashes a second. The fire of a streak flares up at the frets when you hit a note. Set this to false to keep all of that calm and slow. Then the clock and the crowd at the end of a boss battle do not beat either.",
            "Some looks from the shop pulse with the song, and have lightning when Stage Power starts, but never more than two flashes a second. The fire of a streak flares up at your hits. Off keeps all of that calm, and also the clock and the crowd at the end of a boss battle.", needsRestart: true);
        Effects = config.Bind(Looks, "Effects", EffectWork.Auto, "How much the looks from the shop may do on your graphics card. Auto does less if the game gets slow. Full never does, and Simple always does.");
        _all.Add(Option.Choice(Shine, "Detail of the looks", "How much they may ask of your graphics card",
            "For the looks from the shop. Auto does less if the game gets slow. Full never does less. Simple always does.",
            Enum.GetValues<EffectWork>(), () => Effects.Value, value => Effects.Value = value, value => $"{value}") with { NeedsRestart = true });

        SteadyFrets = Bind(Guitar, config, Tweaks, "SteadyFrets", "Steady frets", "Frets that you hold stay lit and down",
            "Frets that are held down stay lit and down, instead of jumping up with each strum and hit.",
            "Frets that you hold down stay lit and down, instead of jumping up with each strum and hit. This is for every song in Stage Tour, and counts from the next song.");
        KeepsPlaces = Bind(Guitar, config, Tweaks, "KeepPlaces", "Reconnect by itself", "A guitar that drops out gets its place back",
            "A guitar or controller that drops out and comes back gets its player back at once, and one guitar never becomes a second player. Set this to false to leave that to the game.",
            "If your guitar drops out, you play on as soon as it is back, without pressing Start. And one guitar never becomes a second player. This is for all of Stage Tour. Off leaves it to the game.");
        GuitarAtStart = Bind(Guitar, config, Panel, "ShowAtStart", "Guitar test at the start", "Show it when the game starts",
            "Show the guitar test when the game starts.",
            "The guitar test shows what your guitar sends to the game. You can always open it with Start on the pages of Stage Hero.", usually: false);
        GuitarKey = BindKey(Guitar, config, Panel, "ToggleKey", Key.F8, "Key for the guitar test", "Shows or hides it",
            "Keyboard key that shows or hides the guitar test. None means no key.");

        AddCheats(config);

        SkipIntro = Bind(Game, config, Tweaks, "SkipIntroVideos", "Skip the intro videos", "Go straight to the title screen",
            "Go straight to the title screen when the game starts.",
            "Stage Tour goes straight to the title screen when you start it.");
        ListKey = BindKey(Game, config, List, "OpenKey", Key.F9, "Key for Stage Hero", "Opens or closes it in the menus",
            "Keyboard key that opens or closes the Stage Hero page in the menus. None means no key.");

        UpdateCheck = Bind(Game, config, "Updates", "Check", "Look for a newer version", "Ask GitHub once a day",
            "Ask GitHub once a day, after the game has started, whether there is a newer Stage Hero, and say so on its first page. It sends nothing about you, your PC, your version or your songs, but GitHub sees your IP address, as with any visit. It never downloads or changes anything. Set this to false to never ask.",
            "Stage Hero says so on its first page if there is a newer one. It sends nothing about you, your PC or your songs, but GitHub sees your IP address, as with any visit. It never downloads or changes anything.");
    }

    public IReadOnlyList<Option> All => _all;

    public ConfigEntry<bool> ChangeNotes { get; }

    public ConfigEntry<bool> ShowScenes { get; }

    public ConfigEntry<bool> StorySounds { get; }

    public ConfigEntry<bool> PlayPreviews { get; }

    public ConfigEntry<bool> MovingPictures { get; }

    public ConfigEntry<bool> ListsStepBack { get; }

    public ConfigEntry<int> LaneBrightness { get; }

    /// <summary>How much of the light of a lane goes, from 0 to 1. Half the light does not look half as bright, so this takes away more.</summary>
    public float LaneDarkness => 1f - MathF.Pow(LaneBrightness.Value / 100f, 2.2f);

    public ConfigEntry<bool> PulsingLane { get; }

    public ConfigEntry<EffectWork> Effects { get; }

    public ConfigEntry<bool> SteadyFrets { get; }

    public ConfigEntry<bool> KeepsPlaces { get; }

    public ConfigEntry<bool> SkipIntro { get; }

    public ConfigEntry<bool> GuitarAtStart { get; }

    public ConfigEntry<Key> GuitarKey { get; }

    public ConfigEntry<Key> ListKey { get; }

    public ConfigEntry<bool> UpdateCheck { get; }

    /// <summary>The cheats that are on now.</summary>
    public Cheats Cheats => new(_speed.Value, _isPrecise.Value, _isEasy.Value, _hidesNotes.Value, _hidesGuitar.Value);

    /// <summary>What the bosses may do now.</summary>
    public BossRules Rules => new(KeepsNotes: !ChangeNotes.Value, _attacks.Where(each => !each.IsOn.Value).Select(each => each.Attack).ToHashSet());

    private void AddAttack(ConfigFile config, Attack attack, string about, bool changesNotes = false)
    {
        var name = Duel.NameOf(attack);
        const string More = "Some bosses call it something else. In The Last Signal, a boss with none of their attacks left sends another one that is still on. Your own attacks stay as they are.";
        var isOn = config.Bind(Battles, $"{attack}", true, $"Bosses may send you this attack ({name.ToLowerInvariant()}). {about}");
        _attacks.Add((attack, isOn));
        _all.Add(Option.Switch(Bosses, $"Attack: {name.ToLowerInvariant()}", about.Split(". ")[0].TrimEnd('.'), $"{about}\n\n{More}", () => isOn.Value, value => isOn.Value = value) with
        {
            Overruled = changesNotes ? () => ChangeNotes.Value ? null : "Off now, because bosses may not change your notes" : null,
        });
    }

    /// <summary>The cheats of old. Only No Fail is the game's own, so that one is not in our settings file.</summary>
    private void AddCheats(ConfigFile config)
    {
        const string Where = "This is for the songs of a career in Stage Hero.";
        const string Counts = "Songs still count.";
        _all.Add(Option.Switch(Tricks, "No Fail", "Stage Tour's own switch, for every song",
            "No song stops when the crowd gives up on you. This is the same switch as in the settings and the fail menu of Stage Tour, and it stays on until you turn it off.\n\nIn a career, a song where the crowd gave up does not count.", () => NoFail.IsOn, value => NoFail.IsOn = value));

        _speed = config.Bind(Tricks, "Hyperspeed", 0, new ConfigDescription($"How much faster the notes come in the songs of a career, from 0 (as usual) to {Play.Cheats.Fastest} (twice as fast). Songs still count.", new AcceptableValueRange<int>(0, Play.Cheats.Fastest)));
        _all.Add(Option.Choice(Tricks, "Hyperspeed", "The notes come faster", $"The notes come faster and are further apart, and stay in time with the song. 5 is twice as fast as usual. {Where}\n\n{Counts}",
            Enumerable.Range(0, Play.Cheats.Fastest + 1).ToList(), () => _speed.Value, value => _speed.Value = value, value => value == 0 ? Option.Off : $"{value}"));
        _isPrecise = Bind(Tricks, config, Tricks, "PrecisionMode", "Precision Mode", "Hit each note twice as exactly",
            "Notes have to be hit twice as exactly in the songs of a career. Songs still count.", $"You have half the usual time to hit each note. {Where}\n\n{Counts}", usually: false);
        _isEasy = Bind(Tricks, config, Tricks, "EasyExpert", "Easy Expert", "More time to hit each note",
            "Notes can be hit a bit earlier and later in the songs of a career, on every difficulty. Songs do not count with this.",
            $"You have half as much time again to hit each note, on every difficulty. {Where}\n\nSongs do not count while this is on.", usually: false);
        _all[^1] = _all[^1] with { Overruled = () => _isPrecise.Value ? "Off now, because Precision Mode is on" : null };
        _hidesNotes = Bind(Tricks, config, Tricks, "PerformanceMode", "Performance Mode", "Only the stage, and no notes",
            "There are no notes and no scores in the songs of a career, only the stage. Songs with a boss keep them. Songs still count.",
            $"You see only the stage, and no notes and no scores. Play the song from memory. Songs with a boss keep their notes. {Where}\n\n{Counts}", usually: false);
        _hidesGuitar = Bind(Tricks, config, Tricks, "AirGuitar", "Air Guitar", "Your performer has no guitar",
            "The player's performer plays without a guitar in the songs of a career. Bosses keep theirs. Songs still count.",
            $"Your performer plays with all they have, on nothing at all. A boss that you play as keeps their guitar. {Where}\n\n{Counts}", usually: false);
    }

    private ConfigEntry<bool> Bind(string tab, ConfigFile config, string section, string key, string title, string about, string inFile, string more, bool needsRestart = false, bool usually = true)
    {
        var entry = config.Bind(section, key, usually, inFile);
        var option = Option.Switch(tab, title, about, more, () => entry.Value, value => entry.Value = value);
        _all.Add(needsRestart ? option with { NeedsRestart = true } : option);
        return entry;
    }

    private ConfigEntry<Key> BindKey(string tab, ConfigFile config, string section, string key, Key usual, string title, string about, string inFile)
    {
        var entry = config.Bind(section, key, usual, inFile);
        var keys = Keys.Contains(entry.Value) ? Keys : Keys.Append(entry.Value).ToArray(); // one that the player has put in the file
        _all.Add(Option.Choice(tab, title, about, inFile, keys, () => entry.Value, value => entry.Value = value, value => $"{value}") with { NeedsRestart = true });
        return entry;
    }
}
