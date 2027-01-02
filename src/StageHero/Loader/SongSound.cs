using System.Collections.Concurrent;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;
using FMODUnity;
using Il2CppInterop.Runtime;
using RebirthClient.Common.Audio;

namespace StageHero.Loader;

/// <summary>
/// Plays the recordings of a song through the game's own sound system (FMOD), so that its volumes, missed notes and speeds
/// work as always. While a song gets ready, FMOD asks for each recording, and here it is told which file to play.
/// </summary>
internal static unsafe class SongSound
{
    private const string Fmod = "fmodstudio";
    private const uint Destroyed = 0x2, CreateSound = 0x80, DestroySound = 0x100;
    private const uint NoLoop = 0x1, Flat = 0x8, Stream = 0x80, Sample = 0x100, Raw = 0x1000, OnlyOpen = 0x2000, ExactTime = 0x4000, InMemory = 0x10000000;
    private const uint Milliseconds = 0x1, Bytes = 0x4;

    /// <param name="Mixes">The ones that are made of more than one file.</param>
    private sealed record Playing(IntPtr System, string Title, IReadOnlyDictionary<Recording, string> Files, IReadOnlyDictionary<Recording, MixedRecording> Mixes);

    /// <summary>What FMOD wants to know about a sound without a file. It has more in it than is used here.</summary>
    [StructLayout(LayoutKind.Explicit, Size = 224)]
    private struct About
    {
        [FieldOffset(0)] public int Size;
        [FieldOffset(4)] public uint Length;
        [FieldOffset(12)] public int Channels;
        [FieldOffset(16)] public int Rate;
        [FieldOffset(20)] public int Kind;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct Request
    {
        public IntPtr Name;
        public IntPtr Sound;
        public int Part;
    }

    [UnmanagedFunctionPointer(CallingConvention.StdCall)]
    private delegate int Callback(uint kind, IntPtr song, IntPtr request);

    private const float SecondsToGetReady = 5;

    private static readonly Callback OnCallback = Answer; // in a field, because FMOD keeps using it
    private static readonly IntPtr CallbackAddress = Marshal.GetFunctionPointerForDelegate(OnCallback);
    private static readonly ConcurrentDictionary<IntPtr, Playing> Songs = new();
    private static readonly ConcurrentDictionary<string, Recording?> Names = new();
    private static readonly ConcurrentDictionary<IntPtr, MixedRecording> OpenMixes = new(); // by the sound that plays it

    [ThreadStatic] private static bool _isKnownThread;

    /// <summary>Starts a song, paused. Null if the game no longer wants it.</summary>
    /// <param name="files">If there is more than one for a recording, they are played as one.</param>
    public static SongAudio? Load(string title, IReadOnlyDictionary<Recording, IReadOnlyList<string>> files, float speed, Il2CppSystem.Threading.CancellationToken cancellation)
    {
        var studio = RuntimeManager.StudioSystem;
        Check(FMOD_Studio_System_GetCoreSystem(studio.handle, out var system));
        (files, var length, var leftOut) = OpenFiles.Of(files, file => LengthOf(system, file));
        foreach (var (file, why) in leftOut) Plugin.Logger.LogWarning($"'{title}' plays without {Path.GetFileName(file)}, because that file cannot be opened. {why}");
        var mixes = MixesOf(system, title, files);

        var instance = RuntimeManager.CreateInstance(SongAudio._songEvent);
        if (instance.handle == IntPtr.Zero)
        {
            foreach (var mix in mixes.Values) mix.Done();
            throw new InvalidOperationException("The game's sound system did not start the song.");
        }

        try
        {
            Songs[instance.handle] = new(system, title, files.ToDictionary(parts => parts.Key, parts => parts.Value[0]), mixes);
            Check(FMOD_Studio_EventInstance_SetCallback(instance.handle, CallbackAddress, CreateSound | DestroySound | Destroyed));

            instance.setPaused(true);
            instance.start();
            studio.flushCommands();
            if (FMODExtensions.waitTillReady(instance, cancellation, SecondsToGetReady)) return new SongAudio(instance, title, (int)length, speed);
            if (!cancellation.IsCancellationRequested) throw new TimeoutException("Its sound files took too long to open.");
            Stop();
            return null;
        }
        catch
        {
            Stop();
            throw;
        }

        void Stop()
        {
            instance.stop(FMOD.Studio.STOP_MODE.IMMEDIATE);
            instance.release(); // and then the sound system says that it is gone
        }
    }

