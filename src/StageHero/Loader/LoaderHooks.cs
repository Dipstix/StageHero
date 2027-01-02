using System.Runtime.CompilerServices;
using HarmonyLib;
using Il2CppInterop.Runtime;
using Il2CppInterop.Runtime.InteropTypes;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using RebirthClient.Campaign.TourTimeline.SongSelection;
using RebirthClient.Common;
using RebirthClient.Common.Audio;
using RebirthClient.Common.Helpers;
using RebirthClient.Common.Song;
using RebirthClient.Gameplay;
using RebirthClient.Menu.MusicLibrary;
using RebirthCommon.Engine;
using RebirthCommon.Info;
using RebirthCommon.Parsing;
using RebirthCommon.Song;
using StageHero.Play;

namespace StageHero.Loader;

/// <summary>
/// The places where the game asks for something of a song. For ours it gets that here, and for all others nothing changes,
/// so this works next to other mods that add songs. An error may not get out, see <see cref="GameHooks"/>.
/// </summary>
internal static class LoaderHooks
{
    private static AddedSongs _songs = null!;
    private static bool _isOurs; // the song that the game loaded last
    private static bool? _wasLoggedIn;
    private static bool _previewFailed;

    /// <summary>Adds the songs, or none if the game no longer has one of these places.</summary>
    public static void Apply(AddedSongs songs)
    {
        _songs = songs;
        SongSound.FindSoundSystem();
        var harmony = new Harmony($"{Plugin.Id}.songs");
        try
        {
            void Hook(Type type, string method, string? prefix, string? postfix = null) => harmony.Hook(typeof(LoaderHooks), type, method, prefix, postfix);
            Hook(typeof(SongManager), nameof(SongManager.GetSongNode), nameof(GetNode));
            Hook(typeof(SongEntryExtensions.__c__DisplayClass0_0), "_LoadAudio_b__0", nameof(LoadSound));
            Hook(typeof(SongEntryExtensions.__c__DisplayClass1_0), "_LoadChart_b__0", nameof(LoadChart));
            Hook(typeof(SongEntryExtensions.__c__DisplayClass3_0), "_LoadLipSync_b__0", nameof(LoadLipSync));
            Hook(typeof(GameplayManager), "Awake", nameof(BeforeSetUp), nameof(AfterSetUp));
            Hook(typeof(GameplayManager), "UpdateSectionStats", nameof(MayKeepPractice));
            Hook(typeof(SongSelectionSubMenu), "GetCandidates", null, nameof(LeaveOutOurs));
            Hook(typeof(SongSelectionSubMenu), "AddRandomUnratedSongs", nameof(AskForMore), nameof(LeaveOutOursUnrated));
            GameMemory.CheckLists<Il2CppSystem.ValueTuple<SongEntry, float>>("Item1");
            Hook(typeof(SongContainer), nameof(SongContainer.LoadManifest), null, nameof(AddSongs)); // last, so that there are no songs without the rest
        }
        catch
        {
            harmony.UnpatchSelf();
            throw;
        }

        try { harmony.Hook(typeof(LoaderHooks), typeof(SongContainer), nameof(SongContainer.SortEntries), nameof(HideDoubles)); }
        catch (Exception error) { Plugin.Logger.LogWarning($"If another mod adds the same songs, the game's own song list shows them twice. {error}"); }
    }

    private static void AddSongs(Il2CppSystem.Collections.Generic.List<SongEntry> songs, Il2CppSystem.Collections.Generic.SortedDictionary<string, Il2CppSystem.Collections.Generic.List<string>> genres)
    {
        try { _songs.AddTo(songs, genres); }
        catch (Exception error) { _songs.Fail("Its songs could not be added. See BepInEx\\LogOutput.log.", error.ToString()); }
    }

    /// <summary>
    /// The game has read all songs, also those of other mods, and now makes its lists. It keeps some songs of its own out of
    /// those, but still finds them by their Id. Ours go there too if another mod has added them as well, so the careers have them.
    /// </summary>
    [HarmonyPriority(Priority.Last)] // another mod may add its songs only here
    private static void HideDoubles(ref Il2CppReferenceArray<SongEntry> songList, ref Il2CppSystem.Collections.Generic.List<SongEntry> hiddenList)
    {
        if (_songs.Count == 0) return;
        try
        {
            var all = songList.ToArray();
            var doubles = _songs.DoublesIn(all);
            if (doubles.Count == 0) return;

            var shown = new Il2CppReferenceArray<SongEntry>(all.Where(entry => !doubles.Contains(entry.Id)).ToArray());
            var hidden = new Il2CppSystem.Collections.Generic.List<SongEntry>();
            for (var i = 0; i < hiddenList.Count; i++) hidden.Add(hiddenList[i]);
            foreach (var entry in all) if (doubles.Contains(entry.Id)) hidden.Add(entry);
            (songList, hiddenList) = (shown, hidden); // both or none, because the game cannot start with a song in both
            Plugin.Logger.LogInfo($"Another mod also adds {doubles.Count} of these {_songs.Count} songs. The game's own lists only show those of the other mod.");
        }
        catch (Exception error) { Plugin.Logger.LogError($"Stage Hero could not see which songs another mod adds too, so the game's own song list may show them twice. {error}"); }
    }

