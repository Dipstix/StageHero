using System.Runtime.CompilerServices;
using HarmonyLib;

namespace StageHero.Play;

internal static class Hooking
{
    public delegate void AddHook(Type type, string method, string? prefix, string? postfix);

    /// <summary>All of them, or none if one fails.</summary>
    /// <param name="ours">The class with the methods of the mod.</param>
    public static void HookAll(string id, Type ours, Action<AddHook> apply)
    {
        var harmony = new Harmony(id);
        try { apply((type, method, prefix, postfix) => harmony.Hook(ours, type, method, prefix, postfix)); }
        catch
        {
            harmony.UnpatchSelf();
            throw;
        }
    }

    /// <summary>Runs methods of the mod before or after one of the game's. Throws if the game no longer has that method, or something that ours use.</summary>
    /// <param name="ours">The class with the methods of the mod.</param>
    public static void Hook(this Harmony harmony, Type ours, Type type, string method, string? prefix = null, string? postfix = null) => harmony.Patch(
        AccessTools.Method(type, method) ?? throw new MissingMethodException(type.FullName, method), Ready(ours, prefix), Ready(ours, postfix));

    /// <summary>Compiles it now. If the game has changed that fails here, and not in the middle of a song, where it would stop the game's own method.</summary>
    private static HarmonyMethod? Ready(Type ours, string? name)
    {
        if (name is null) return null;
        var method = AccessTools.Method(ours, name);
        RuntimeHelpers.PrepareMethod(method.MethodHandle);
        return new HarmonyMethod(method);
    }
}
