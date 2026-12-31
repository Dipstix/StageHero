using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using Il2CppInterop.Runtime;
using Il2CppInterop.Runtime.InteropTypes;
using RebirthClient.Common.Visuals.Highway;
using RebirthClient.Gameplay.Controllers;
using RebirthCommon.Engine.Common;
using RebirthCommon.Engine.Guitar;
using RebirthCommon.Info;
using RebirthCommon.Parsing;
using RebirthCommon.Parsing.Guitar;
using GameMemory = Il2CppSystem.Runtime.InteropServices.Marshal;

namespace StageHero.Play;

/// <summary>The notes that one side of a guitar battle still has to play, and the two attacks that change them.</summary>
internal sealed class DuelNotes
{
    private readonly GuitarHitLogic _logic;
    private readonly StarPowerProvider _phrases;
    private readonly FiveFretGuitarEngineNoteController _highway;
    private readonly int _frets;
    private readonly List<(GuitarTrack Track, LiveNotes Notes)> _tracks;
    private readonly LiveNotes? _harder;
    private readonly GuitarTrack? _harderTrack; // the game would clear its notes away without this

    public DuelNotes(FiveFretController controller, GuitarHitLogic logic)
    {
        _logic = logic;
        _phrases = controller.EngineControl.GetConfig().StarPowerProvider;
        _highway = NotesOn(controller.Highway);
        var profile = controller.Player.Profile;
        _frets = Duel.FretsOn(profile.Difficulty switch { Difficulty.Easy => Songs.Level.Easy, Difficulty.Medium => Songs.Level.Medium, _ => Songs.Level.Hard });

        // The highway and the rules of the game may each have their own copy of the notes, and all have to stay the same.
        _tracks = new[] { logic.Track, logic._originalTrack, controller._noteTrack }.OfType<GuitarTrack>().DistinctBy(track => track.Notes.Pointer).Select(track => (track, Read(track))).ToList();
        if (profile.Difficulty >= Difficulty.Expert || _tracks.Any(track => track.Track.Sustains is null)) return;
        var selection = new InstrumentSelection { _Instrument_k__BackingField = profile.Instrument, _Difficulty_k__BackingField = profile.Difficulty + 1 };
        _harderTrack = GuitarTrack.Create(logic.Chart, selection);
        _harder = Read(_harderTrack);
    }

    public LiveNotes Now => _tracks[0].Notes;

    public NoteRenderer Renderer => _highway.Renderer;

    /// <summary>Changes the coming notes. Those of another difficulty may not be seen yet.</summary>
    /// <param name="nextToDraw">Notes before this one can be seen already. If they are held they stay as they are.</param>
    public void Change(NoteChange change, int nextToDraw)
    {
        if (change.Attack == Attack.DoubleNotes || _harder is not { } harder) // a song without a harder part has more frets instead
        {
            foreach (var (_, notes) in _tracks)
            {
                var end = notes.FirstFrom(change.Until);
                for (var i = notes.FirstFrom(change.From); i < end; i++)
                {
                    notes.MakeStrum(i); // the original has no hammer-ons during this either
                    if (i >= nextToDraw || notes.HeldWith(i) == 0) notes.Double(i, _frets);
                }
            }

            return;
        }

        var before = Now.Count;
        var phrases = Now.PhraseSizes();
        for (var i = 0; i < _tracks.Count; i++)
        {
            var (track, notes) = _tracks[i];
            if (notes.With(harder, change.From, change.Until) is not var (mixed, held)) return; // each with its own, because the game marks in one of them what has been hit
            Put(track.Notes, mixed);
            Put(track.Sustains, held);
            _tracks[i] = (track, Read(track));
        }

        // The game has counted its notes before the song, and does not look again.
        _logic._EndNoteIndex_k__BackingField += Now.Count - before;
        _logic.SetNoteCounts();
        MoveLastSpawn(Now.Count - before);
        foreach (var (phrase, size) in Now.PhraseSizes()) _phrases.AddPhrasesLength(phrase, size - phrases.GetValueOrDefault(phrase));
        Plugin.Logger.LogInfo($"Difficulty up from {change.From:0.0} to {change.Until:0.0} s: {before} notes became {Now.Count}.");
    }

