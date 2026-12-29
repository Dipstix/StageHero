using System.Runtime.CompilerServices;
using HarmonyLib;
using RebirthClient.Common.Cosmetics.Templates;
using RebirthClient.Venues.Common;
using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.Animations;

namespace StageHero.Play;

/// <summary>
/// The cameras of the game that belong to the boss. Every performer brings their own, but the game only knows what kind of
/// performer a camera is for. In a battle there are two lead guitarists, so half of its shots of "the guitarist" are of the wrong one.
/// </summary>
/// <remarks>It has a hook of its own. When a game update breaks this, the bosses are still there and only the shots are less good.</remarks>
internal sealed class BossShots
{
    /// <summary>
    /// Those that show the boss well in all seven venues. On which side a boss stands is up to the game, and from there some of
    /// the others are inside a wall, or behind a pillar or a chandelier. And some have the face behind the crowd meter, or show the top of a hat.
    /// </summary>
    private static readonly string[] Good =
    {
        "detatchedzoom1", FromAfar, FromBelow, "Topleft new", "Spine- new_shake4",
    };

    private const string FromAfar = "Front Left Far";
    private const string FromBelow = "Coolzoom_2";

    /// <summary>The one that has something in the way in the venue of that boss: a wall in the bar and candles in the cathedral when they stand on the right, and a pillar in the skate park on the left.</summary>
    private static readonly Dictionary<string, string> Blocked = new() { ["kickflip"] = FromBelow, ["lorraine"] = FromAfar, ["choirmaster"] = FromAfar };

    private static BossShots? _shots;
    private readonly Func<string?> _figure;
    private readonly Func<GuitaristPerformerTemplate?> _boss;
    private readonly List<VenueCamera> _own = new(); // the good ones, or all if the game has given them other names
    private IntPtr _owner;

    private BossShots(Func<string?> figure, Func<GuitaristPerformerTemplate?> boss) => (_figure, _boss) = (figure, boss);

    /// <summary>Throws if the game no longer has what this needs.</summary>
    /// <param name="figure">Which boss it is.</param>
    /// <param name="boss">Who to show, or null if every shot is fine as it is.</param>
    public static void Apply(Func<string?> figure, Func<GuitaristPerformerTemplate?> boss)
    {
        foreach (var method in AccessTools.GetDeclaredMethods(typeof(BossShots))) RuntimeHelpers.PrepareMethod(method.MethodHandle);
        Hooking.HookAll($"{Plugin.Id}.shots", typeof(BossShots), hook => hook(typeof(VenueCameraManager), "ActivateCamera", nameof(BeforeShot), null));
        _shots = new BossShots(figure, boss);
    }

    /// <summary>The game has chosen a camera.</summary>
    private static void BeforeShot(VenueCameraManager __instance, ref VenueCamera cam)
    {
        try
        {
            if (cam != null && _shots?._boss() is { } boss) cam = _shots.InsteadOf(cam, boss.Pointer, __instance);
        }
        catch (Exception error)
        {
            _shots = null;
            Plugin.Logger.LogError($"The other guitarist can be shown in place of the boss until the game is restarted. {error}");
        }
    }

    /// <returns>The same camera, or a good one of the boss if it is of another guitarist or does not show them well.</returns>
    private VenueCamera InsteadOf(VenueCamera camera, IntPtr boss, VenueCameraManager all)
    {
        if (PerformerIn(camera) is not { } performer || (performer == boss && IsGood(camera))) return camera;
        if (_owner != boss || _own.Any(each => each == null)) // they stay with one performer for the whole song, and the next one can be at the same address
        {
            _owner = boss;
            _own.Clear();
            var theirs = all._allVenueCameras.Where(each => each != null && PerformerIn(each) == boss).ToList();
            var good = theirs.Where(IsGood).ToList();
            _own.AddRange(good.Count > 0 ? good : theirs);
            Plugin.Logger.LogDebug($"{theirs.Count} cameras of the venue belong to the boss, and {good.Count} of them show them well.");
        }

        var current = all._currentlyActiveCamera;
        var choice = Spotlight.Instead(_own.Select(each => each.Pointer).ToList(), current == null ? IntPtr.Zero : current.Pointer, UnityEngine.Random.value);
        return choice is { } index ? _own[index] : camera;
    }

    private bool IsGood(VenueCamera camera)
    {
        var name = camera.name.Trim();
        return Good.Contains(name) && (_figure() is not { } figure || Blocked.GetValueOrDefault(figure) != name);
    }

    /// <summary>The guitarist in the picture of this camera, or null if it is of someone else or of the whole band.</summary>
    private static IntPtr? PerformerIn(VenueCamera camera) => PerformerOf(camera.transform) ?? PerformerOf(camera.GetComponent<CinemachineCamera>() is { } lens ? lens.Follow : null);

    /// <summary>The game takes the cameras out of their performer, and ties them, or what they look at, to a bone.</summary>
    private static IntPtr? PerformerOf(Transform? part)
    {
        if (part == null) return null;
        if (part.GetComponentInParent<GuitaristPerformerTemplate>(true) is { } performer) return performer.Pointer;
        if (part.GetComponentInParent<ParentConstraint>(true) is not { sourceCount: > 0 } tie) return null;
        var bone = tie.GetSource(0).sourceTransform;
        return bone == null ? null : bone.GetComponentInParent<GuitaristPerformerTemplate>(true)?.Pointer;
    }
}
