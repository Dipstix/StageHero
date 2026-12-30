using RebirthClient.Common.Visuals.Highway;
using StageHero.Play;

namespace StageHero.Looks;

/// <summary>Tells our effects when a note is hit. The game's own frets show it too, so that is where this listens.</summary>
internal static class HitWatch
{
    private static IntPtr _frets;
    private static Action<int>? _hit;

    /// <summary>Throws if the game no longer has that place.</summary>
    public static void Apply() => Hooking.HookAll($"{Plugin.Id}.hits", typeof(HitWatch), hook => hook(typeof(FretArray), "TriggerHitMask", null, nameof(AfterHit)));

    /// <param name="hit">Gets each fret of a note that was hit, from 0 for green.</param>
    public static void Follow(Highway highway, Action<int> hit) => (_frets, _hit) = (highway.FretArray.Pointer, hit);

    public static void Stop() => (_frets, _hit) = (IntPtr.Zero, null);

    private static void AfterHit(FretArray __instance, int __0)
    {
        if (_hit is not { } hit || __instance.Pointer != _frets) return;
        try { for (var fret = 0; fret < 5; fret++) if ((__0 >> fret & 1) != 0) hit(fret); }
        catch (Exception error)
        {
            Stop();
            Plugin.Logger.LogError($"Notes that are hit have no effect of ours in this song. {error}");
        }
    }
}