    private static IReadOnlyDictionary<Recording, MixedRecording> MixesOf(IntPtr system, string title, IReadOnlyDictionary<Recording, IReadOnlyList<string>> files)
    {
        var mixes = new Dictionary<Recording, MixedRecording>();
        foreach (var (recording, parts) in files.Where(files => files.Value.Count > 1))
        {
            try
            {
                var clock = Stopwatch.StartNew();
                mixes[recording] = MixOf(system, parts);
                Plugin.Logger.LogInfo($"'{title}' has {parts.Count} files for {recording.ToString().ToLowerInvariant()}. They are one now, after {clock.Elapsed.TotalSeconds:0.0} s.");
            }
            catch (Exception error) { Plugin.Logger.LogWarning($"Only a part of {recording.ToString().ToLowerInvariant()} can be heard in '{title}', because its files could not be put together. {error.Message}"); }
        }

        return mixes;
    }

    /// <summary>The sound system reads the files into memory, each on its own thread, and lets go of them when they are added up.</summary>
    private static MixedRecording MixOf(IntPtr system, IReadOnlyList<string> files)
    {
        var sounds = new IntPtr[files.Count];
        try
        {
            var parts = new Samples[files.Count];
            Parallel.For(0, files.Count, i =>
            {
                Check(FMOD_System_CreateSound(system, Text(files[i]), NoLoop | Flat | Sample | ExactTime, IntPtr.Zero, out sounds[i]));
                Check(FMOD_Sound_GetFormat(sounds[i], out _, out var kind, out var channels, out _));
                Check(FMOD_Sound_GetDefaults(sounds[i], out var rate, out _));
                Check(FMOD_Sound_GetLength(sounds[i], out var bytes, Bytes));
                if (!Enum.IsDefined((SampleKind)kind) || channels < 1 || rate < 1) throw new NotSupportedException($"{Path.GetFileName(files[i])} is of a kind that cannot be added up.");
                Check(FMOD_Sound_Lock(sounds[i], 0, bytes, out var at, out _, out var had, out _));
                Check(FMOD_Sound_Unlock(sounds[i], at, IntPtr.Zero, had, 0)); // nothing is changed, and it stays where it is until it is released
                parts[i] = new Samples(at, had / channels / (kind == (int)SampleKind.Short ? 2 : 4), channels, (int)MathF.Round(rate), (SampleKind)kind);
            });
            var best = parts.Max(part => part.Rate);
            var mix = new MixedRecording(SoundMix.FramesOf(parts, best), best);
            SoundMix.Mix(parts, (short*)mix.At, mix.Frames, best);
            return mix;
        }
        finally
        {
            foreach (var sound in sounds) if (sound != IntPtr.Zero) _ = FMOD_Sound_Release(sound);
        }
    }

    private static IntPtr Open(IntPtr system, MixedRecording mix)
    {
        var about = new About { Size = sizeof(About), Length = mix.Bytes, Channels = SoundMix.Channels, Rate = mix.Rate, Kind = (int)SampleKind.Short };
        mix.Use();
        try
        {
            Check(FMOD_System_CreateSoundInMemory(system, mix.At, NoLoop | Flat | Stream | Raw | InMemory, ref about, out var sound));
            OpenMixes[sound] = mix;
            return sound;
        }
        catch
        {
            mix.Done();
            throw;
        }
    }

    /// <summary>In milliseconds.</summary>
    private static uint LengthOf(IntPtr system, string file)
    {
        Check(FMOD_System_CreateSound(system, Text(file), OnlyOpen | ExactTime, IntPtr.Zero, out var sound));
        try
        {
            Check(FMOD_Sound_GetLength(sound, out var length, Milliseconds));
            return length;
        }
        finally { _ = FMOD_Sound_Release(sound); }
    }

