using Il2CppInterop.Runtime;
using Il2CppInterop.Runtime.InteropTypes;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using RebirthCommon.Info;
using RebirthCommon.Lists;
using RebirthCommon.Parsing;
using RebirthCommon.Parsing.Drums;
using RebirthCommon.Parsing.GamePad;
using RebirthCommon.Parsing.Guitar;
using RebirthCommon.Parsing.Vocals;

namespace StageHero.Loader;

using TimedText = Il2CppSystem.ValueTuple<Microseconds, NonNullString>;
using TimedWords = Il2CppSystem.ValueTuple<Microseconds, Il2CppStringArray>;

/// <summary>Turns a <see cref="SongChart"/> into the game's own kind.</summary>
internal static unsafe class GameChart
{
    /// <param name="withBand">Also what the drummer, the singer and the bassist do. Nobody sees them while the game only rates the notes.</param>
    public static Chart Build(SongChart song, bool withBand = true)
    {
        var chart = new Chart(song.Resolution);
        WriteTempo(chart.SyncTrack ?? (chart._SyncTrack_k__BackingField = new SyncTrack(song.Resolution)), song);

        var beats = chart.BeatMap ?? (chart._BeatMap_k__BackingField = new BeatMap());
        foreach (var (time, isBar) in song.Beats)
        {
            var at = GameMemory.Time(time);
            var kind = isBar ? BeatlineType.Measure : BeatlineType.Strong;
            beats.Add(ref at, ref kind);
        }

        beats.RefreshCaches();

        // The game reads all of these, also if nobody plays them.
        var venue = chart.Venue ?? (chart._Venue_k__BackingField = new VenueTrack());
        if (chart.LeadVocals is null) chart._LeadVocals_k__BackingField = VocalsTrack.CreateLead();
        if (chart.FourLaneDrums is null) chart._FourLaneDrums_k__BackingField = new FourLaneDrumTrack();
        if (chart.FourLanePad is null) chart._FourLanePad_k__BackingField = GamePadTrack.CreateFourLane();
        if (chart.FiveLanePad is null) chart._FiveLanePad_k__BackingField = GamePadTrack.CreateFiveLane();
        var lead = chart.FiveFretGuitar ?? (chart._FiveFretGuitar_k__BackingField = new FiveFretTrack());
        var second = chart.FiveFretRhythm ?? (chart._FiveFretRhythm_k__BackingField = new FiveFretTrack());

        if (song.Lead is { } leadPart) WriteGuitar(lead, leadPart, SongStem.Guitar);
        if (song.Second is { } secondPart) WriteGuitar(second, secondPart, song.SecondIsBass ? SongStem.Bass : SongStem.Rhythm);
        WriteSections(chart, song.Sections);
        WriteStaging(venue, new Staging(song));
        if (withBand)
        {
            try { WriteBand(chart, new Band(song)); }
            catch (Exception error) { Plugin.Logger.LogWarning($"The drummer and the bassist do not play along in this song. {error}"); }
        }


        chart._endTime = GameMemory.Time(song.End);
        chart._noteEndTime = GameMemory.Time(song.LastNote);
        return chart;
    }

    private static void WriteTempo(SyncTrack track, SongChart song)
    {
        track.TempoMarkers.Clear();
        GameMemory.AddPairs(track.TempoMarkers, song.Tempos.Select(tempo => (tempo.Tick, new Tempo
        {
            MicrosecondsPerQuarter = GameMemory.Time(tempo.PerQuarter),
            PositionInMicroseconds = GameMemory.Time(tempo.Time),
        })).ToList());

        var signatures = new List<(long Tick, TimeSig Signature)>();
        foreach (var (tick, count, unitPower) in song.Signatures)
        {
            long position = 0;
            if (signatures.Count > 0)
            {
                var (lastTick, last) = signatures[^1];
                position = last.PositionInMeasureTicks + last.QuarterTickOffsetToMeasureTicks(tick - lastTick, song.Resolution);
            }

            signatures.Add((tick, new TimeSig
            {
                Numerator = (byte)count, DenominatorExponent = (byte)unitPower, MidiClocksPerClick = 24, Num32ndsPerMidiQuarter = 8, PositionInMeasureTicks = position,
            }));
        }

        track.TimeSigs.Clear();
        GameMemory.AddPairs(track.TimeSigs, signatures);
    }

