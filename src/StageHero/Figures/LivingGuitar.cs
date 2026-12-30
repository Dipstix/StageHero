using StageHero.Look;
using StageHero.Looks;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace StageHero.Figures;

/// <summary>What is alive on the guitar of a boss: light on its own shape, and what flies around it. The guitar below it stays as it is.</summary>
/// <remarks><see cref="StageShow"/> tells these effects how the song goes, like all others.</remarks>
internal static class LivingGuitar
{
    /// <summary>The effects: the first lies on the guitar, and the second is in the air around it.</summary>
    private const string Skin = "Guitars/Skin", Air = "Guitars/Air";

    private static readonly int Boss = Shader.PropertyToID("_Boss"), Main = Shader.PropertyToID("_Main");

    /// <summary>The effects work here.</summary>
    public static bool IsThere => Effects.Has(Skin) && Effects.Has(Air);

    /// <summary>Hangs them on a guitar. Throws if that does not work, but then what was made is in the list already.</summary>
    /// <param name="shape">The guitar itself.</param>
    /// <param name="colors">The picture of its colours.</param>
    /// <param name="made">Gets everything that somebody has to destroy later.</param>
    public static void Hang(string boss, Mesh shape, Texture colors, Transform on, int layer, uint lights, Action<Object> made)
    {
        var air = EffectThing.MeshOf(Air);
        made(air);
        var room = shape.bounds;
        room.Expand(1.5f); // it flies around
        air.bounds = room;
        foreach (var (effect, mesh) in new[] { (Skin, shape), (Air, air) })
        {
            var look = EffectThing.MaterialOf(effect);
            made(look);
            look.SetFloat(Boss, EffectShape.GuitarNumber(boss));
            if (effect == Skin) look.SetTexture(Main, colors);
            var thing = new GameObject($"Stage Hero {effect}") { layer = layer };
            made(thing);
            thing.transform.SetParent(on, false);
            thing.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = thing.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = look;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            renderer.renderingLayerMask = lights;
        }
    }
}
