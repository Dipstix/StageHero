using HarmonyLib;
using RebirthClient.Common.Menu;
using RebirthClient.Common.Visuals.Highway;
using RebirthClient.Gameplay.Menu;
using RebirthClient.Persistent;
using UnityEngine;

namespace StageHero.Play;

/// <summary>
/// Small changes to the game itself, in every song and not only in the career. Each can be turned off in the settings file.
/// They never change which notes are hit.
/// </summary>
internal sealed class Tweaks
{
    private static Tweaks? _active;

    private readonly List<HeldFret> _frets = new();

    private Func<bool> _steadyFrets = () => true; // asked for each new highway

    private Tweaks() { }

    /// <summary>Each tweak stands alone: one that no longer fits the game is left out, and the log says so.</summary>
    public static Tweaks Apply(bool skipIntro, Func<bool> steadyFrets)
    {
        var tweaks = _active = new Tweaks { _steadyFrets = steadyFrets };
        var harmony = new Harmony(Plugin.Id + ".tweaks");
        if (skipIntro) Try("The intro videos cannot be skipped", () => harmony.Hook(typeof(Tweaks), typeof(IntroContainer), "Start", prefix: nameof(SkipIntro)));
        Try("The No Fail switch cannot be kept from a stray press", () =>
        {
            harmony.Hook(typeof(NoFail), typeof(FailMenu), "OnEnable", postfix: nameof(NoFail.AfterFailMenu));
            harmony.Hook(typeof(NoFail), typeof(ToggleField), "OnSubmit", prefix: nameof(NoFail.BeforeSwitch));
        });
        Try("Held frets cannot be kept steady", () => harmony.Hook(typeof(Tweaks), typeof(Fret), "Awake", postfix: nameof(AddFret)));
        return tweaks;
    }

    /// <summary>Call this after the game has moved its frets, right before they are drawn.</summary>
    public void LateUpdate()
    {
        for (var i = _frets.Count - 1; i >= 0; i--) if (!_frets[i].Hold()) _frets.RemoveAt(i);
    }

    private static void Try(string problem, Action action)
    {
        try { action(); }
        catch (Exception error) { Plugin.Logger.LogWarning($"{problem} in this version of Stage Tour. {error}"); }
    }

    /// <summary>Ends the videos the way the game does after the last one, before the first one starts.</summary>
    private static bool SkipIntro(IntroContainer __instance)
    {
        try
        {
            __instance.FinishSequence();
            return false;
        }
        catch (Exception error)
        {
            Plugin.Logger.LogWarning($"The intro videos could not be skipped. {error}");
            return true;
        }
    }

    private static void AddFret(Fret __instance) => Try("A fret cannot be kept steady", () =>
    {
        if (_active!._steadyFrets() && __instance.transform.Find("Inner") is { } button) _active._frets.Add(new HeldFret(__instance, button));
    });

    /// <summary>
    /// One fret at the bottom of a highway. The game throws the button in it up with each hit and strum, also if it is held
    /// down, so it seems to be let go again and again. Here it stays down for as long as it is held.
    /// </summary>
    private sealed class HeldFret
    {
        private readonly Fret _fret;
        private readonly Transform _button;
        private readonly Vector3 _rest;

        public HeldFret(Fret fret, Transform button)
        {
            (_fret, _button, _rest) = (fret, button, button.localPosition);

            // The glow of a held fret is made of sparks that start again up to ten times a second, which makes it blink. Now they fly once for each press.
            foreach (var sparks in fret.GetComponentsInChildren<ParticleSystem>(true))
            {
                if (!IsForPress(sparks.transform)) continue;
                var main = sparks.main;
                main.loop = false;
            }

            bool IsForPress(Transform part) => part != null && part != fret.transform && (part.name is "VFX_FretPress" or "VFX_SP_FretPress" || IsForPress(part.parent));
        }

        /// <returns>False if the fret is gone.</returns>
        public bool Hold()
        {
            if (_fret == null || _button == null) return false;
            if (_fret._pressed) _button.localPosition = _rest;
            return true;
        }
    }
}
