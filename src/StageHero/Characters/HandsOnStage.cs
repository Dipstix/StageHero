using System.Runtime.CompilerServices;
using HarmonyLib;
using RebirthClient.Common.Cosmetics.Templates;
using RebirthClient.Venues.Common;
using StageHero.Play;

namespace StageHero.Characters;

/// <summary>Finds the player's performer in a career song, whose fingers burn during a long streak (see <see cref="Looks.HandFire"/>). A boss that the player picked has the same hands.</summary>
/// <remarks>It has a hook of its own. When a game update breaks this, only the frets burn.</remarks>
internal static class HandsOnStage
{
    private static SongPlayer? _player;

    /// <summary>Throws if the game no longer has what this needs.</summary>
    public static void Apply(SongPlayer player)
    {
        foreach (var method in AccessTools.GetDeclaredMethods(typeof(HandsOnStage))) RuntimeHelpers.PrepareMethod(method.MethodHandle);
        Hooking.HookAll($"{Plugin.Id}.hands", typeof(HandsOnStage), hook => hook(typeof(GuitaristPerformerTemplate), "OnInitialized", null, nameof(AfterPerformer)));
        _player = player;
    }

    /// <summary>Someone with a guitar or a bass has come on stage. After a restart they all come again.</summary>
    private static void AfterPerformer(GuitaristPerformerTemplate __instance)
    {
        if (_player is not { Active: true, Lanes: { } lanes, Profile: { } profile }) return;
        try { if (__instance.GetComponent<PersonaProfileReference>()?.Profile?.Pointer == profile.Pointer) lanes.Performer = __instance.transform; }
        catch (Exception error) { Plugin.Logger.LogWarning($"The hands on stage do not burn in this song, because the performer was not found. {error}"); }
    }
}