    private static void WriteGuitar(FiveFretTrack track, GuitarPart part, SongStem stem)
    {
        var levels = new[] { track.Easy, track.Medium, track.Hard, track.Expert };
        for (var level = 0; level < levels.Length; level++)
        {
            var notes = part.Levels[level];
            var gameNotes = TimedCollection<GuitarNote>.Create(notes.Count);
            var gameHeld = TimedCollection<GuitarSustain>.Create(notes.Sum(note => note.Held.Count));
            var heldCount = 0;
            for (var i = 0; i < notes.Count; i++)
            {
                var note = notes[i];
                gameNotes._Ticks_k__BackingField[i] = note.Tick;
                gameNotes._Microseconds_k__BackingField[i] = GameMemory.Time(note.Time);
                gameNotes._Elements_k__BackingField[i] = new GuitarNote
                {
                    LaneMask = (GuitarLaneMask)note.Lanes,
                    LaneCount = CountOf(note.Lanes),
                    Style = (GuitarNoteStyle)(byte)note.Style, // in the same order as the game's
                    SustainCount = (byte)note.Held.Count,
                    SustainIndex = note.Held.Count > 0 ? heldCount : 0,
                };
                foreach (var held in note.Held)
                {
                    gameHeld._Ticks_k__BackingField[heldCount] = held.EndTick;
                    gameHeld._Microseconds_k__BackingField[heldCount] = GameMemory.Time(held.EndTime);
                    gameHeld._Elements_k__BackingField[heldCount++] = new GuitarSustain { LaneMask = (GuitarLaneMask)held.Lanes, LaneCount = CountOf(held.Lanes) };
                }
            }

            levels[level]._Notes_k__BackingField = gameNotes;
            levels[level]._Sustains_k__BackingField = gameHeld;
        }

        GameMemory.AddPairs(track.Powers, Ranges(part.Powers));
        GameMemory.AddPairs(track.Solos, Ranges(part.Solos));
        GameMemory.AddPairs(track.ActiveInstrumentEvents, new[] { (GameMemory.Time(0), stem) });

        static byte CountOf(int lanes) => (byte)System.Numerics.BitOperations.PopCount((uint)lanes);

        static List<(Microseconds, Microseconds)> Ranges(IEnumerable<(long Start, long End)> ranges) =>
            ranges.Select(range => (GameMemory.Time(range.Start), GameMemory.Time(range.End))).ToList();
    }

    /// <summary>What the drummer and the bassist do. The singer's mouth is not in the chart, see <see cref="LoaderHooks"/>.</summary>
    private static void WriteBand(Chart chart, Band band)
    {
        var drums = chart.FourLaneDrums;
        GameMemory.AddPairs(drums.BodyAnimations, band.Drums.Select(drum => (GameMemory.Time(drum.Time), new DrummerBodyAnimation { Type = (DrummerBodyAnimationType)(int)drum.Move, Speed = drum.Speed })).ToList());
        GameMemory.AddPairs(drums.Expert, band.Kicks.Select(kick => (new ChartTime { Ticks = kick.Tick, Microseconds = GameMemory.Time(kick.Time) }, new DrumNote { Lanes = DrumLaneMask.Kick })).ToList());
        if (band.Bass.Count > 0) WriteGuitar(chart.FiveFretRhythm, new GuitarPart(Enumerable.Repeat(band.Bass, SongNotes.LevelCount).ToList(), Array.Empty<(long, long)>(), Array.Empty<(long, long)>()), SongStem.Bass);
    }

    private static void WriteStaging(VenueTrack venue, Staging staging)
    {
        AddWords(venue.CameraCuts, staging.Cuts.Select(cut => (cut, Array.Empty<string>())).ToList());
        AddWords(venue.Lighting, staging.Lights.Select(light => (light.Time, new[] { light.Light })).ToList());
        GameMemory.AddPairs(venue.Moods, staging.Feelings.Select(feeling => (GameMemory.Time(feeling.Time), (Mood)(int)feeling.Feeling)).ToList());
        GameMemory.AddPairs(venue.PerformerPriorities, staging.InFocus.Select(focus => (GameMemory.Time(focus.Time), (PerformerKindFlag)focus.Who)).ToList());
    }

    private static void AddWords(ManagedList<TimedWords> list, IReadOnlyList<(long Time, string[] Words)> events)
    {
        if (events.Count == 0) return;
        var type = GameMemory.ClassOf<TimedWords>();
        var (time, words) = (GameMemory.OffsetOf(type, "Item1"), GameMemory.OffsetOf(type, "Item2"));
        var boxes = new List<Il2CppObjectBase>();
        foreach (var one in events)
        {
            var data = GameMemory.NewBox(type, out var box);
            *(long*)(data + time) = one.Time;
            GameMemory.SetReference(box, (IntPtr)(data + words), IL2CPP.Il2CppObjectBaseToPtrNotNull(new Il2CppStringArray(one.Words)));
            boxes.Add(new TimedWords(box));
        }

        list.AddRange(new Il2CppReferenceArray<TimedWords>(GameMemory.NewArray(type, boxes)), 0, boxes.Count);
    }

    private static void WriteSections(Chart chart, IReadOnlyList<(long Time, string Name)> sections)
    {
        if (sections.Count == 0) return;
        var type = GameMemory.ClassOf<TimedText>();
        var time = GameMemory.OffsetOf(type, "Item1");
        var text = GameMemory.OffsetOf(type, "Item2") + GameMemory.OffsetOf(GameMemory.ClassOf<NonNullString>(), "_value");
        var boxes = new List<Il2CppObjectBase>();
        foreach (var section in sections)
        {
            var data = GameMemory.NewBox(type, out var box);
            *(long*)(data + time) = section.Time;
            GameMemory.SetReference(box, (IntPtr)(data + text), IL2CPP.ManagedStringToIl2Cpp(section.Name));
            boxes.Add(new TimedText(box));
        }

        var list = chart.Sections ?? (chart._Sections_k__BackingField = new ManagedList<TimedText>());
        list.AddRange(new Il2CppReferenceArray<TimedText>(GameMemory.NewArray(type, boxes)), 0, boxes.Count);
    }
}
