using StageHero.Look;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace StageHero.Looks;

/// <summary>One of our effects on a highway: its own shape, drawn with its own shader. Notes hide what is behind them, and the far end fades with the lane.</summary>
internal sealed class EffectThing
{
    private readonly GameObject _thing;
    private readonly Mesh _mesh;
    private readonly Material _material;

    /// <summary>Throws if the game or the graphics card does not have what it needs.</summary>
    /// <param name="effect">Its name, such as "Lanes/Deep".</param>
    /// <param name="highway">What moves with the highway, and has the frets in its middle.</param>
    /// <param name="layer">The layer of what draws the lane itself.</param>
    /// <param name="lights">And its layers for the light.</param>
    public EffectThing(string effect, Transform highway, int layer, uint lights)
    {
        IsForPower = effect.StartsWith("Power/");
        _material = MaterialOf(effect);
        try
        {
            _mesh = MeshOf(effect);
            _thing = new GameObject($"Stage Hero {effect}") { layer = layer };
            _thing.transform.SetParent(highway, false);
            _thing.AddComponent<MeshFilter>().sharedMesh = _mesh;
            var renderer = _thing.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = _material;
            renderer.renderingLayerMask = lights;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            _thing.SetActive(!IsForPower);
        }
        catch
        {
            Destroy(); // what there is of it already
            throw;
        }
    }

    /// <summary>There is only something to see of it while Stage Power is on.</summary>
    public bool IsForPower { get; }

    public void Show(bool isShown)
    {
        if (_thing.activeSelf != isShown) _thing.SetActive(isShown);
    }

    public void Destroy()
    {
        foreach (var made in new Object?[] { _thing, _mesh, _material }) if (made != null) Object.Destroy(made);
    }

    public static Material MaterialOf(string effect) => Effects.Make(effect) ?? throw new InvalidOperationException($"There is no effect '{effect}' here.");

    /// <summary>The shape of an effect. Our effects move their points themselves, so the game cannot know where they are, and must not leave the shape out.</summary>
    /// <param name="kind">For notes, see <see cref="EffectShape.For"/>.</param>
    public static Mesh MeshOf(string effect, int kind = 0, bool isOpen = false)
    {
        var shape = EffectShape.For(effect, kind, isOpen);
        var (places, normals, extras) = (shape.Places, shape.Normals, shape.Extras);
        var points = places.Length / 3;
        var (at, to, more) = (new Vector3[points], new Vector3[points], new Vector4[points]);
        for (var i = 0; i < points; i++)
        {
            at[i] = new Vector3(places[i * 3], places[i * 3 + 1], places[i * 3 + 2]);
            to[i] = new Vector3(normals[i * 3], normals[i * 3 + 1], normals[i * 3 + 2]);
            more[i] = new Vector4(extras[i * 4], extras[i * 4 + 1], extras[i * 4 + 2], extras[i * 4 + 3]);
        }

        return new Mesh
        {
            name = $"Stage Hero {effect}", hideFlags = HideFlags.DontUnloadUnusedAsset,
            vertices = at, normals = to, tangents = more, triangles = shape.Corners, bounds = new Bounds(new Vector3(0, 0, 12), Vector3.one * 60),
        };
    }
}