    /// <summary>Comes from FMOD, on its own thread. Nothing may be thrown at it.</summary>
    private static int Answer(uint kind, IntPtr song, IntPtr data)
    {
        try
        {
            var request = (Request*)data;
            switch (kind)
            {
                case CreateSound:
                    (request->Sound, request->Part) = (IntPtr.Zero, -1); // silent, unless there is a file
                    if (!Songs.TryGetValue(song, out var playing)) break;
                    if (RecordingFor(Marshal.PtrToStringUTF8(request->Name) ?? "") is not { } recording || !playing.Files.TryGetValue(recording, out var file)) break;
                    if (playing.Mixes.TryGetValue(recording, out var mix))
                    {
                        request->Sound = Open(playing.System, mix);
                        break;
                    }

                    Check(FMOD_System_CreateSound(playing.System, Text(file), NoLoop | Flat | Stream | ExactTime, IntPtr.Zero, out request->Sound));
                    break;
                case DestroySound:
                    if (request->Sound == IntPtr.Zero) break;
                    OpenMixes.TryRemove(request->Sound, out var open); // before the sound goes, because the next one can get its number
                    _ = FMOD_Sound_Release(request->Sound);
                    open?.Done();
                    break;
                case Destroyed:
                    if (Songs.TryRemove(song, out var over)) foreach (var each in over.Mixes.Values) each.Done();
                    break;
            }
        }
        catch (Exception error) { Plugin.Logger.LogError($"A recording of an added song could not be played. {error.Message}"); }

        return 0;
    }

    private static Recording? RecordingFor(string name) => Names.GetOrAdd(name, static name =>
    {
        if (!_isKnownThread) IL2CPP.il2cpp_thread_attach(IL2CPP.il2cpp_domain_get());
        _isKnownThread = true;
        var recording = (Recording)(int)SongAudio.ProgrammerInstrumentToStem(name);
        return Enum.IsDefined(recording) ? recording : null;
    });

    private static byte[] Text(string text) => Encoding.UTF8.GetBytes(text + '\0');

    private static void Check(int result)
    {
        if (result != 0) throw new InvalidOperationException($"The game's sound system gave error {result}.");
    }

    [DllImport(Fmod)] private static extern int FMOD_Studio_System_GetCoreSystem(IntPtr studio, out IntPtr system);
    [DllImport(Fmod)] private static extern int FMOD_Studio_EventInstance_SetCallback(IntPtr song, IntPtr callback, uint kinds);
    [DllImport(Fmod)] private static extern int FMOD_System_CreateSound(IntPtr system, byte[] file, uint mode, IntPtr extra, out IntPtr sound);
    [DllImport(Fmod, EntryPoint = "FMOD_System_CreateSound")] private static extern int FMOD_System_CreateSoundInMemory(IntPtr system, IntPtr memory, uint mode, ref About about, out IntPtr sound);
    [DllImport(Fmod)] private static extern int FMOD_Sound_Release(IntPtr sound);
    [DllImport(Fmod)] private static extern int FMOD_Sound_GetFormat(IntPtr sound, out int type, out int kind, out int channels, out int bits);
    [DllImport(Fmod)] private static extern int FMOD_Sound_GetDefaults(IntPtr sound, out float rate, out int priority);
    [DllImport(Fmod)] private static extern int FMOD_Sound_Lock(IntPtr sound, uint from, uint bytes, out IntPtr at, out IntPtr rest, out uint had, out uint hadOfRest);
    [DllImport(Fmod)] private static extern int FMOD_Sound_Unlock(IntPtr sound, IntPtr at, IntPtr rest, uint had, uint hadOfRest);
    [DllImport(Fmod)] private static extern int FMOD_Sound_GetLength(IntPtr sound, out uint length, uint unit);

    /// <summary>Uses the sound system that came with the game.</summary>
    public static void FindSoundSystem() => NativeLibrary.SetDllImportResolver(typeof(SongSound).Assembly, static (name, _, _) =>
        name == Fmod && NativeLibrary.TryLoad(Path.Combine(BepInEx.Paths.GameDataPath, "Plugins", "x86_64", "fmodstudio.dll"), out var library) ? library : IntPtr.Zero);
}
