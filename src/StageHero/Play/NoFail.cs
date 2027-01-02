using RebirthClient.Common;
using RebirthClient.Common.Menu;
using RebirthClient.Gameplay.Menu;
using UnityEngine;

namespace StageHero.Play;

/// <summary>Stage Tour's own No Fail. It is one switch for the whole game, which the game saves.</summary>
internal static class NoFail
{
    private static IntPtr _switch;
    private static float _shownAt;

    /// <summary>False also if the game does not say.</summary>
    public static bool IsOn
    {
        get
        {
            try { return GlobalVariables.SettingsManager.Container.NoFail; }
            catch (Exception) { return false; }
        }
        set
        {
            try { GlobalVariables.SettingsManager.Container.NoFail = value; }
            catch (Exception error) { Plugin.Logger.LogWarning($"No Fail could not be changed. {error}"); }
        }
    }

    /// <summary>The fail menu has come up.</summary>
    public static void AfterFailMenu(FailMenu __instance) => (_switch, _shownAt) = (__instance._noFailToggle?.Pointer ?? IntPtr.Zero, Time.unscaledTime);

    /// <returns>False if the game must leave its switch alone.</returns>
    public static bool BeforeSwitch(ToggleField __instance, ref bool __result)
    {
        if (_switch == IntPtr.Zero || __instance.Pointer != _switch || !StrayPress.IsOne(Time.unscaledTime - _shownAt)) return true;
        __result = true; // the press is used up
        return false;
    }
}
