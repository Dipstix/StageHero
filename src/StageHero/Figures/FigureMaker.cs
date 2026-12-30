using System.Runtime.InteropServices;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using StageHero.Look;
using UnityEngine;
using Object = UnityEngine.Object;

namespace StageHero.Figures;

/// <summary>Turns our models into things of the game that are lit like everyone else on the stage, and takes them away again.</summary>
internal sealed class FigureMaker
{
    /// <summary>What the stage lights for performers shine on. A few of the game's people are not in it, and stand in the dark.</summary>
    public const uint LitAsPerformer = 8;

    /// <summary>The shader of most of the game's people. A few have a simpler one, without glow and with other pictures.</summary>
    private const string FullShader = "Art/Character_Advanced";

    /// <summary>How the light falls on a boss, with the numbers of most of the game's people, except for the brightness. Some have others, and a boss must look the same in place of anyone.</summary>
    private static readonly (string Name, float Value)[] Light =
    {
        ("_highlight1", 8), ("_stylized_light", 3.86f), ("_Stylized_light_contol", 3), ("_Stylized_lighting_Opacity", 0.81f),
        ("_AO_Amount", 0.71f), ("_AO_Power", 0), ("_Shading_amount", 4.54f), ("_Shading_offset", -0.134f),
        ("_saturation_boost", 0.9f), ("_BaseC_brightness_adjust", 0.95f), ("_ToonSpec_thickness", 0.152f), ("_ToonSpec_Hardness", 0.281f),
        ("_SSS_Depth", 0.537f), ("_SSS_Transmission", 0.964f), ("_SSS_intensity", 0.075f), ("_SSS_contrast", 1.017f),
        ("_Eye_spec", 0.09f), ("_Hair_gloss", 13.86f), ("_Hair_spec", 0.05f),
        ("_Emissive_amount", 1.8f), // the game's people have 0.66, which is not enough for a lamp on a lit stage
        ("_Emissive_Enable", 1), // only the simpler shader has this one
    };

    private static readonly (string Name, Vector4 Value)[] LightVectors =
    {
        ("_Shading_tint", new Vector4(0.896f, 0.896f, 0.896f, 1)), ("_Highlight_light_color", new Vector4(0.941f, 0.939f, 1, 1)),
        ("_Highlight_1_direction", new Vector4(1.95f, -2.68f, 5.06f)), ("_SSS_light_direction", new Vector4(0.73f, 1.62f, 0.28f)),
    };

    private readonly List<Object> _made = new();

    public static bool IsShadow(Renderer renderer) => renderer.sharedMaterial != null && renderer.sharedMaterial.shader.name.Contains("Shadow", StringComparison.Ordinal);

    /// <summary>The people of the game are in one piece or in several. The main one is the piece with the most of our bones, and not the one with the most points, which can be the hair.</summary>
    public static List<SkinnedMeshRenderer> MainFirst(IEnumerable<SkinnedMeshRenderer> pieces, FigureModel model) =>
        pieces.OrderByDescending(piece => piece.bones.Count(bone => bone != null && model.Bones.Contains(bone.name))).ThenByDescending(piece => piece.sharedMesh.vertexCount).ToList();

    /// <summary>A whole list at once, for two types that are the same numbers in the same order.</summary>
    public static Il2CppStructArray<TGame> ForGame<TOurs, TGame>(TOurs[] ours) where TOurs : struct where TGame : unmanaged
    {
        var all = new Il2CppStructArray<TGame>(ours.Length);
        MemoryMarshal.Cast<TOurs, TGame>(ours).CopyTo(all.AsSpan());
        return all;
    }

    public T Keep<T>(T made) where T : Object
    {
        _made.Add(made);
        return made;
    }

    public bool HasMade(GameObject thing) => _made.Any(made => made != null && made.Pointer == thing.Pointer);

    /// <summary>Takes away all that was made.</summary>
    public void Clear()
    {
        foreach (var old in _made.Where(old => old != null)) Object.Destroy(old);
        _made.Clear();
    }

    /// <summary>Something that does not bend.</summary>
    /// <param name="like">A part of the performer, which it is lit like.</param>
    public Transform Place(Mesh mesh, Renderer like, Material material)
    {
        var thing = Keep(new GameObject(mesh.name) { layer = like.gameObject.layer });
        thing.AddComponent<MeshFilter>().sharedMesh = mesh;
        var renderer = thing.AddComponent<MeshRenderer>();
        renderer.sharedMaterial = material;
        renderer.shadowCastingMode = like.shadowCastingMode;
        renderer.renderingLayerMask = IsShadow(like) ? like.renderingLayerMask : LitAsPerformer;
        return thing.transform;
    }

    /// <summary>The game's own material, still without our textures, so that it is lit like everyone else on the stage.</summary>
    public Material Paint(string name, Material like)
    {
        var material = Keep(new Material(like) { name = $"Stage Hero {name}" });
        if (material.shader.name != FullShader)
        {
            if (Resources.FindObjectsOfTypeAll<Shader>().FirstOrDefault(shader => shader.name == FullShader) is { } full) material.shader = full;
            else Plugin.Logger.LogWarning($"The shader '{FullShader}' is not there, so '{name}' looks a little different.");
        }

        foreach (var (number, value) in Light) if (material.HasProperty(number)) material.SetFloat(number, value);
        foreach (var (vector, value) in LightVectors) if (material.HasProperty(vector)) material.SetVector(vector, value);
        return material;
    }

    public Texture2D TextureOf(string name, BossTexture file)
    {
        Texture2D? texture = null;
        if (file.Pixels is { } pixels)
        {
            try { texture = Pictures.From(pixels, file.IsColor); }
            catch (Exception error) { Plugin.Logger.LogWarning($"The game has to unpack '{file.Kind}' of '{name}' itself, which takes longer. {error.Message}"); }
        }

        texture = Keep(texture ?? Pictures.Read(file.File, file.IsColor, withSmaller: true) ?? throw new InvalidDataException($"The game cannot read the texture '{file.Kind}' of '{name}'."));
        texture.anisoLevel = 4;
        return texture;
    }
}