    /// <summary>The game's Tour mode offers any song it knows, and saves which ones. It only gets its own, or that save would have songs that are gone without the mod.</summary>
    private static void LeaveOutOurs(Il2CppSystem.Collections.Generic.List<Il2CppSystem.ValueTuple<SongEntry, float>> __result) =>
        LeaveOut(__result, i => new SongEntry(GameMemory.ReferenceIn(__result, i, "Item1")));

    /// <summary>If there are too few of those, the game fills up with songs it has no rating for, up to a number. Ours must not take the places of its own.</summary>
    private static void AskForMore(ref int maxSongs, out int __state)
    {
        __state = maxSongs;
        maxSongs += _songs.Count;
    }

    private static void LeaveOutOursUnrated(Il2CppSystem.Collections.Generic.List<SongEntry> songs, int __state)
    {
        LeaveOut(songs, i => songs[i]);
        while (songs.Count > __state) songs.RemoveAt(songs.Count - 1);
    }

    private static void LeaveOut<T>(Il2CppSystem.Collections.Generic.List<T> offers, Func<int, SongEntry> songAt)
    {
        if (_songs.Count == 0) return; // so that an error below can never cost a player their Tour for nothing
        try
        {
            for (var i = offers.Count - 1; i >= 0; i--) if (_songs.Find(songAt(i).Id) is not null) offers.RemoveAt(i);
        }
        catch (Exception error)
        {
            Plugin.Logger.LogError($"Stage Hero could not keep its songs out of the Tour. {error}");
            offers.Clear();
        }
    }

    private static bool GetNode(string id, ref SongNode? __result)
    {
        if (_songs.Find(id) is null) return true;
        __result = Try("the picture", id, () => _songs.NodeOf(id));
        return false;
    }

    private static bool LoadChart(SongEntryExtensions.__c__DisplayClass1_0 __instance, ref Chart? __result)
    {
        var isTheirs = Load(__instance.song?.Id, "the notes", song => GameChart.Build(song.ReadChart()), ref __result);
        _isOurs = !isTheirs;
        return isTheirs;
    }

    private static bool LoadSound(SongEntryExtensions.__c__DisplayClass0_0 __instance, ref SongAudio? __result)
    {
        var (speed, without, cancellation) = (__instance.speed, __instance.excludedStems, __instance.cancellation);
        return Load(__instance.song?.Id, "the sound", song => SongSound.Load(song.Title, FilesFor(song, without), speed, cancellation), ref __result);
    }

    private static IReadOnlyDictionary<Recording, IReadOnlyList<string>> FilesFor(SongFolder song, Il2CppStructArray<SongStem>? without)
    {
        var isPreview = IsForPreview(without);
        if (song.Preview is { } preview && isPreview) return new Dictionary<Recording, IReadOnlyList<string>> { [Recording.Backing] = new[] { preview } };
        var unwanted = (without?.ToArray() ?? Array.Empty<SongStem>()).Select(stem => (Recording)(int)stem).ToHashSet();
        return song.Recordings.Where(files => !unwanted.Contains(files.Key)).ToDictionary(files => files.Key,
            files => isPreview ? files.Value.Take(1).ToList() : files.Value); // a list that is strummed through cannot wait for a mix
    }

    /// <summary>The game does not say what it wants the sound for, but only its song lists leave out exactly this list of recordings.</summary>
    private static bool IsForPreview(Il2CppStructArray<SongStem>? without)
    {
        try { return without is not null && without.Pointer == ListForPreviews(); }
        catch (Exception error)
        {
            if (!_previewFailed) Plugin.Logger.LogWarning($"The preview files of the added songs cannot be used in this version of Stage Tour. {error}");
            _previewFailed = true;
            return false;
        }
    }

    [MethodImpl(MethodImplOptions.NoInlining)] // so that only this fails if the game no longer has it, and not every song
    private static IntPtr ListForPreviews() => PreviewContext._excludedStems.Pointer;

    private static bool LoadLipSync(SongEntryExtensions.__c__DisplayClass3_0 __instance, ref LipSyncData? __result) => Load(__instance.song?.Id, "the singer", song => MouthOf(song), ref __result);

