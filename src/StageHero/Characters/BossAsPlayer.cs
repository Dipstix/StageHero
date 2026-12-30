using System.Runtime.CompilerServices;
using HarmonyLib;
using RebirthClient.Common.Cosmetics.Templates;
using RebirthClient.Venues.Common;
using StageHero.Figures;
using StageHero.Play;

namespace StageHero.Characters;

/// <summary>Turns the player's performer into the boss that they picked. The one that they play against is a figure of its own, see <see cref="BossOnStage"/>, so the two can even be the same.</summary>
/// <remarks>It has a hook of its own. When a game update breaks this, only the bosses cannot be picked.</remarks>
internal static class BossAsPlayer
{
    private static SongPlayer? _player;
    private static BossFigure? _figure;

    /// <summary>Throws if the game no longer has what this needs.</summary>
    public static void Apply(SongPlayer player)
    {
        foreach (var method in AccessTools.GetDeclaredMethods(typeof(BossAsPlayer))) RuntimeHelpers.PrepareMethod(method.MethodHandle);
        Hooking.HookAll($"{Plugin.Id}.playable", typeof(BossAsPlayer), hook => hook(typeof(GuitaristPerformerTemplate), "OnInitialized", null, nameof(AfterPerformer)));
        _player = player;
        player.ClearPlayersBoss = Clear;
    }

    /// <summary>Someone with a guitar or a bass has come on stage. After a restart they all come again.</summary>
    private static void AfterPerformer(GuitaristPerformerTemplate __instance)
    {
        if (_player is not { Active: true, Casting: { } casting, Cast: { Pick.Boss: { } boss } cast }) return;
        try
        {
            if (__instance.GetComponent<PersonaProfileReference>() is not { } who || !casting.IsPlayer(who.Profile?.Pointer)) return;
            Clear();
            _figure = new BossFigure(__instance.transform, boss);
            _figure.PutOn();
            _figure.Wake();
            Plugin.Logger.LogInfo($"On stage in {cast.Campaign}: the boss '{boss}' in place of the usual character. Boss figures now: {BossFigure.Count}. {_figure.Took}");
        }
        catch (Exception error)
        {
            Plugin.Logger.LogError($"The boss for {cast.Campaign}, '{boss}', could not be put on stage, so the usual character plays. {error}");
        }
    }

    private static void Clear()
    {
        if (_figure is null) return;
        try
        {
            _figure.Clear();
            Plugin.Logger.LogInfo($"The boss that the player was is cleared away. Boss figures now: {BossFigure.Count}.");
        }
        catch (Exception error) { Plugin.Logger.LogError($"The boss that the player was could not be cleared away. {error}"); }
        _figure = null;
    }
}