    /// <summary>The highway has to know how many notes to bring on. What the game gives here is a copy, so it is put back.</summary>
    private void MoveLastSpawn(int by)
    {
        var tracker = _highway.NoteSpawnTracker;
        var end = tracker._EndIndex_k__BackingField + by;
        tracker._EndIndex_k__BackingField = end;
        _highway.NoteSpawnTracker = tracker;
        if (_highway.NoteSpawnTracker._EndIndex_k__BackingField != end) throw new InvalidOperationException("The highway does not take a new number of notes.");
    }

    /// <summary>What puts the notes on a highway.</summary>
    public static FiveFretGuitarEngineNoteController NotesOn(Highway highway)
    {
        for (var i = 0; i < highway._visualComponents.Count; i++) if (highway._visualComponents[i].TryCast<FiveFretGuitarEngineNoteController>() is { } notes) return notes;
        throw new InvalidOperationException("The highway of the game has changed.");
    }

    private static LiveNotes Read(GuitarTrack track)
    {
        if (Unsafe.SizeOf<GuitarNoteGroup>() != LiveNotes.NoteSize || Unsafe.SizeOf<GuitarSustain>() != LiveNotes.HeldSize) throw new InvalidOperationException("The notes of the game have changed.");
        return new LiveNotes(MemoryOf(track.Notes, track.Notes.Length), track.Sustains is { } held ? MemoryOf(held, held.Length) : default);

        static TimedMemory MemoryOf(Il2CppObjectBase list, int count) => new(Field(list, "Ticks"), Field(list, "Microseconds"), Field(list, "Elements"), count);
    }

    /// <summary>Gives a list of the game other contents, in one piece of the game's own memory as it does itself, so that it can clear it away later.</summary>
    private static void Put<T>(TimedCollection<T> list, TimedCopy copy) where T : new()
    {
        // Everything is looked up before anything is written.
        var (tickPlace, timePlace, itemPlace, countPlace) = (PlaceOf(list, "Ticks"), PlaceOf(list, "Microseconds"), PlaceOf(list, "Elements"), PlaceOf(list, "Length"));
        var old = Marshal.ReadIntPtr(tickPlace);
        var ticks = GameMemory.AllocHGlobal(Math.Max(1, copy.Count * 2 * sizeof(long) + copy.Items.Length));
        var times = IntPtr.Add(ticks, copy.Count * sizeof(long));
        var items = IntPtr.Add(times, copy.Count * sizeof(long));
        Marshal.Copy(copy.Ticks, 0, ticks, copy.Count);
        Marshal.Copy(copy.Times, 0, times, copy.Count);
        Marshal.Copy(copy.Items, 0, items, copy.Items.Length);
        Marshal.WriteIntPtr(tickPlace, ticks);
        Marshal.WriteIntPtr(timePlace, times);
        Marshal.WriteIntPtr(itemPlace, items);
        Marshal.WriteInt32(countPlace, copy.Count);
        GameMemory.FreeHGlobal(old);
    }

    private static IntPtr Field(Il2CppObjectBase of, string name) => Marshal.ReadIntPtr(PlaceOf(of, name));

    /// <summary>The generated libraries have these as pointers too, but C# only lets unsafe code use those, and this project has none.</summary>
    private static IntPtr PlaceOf(Il2CppObjectBase of, string name)
    {
        var field = IL2CPP.il2cpp_class_get_field_from_name(IL2CPP.il2cpp_object_get_class(of.Pointer), $"<{name}>k__BackingField");
        return field == IntPtr.Zero ? throw new MissingFieldException(of.GetType().Name, name) : IntPtr.Add(of.Pointer, (int)IL2CPP.il2cpp_field_get_offset(field));
    }
}
