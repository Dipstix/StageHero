using System.Collections.Concurrent;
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
    private const uint NoLoop = 0x1, Flat = 0x8, Stream = 0x80, OnlyOpen = 0x2000, ExactTime = 0x4000;
    private const uint Milliseconds = 0x1;

    private sealed record Playing(IntPtr System, string Title, IReadOnlyDictionary<Recording, string> Files);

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

    [ThreadStatic] private static bool _isKnownThread;

    /// <summary>Starts a song, paused. Null if the game no longer wants it.</summary>
    public static SongAudio? Load(string title, IReadOnlyDictionary<Recording, string> files, float speed, Il2CppSystem.Threading.CancellationToken cancellation)
    {
        if (files.Count == 0) throw new InvalidOperationException("There is nothing to play.");

        var studio = RuntimeManager.StudioSystem;
        Check(FMOD_Studio_System_GetCoreSystem(studio.handle, out var system));
        var length = files.Values.Max(file => LengthOf(system, file));

        var instance = RuntimeManager.CreateInstance(SongAudio._songEvent);
        if (instance.handle == IntPtr.Zero) throw new InvalidOperationException("The game's sound system did not start the song.");
        try
        {
            Songs[instance.handle] = new(system, title, files);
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
                    Check(FMOD_System_CreateSound(playing.System, Text(file), NoLoop | Flat | Stream | ExactTime, IntPtr.Zero, out request->Sound));
                    break;
                case DestroySound:
                    if (request->Sound != IntPtr.Zero) _ = FMOD_Sound_Release(request->Sound);
                    break;
                case Destroyed:
                    Songs.TryRemove(song, out _);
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
    [DllImport(Fmod)] private static extern int FMOD_Sound_Release(IntPtr sound);
    [DllImport(Fmod)] private static extern int FMOD_Sound_GetLength(IntPtr sound, out uint length, uint unit);

    /// <summary>Uses the sound system that came with the game.</summary>
    public static void FindSoundSystem() => NativeLibrary.SetDllImportResolver(typeof(SongSound).Assembly, static (name, _, _) =>
        name == Fmod && NativeLibrary.TryLoad(Path.Combine(BepInEx.Paths.GameDataPath, "Plugins", "x86_64", "fmodstudio.dll"), out var library) ? library : IntPtr.Zero);
}
