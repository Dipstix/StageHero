using System.Runtime.CompilerServices;
using HarmonyLib;
using RebirthClient.Common.Cosmetics.Templates;
using RebirthClient.Common.Players;
using RebirthClient.Venues.Common;
using StageHero.Figures;
using StageHero.Play;
using UnityEngine;

namespace StageHero.Characters;

/// <summary>Gives the player's performer the guitar of a boss in a career song, whoever that performer is. Only a boss that the player picked keeps their own.</summary>
/// <remarks>It has a hook of its own. When a game update breaks this, the performer has their usual guitar.</remarks>
internal static class GuitarOnStage
{
    /// <summary>For trying out a guitar without the shop, such as "kickflip". It is an environment variable, so that players have no file or setting that they do not need.</summary>
    private const string Variable = "STAGEHERO_GUITAR";

    private static SongPlayer? _player;
    private static BossGuitar? _guitar;

    /// <summary>The player wants the guitar of a boss in the next song.</summary>
    public static bool IsWanted => Wanted is not null;

    private static GuitarFit? Wanted => GuitarFit.Find(Environment.GetEnvironmentVariable(Variable)) ?? GuitarFit.Find(_player?.WornGuitar());

    /// <summary>Throws if the game no longer has what this needs.</summary>
    public static void Apply(SongPlayer player)
    {
        foreach (var type in new[] { typeof(GuitarOnStage), typeof(BossGuitar) })
        foreach (var method in AccessTools.GetDeclaredMethods(type)) RuntimeHelpers.PrepareMethod(method.MethodHandle);
        Hooking.HookAll($"{Plugin.Id}.guitar", typeof(GuitarOnStage), hook => hook(typeof(GuitaristPerformerTemplate), "OnInitialized", null, nameof(AfterPerformer)));
        _player = player;
        player.ClearPlayersGuitar = Clear;
    }

    /// <summary>Someone with a guitar or a bass has come on stage. After a restart they all come again.</summary>
    private static void AfterPerformer(GuitaristPerformerTemplate __instance)
    {
        if (_player is not { Active: true, Profile: { } profile } || _player.Cast is { Pick.Boss: not null }) return;
        var isAir = _player.CheatsNow.HidesGuitar;
        if (Wanted is not { } fit)
        {
            if (isAir) TryAir(__instance, profile);
            return;
        }

        try
        {
            if (__instance.GetComponent<PersonaProfileReference>()?.Profile?.Pointer != profile.Pointer) return;
            if (isAir)
            {
                TryAir(__instance, profile);
                return;
            }

            Clear();
            var usual = __instance.SpawnedInstrumentName;
            _guitar = new BossGuitar(__instance, fit);
            var sizes = _guitar.Sizes;
            _guitar.PutOn();
            Plugin.Logger.LogInfo($"On stage: the player has the guitar of '{fit.Boss}' in place of '{usual}', and holds it like '{fit.HeldLike}'. Guitars of bosses now: {BossGuitar.Count}. {sizes} {_guitar.Took}");
        }
        catch (Exception error)
        {
            Plugin.Logger.LogError($"The guitar of '{fit.Boss}' could not be put on stage, so the player has their usual one. {error}");
            Clear();
        }
    }

    /// <summary>The performer plays on nothing. The hands still go where the guitar would be.</summary>
    private static void TryAir(GuitaristPerformerTemplate performer, Profile profile)
    {
        try
        {
            if (performer.GetComponent<PersonaProfileReference>()?.Profile?.Pointer != profile.Pointer) return;
            Clear();
            foreach (var part in performer.GetComponentInChildren<GuitarAndBassCosmeticInfo>(true).GetComponentsInChildren<Renderer>(true)) part.enabled = false;
            Plugin.Logger.LogInfo("On stage: the player plays air guitar.");
        }
        catch (Exception error) { Plugin.Logger.LogError($"The player could not play air guitar, so they have their guitar. {error}"); }
    }

    private static void Clear()
    {
        if (_guitar is null) return;
        try
        {
            _guitar.Clear();
            Plugin.Logger.LogInfo($"The guitar of the player is cleared away. Guitars of bosses now: {BossGuitar.Count}.");
        }
        catch (Exception error) { Plugin.Logger.LogError($"The guitar of the player could not be cleared away. {error}"); }
        _guitar = null;
    }
}