    /// <summary>False if the song is ours, and then the game's own way is skipped. Null tells the game that it did not work.</summary>
    private static bool Load<T>(string? id, string what, Func<SongFolder, T?> load, ref T? result) where T : class
    {
        if (_songs.Find(id) is not { } song) return true;
        result = Try(what, song.Title, () => load(song));
        return false;
    }

    private static T? Try<T>(string what, string song, Func<T?> action) where T : class
    {
        try { return action(); }
        catch (Exception error)
        {
            Plugin.Logger.LogError($"Stage Hero could not load {what} of '{song}'. {error}");
            return null;
        }
    }

    /// <summary>
    /// These songs do not belong on the leaderboards, also when they are started from the game's own menus. The game only
    /// sends a score if the player is logged in while a song is set up. It does not say yet which song that is, but the
    /// last notes it loaded are those of this one.
    /// </summary>
    private static void BeforeSetUp()
    {
        try
        {
            if (!_isOurs || _wasLoggedIn is not null) return;
            _wasLoggedIn = GlobalVariables.GameServer.IsLoggedIn;
            GlobalVariables.GameServer.IsLoggedIn = false;
        }
        catch (Exception error) { Plugin.Logger.LogError($"Stage Hero could not see which song this is. {error}"); }
    }

    /// <summary>The game keeps how well each part of a song went, also when the player leaves it early.</summary>
    private static bool MayKeepPractice(GameplayManager __instance)
    {
        try { return __instance.Song?.Id is { } id ? _songs.Find(id) is null : !_isOurs; } // it may leave before it has the song
        catch (Exception error)
        {
            Plugin.Logger.LogError($"Stage Hero could not see which song this is, so the game does not keep how it went. {error}");
            return false;
        }
    }

    private static void AfterSetUp(GameplayManager __instance)
    {
        try
        {
            if (_wasLoggedIn is { } was) GlobalVariables.GameServer.IsLoggedIn = was;
            _wasLoggedIn = null;
            if (!__instance.enabled || _songs.Find(__instance.Song?.Id) is null) return;
            __instance._band.DisableSaves();
            if (__instance._trackerToken is null) return;
            Plugin.Logger.LogError("Stage Hero is leaving this song, because it could not keep it out of the leaderboards.");
            __instance.QuitSong(false);
        }
        catch (Exception error) { Plugin.Logger.LogError($"Stage Hero could not keep this song out of Stage Tour's saves. {error}"); }
    }

    private static LipSyncData MouthOf(SongFolder song)
    {
        try { return Mouths(new Band(song.ReadChart()).Mouths.Select(mouth => (mouth.Time, mouth.Shape == Mouth.Closed ? null : (Viseme?)(int)mouth.Shape)).ToList()); }
        catch (Exception error)
        {
            Plugin.Logger.LogWarning($"The singer does not sing along in '{song.Title}'. {error}");
            return Mouths(Array.Empty<(long, Viseme?)>());
        }
    }

    /// <summary>The game looks up the shape of the singer's mouth without checking that there is one. So it is closed from long before the song until long after.</summary>
    private static unsafe LipSyncData Mouths(IReadOnlyList<(long Time, Viseme? Shape)> mouths)
    {
        const long never = 1_000_000_000_000;
        var type = GameMemory.ClassOf<LipSyncViseme>();
        var optional = GameMemory.ClassOf<Il2CppSystem.Nullable<Viseme>>();
        var shape = GameMemory.OffsetOf(type, "<Viseme>k__BackingField");
        var shapes = new List<Il2CppObjectBase>();
        foreach (var (time, mouth) in mouths.Prepend((-never, null)).Append((never, null)).Append((never + 1, null)))
        {
            var data = GameMemory.NewBox(type, out var box);
            *(long*)(data + GameMemory.OffsetOf(type, "<Position>k__BackingField")) = time;
            *(bool*)(data + shape + GameMemory.OffsetOf(optional, "hasValue")) = mouth is not null;
            *(int*)(data + shape + GameMemory.OffsetOf(optional, "value")) = (int)(mouth ?? Viseme.Mbp);
            if (mouth is not null) *(float*)(data + GameMemory.OffsetOf(type, "<Weight>k__BackingField")) = 1f;
            shapes.Add(new LipSyncViseme(box));
        }

        var list = new Il2CppSystem.Collections.Generic.List<LipSyncViseme>();
        var address = IL2CPP.Il2CppObjectBaseToPtrNotNull(list);
        var listType = GameMemory.ClassOf<Il2CppSystem.Collections.Generic.List<LipSyncViseme>>();
        GameMemory.SetReference(address, GameMemory.FieldOf(address, listType, "_items"), GameMemory.NewArray(type, shapes));
        *(int*)GameMemory.FieldOf(address, listType, "_size") = shapes.Count;
        return new LipSyncData { _Visemes_k__BackingField = list };
    }
}
