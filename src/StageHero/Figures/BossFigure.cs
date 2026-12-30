using RebirthClient.Common.Cosmetics.Templates;
using StageHero.Look;
using UnityEngine;
using Object = UnityEngine.Object;

namespace StageHero.Figures;

/// <summary>
/// Turns one of the game's performers into a boss. The game still moves the bones and the instrument, and we hang our own model
/// on them in place of the performer's. Behind it can stand what the boss has brought along. The figure goes with the performer when the
/// game clears the stage. The rest, and what it is all made of, stays until <see cref="Clear"/>. There can be more than one at a time.
/// </summary>
/// <remarks>Everything that can go wrong comes before <see cref="PutOn"/>, which is the first to change the performer.</remarks>
internal sealed class BossFigure
{
    /// <summary>What a model calls the instrument. For us that is one more bone.</summary>
    private const string Guitar = "Guitar";

    /// <summary>The shader of most of the game's people. A few have a simpler one, without glow and with other pictures.</summary>
    private const string FullShader = "Art/Character_Advanced";

    /// <summary>What the stage lights for performers shine on. A few of the game's people are not in it, and stand in the dark.</summary>
    private const uint LitAsPerformer = 8;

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

    /// <summary>How many there are now, for the log. More than two during a song, or any after it, would be a mistake.</summary>
    public static int Count { get; private set; }

    private readonly List<Object> _made = new();
    private readonly string _name;
    private readonly Transform _performer;
    private readonly List<SkinnedMeshRenderer> _skins;
    private readonly GuitarAndBassCosmeticInfo _instrument;
    private readonly SkinnedMeshRenderer _body;
    private readonly SkinnedMeshRenderer? _shadow;
    private readonly Transform[] _bones;
    private readonly Mesh _mesh;
    private readonly Material _look;
    private (Mesh Mesh, Material Look)? _set;
    private bool _isThere;

    /// <param name="performer">With the skeleton and the instrument somewhere below it.</param>
    /// <param name="name">The name of the files of the figure.</param>
    public BossFigure(Transform performer, string name)
    {
        (_performer, _name) = (performer, name);
        _skins = performer.GetComponentsInChildren<SkinnedMeshRenderer>(true).Where(skin => skin.sharedMesh != null).ToList();
        _instrument = performer.GetComponentInChildren<GuitarAndBassCosmeticInfo>(true) ?? throw new InvalidOperationException($"The performer has no instrument for '{name}'.");
        var model = Read(name);

        // The people of the game are in one piece or in several. The main one is the piece with the most of our bones.
        var pieces = _skins.OrderByDescending(skin => skin.bones.Count(bone => bone != null && model.Bones.Contains(bone.name))).ThenByDescending(skin => skin.sharedMesh.vertexCount).ToList();
        _body = pieces.FirstOrDefault(skin => !IsShadow(skin)) ?? throw new InvalidOperationException($"The performer has no body for '{name}'.");
        (_bones, var rest) = BonesOf(pieces.Prepend(_body).ToList(), model, performer, _instrument.transform);
        _shadow = pieces.FirstOrDefault(IsShadow);
        (_isThere, Count) = (true, Count + 1);
        try { (_mesh, _look) = (Shape(name, model, rest), Paint(name, _body.sharedMaterial)); }
        catch
        {
            Clear(); // nobody else can
            throw;
        }
    }

    /// <summary>Lets them bring what stands behind them. Call this before <see cref="PutOn"/>.</summary>
    public void BringSet() => _set = (Shape($"{_name}-set", Read($"{_name}-set"), new[] { Matrix4x4.identity }), Paint($"{_name}-set", _body.sharedMaterial));

    /// <summary>The performer is this boss from now on.</summary>
    public void PutOn()
    {
        var figure = Hang(_mesh, _bones, _body, _look);
        if (_shadow != null) Hang(_mesh, _bones, _shadow, _shadow.sharedMaterial);
        foreach (var skin in _skins) skin.enabled = false;
        foreach (var part in _instrument.GetComponentsInChildren<MeshRenderer>(true)) part.enabled = false;
        figure.name = $"Stage Hero: {_name}";
        if (_set is not var (set, look)) return;
        PutBehind(set, _body, look);
        if (_shadow != null) PutBehind(set, _shadow, _shadow.sharedMaterial);
    }

    /// <summary>Takes away all that is left of this boss.</summary>
    public void Clear()
    {
        foreach (var old in _made.Where(old => old != null)) Object.Destroy(old);
        _made.Clear();
        if (_isThere) (_isThere, Count) = (false, Count - 1);
    }

    private static FigureModel Read(string name)
    {
        using var file = File(name, "figure");
        return FigureModel.Read(file);
    }

    private static bool IsShadow(Renderer renderer) => renderer.sharedMaterial != null && renderer.sharedMaterial.shader.name.Contains("Shadow", StringComparison.Ordinal);

    /// <summary>The bones that a model needs, and how they are at rest as the first piece of the performer sees them.</summary>
    private static (Transform[] Bones, Matrix4x4[] BindPoses) BonesOf(IReadOnlyList<SkinnedMeshRenderer> pieces, FigureModel model, Transform performer, Transform instrument)
    {
        var things = pieces.SelectMany(piece => piece.bones).Concat(performer.GetComponentsInChildren<Transform>(true)).Where(thing => thing != null).ToLookup(thing => thing.name);
        var atRest = Skeleton.AtRest(model.Bones, model.Rests, pieces.Select(piece =>
        {
            var (all, rests) = (piece.bones, piece.sharedMesh.bindposes);
            var known = new Dictionary<string, System.Numerics.Matrix4x4>();
            for (var i = 0; i < Math.Min(all.Length, rests.Length); i++) if (all[i] != null) known.TryAdd(all[i].name, Turned(rests[i]));
            return known;
        }));

        var bones = model.Bones.Select(name => name == Guitar ? instrument : things[name].FirstOrDefault() ?? throw new InvalidOperationException($"The performer has no {name}.")).ToArray();
        return (bones, model.Bones.Select((name, i) => name == Guitar ? Matrix4x4.identity : Turned(atRest[i])).ToArray());
    }

    // Unity has the columns where System.Numerics has the rows.
    private static System.Numerics.Matrix4x4 Turned(Matrix4x4 m) => new(m.m00, m.m10, m.m20, m.m30, m.m01, m.m11, m.m21, m.m31, m.m02, m.m12, m.m22, m.m32, m.m03, m.m13, m.m23, m.m33);

    private static Matrix4x4 Turned(System.Numerics.Matrix4x4 m) => new(new Vector4(m.M11, m.M12, m.M13, m.M14), new Vector4(m.M21, m.M22, m.M23, m.M24), new Vector4(m.M31, m.M32, m.M33, m.M34), new Vector4(m.M41, m.M42, m.M43, m.M44));

    private Mesh Shape(string name, FigureModel model, Matrix4x4[] rest)
    {
        var atRest = rest.Select(matrix => matrix.inverse).ToArray();
        var places = new Vector3[model.Points.Count];
        var normals = new Vector3[places.Length];
        var weights = new BoneWeight[places.Length];
        for (var i = 0; i < places.Length; i++)
        {
            var holds = model.Points[i];
            foreach (var hold in holds)
            {
                places[i] += atRest[hold.Bone].MultiplyPoint3x4(new Vector3(hold.Place.X, hold.Place.Y, hold.Place.Z)) * hold.Weight;
                normals[i] += atRest[hold.Bone].MultiplyVector(new Vector3(hold.Normal.X, hold.Normal.Y, hold.Normal.Z)) * hold.Weight;
            }

            normals[i] = normals[i].normalized;
            var weight = new BoneWeight { boneIndex0 = holds[0].Bone, weight0 = holds[0].Weight };
            if (holds.Length > 1) (weight.boneIndex1, weight.weight1) = (holds[1].Bone, holds[1].Weight);
            if (holds.Length > 2) (weight.boneIndex2, weight.weight2) = (holds[2].Bone, holds[2].Weight);
            if (holds.Length > 3) (weight.boneIndex3, weight.weight3) = (holds[3].Bone, holds[3].Weight);
            weights[i] = weight;
        }

        var mesh = Keep(new Mesh { name = $"Stage Hero {name}", indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 });
        mesh.vertices = places;
        mesh.normals = normals;
        mesh.uv = model.TexturePlaces.Select(place => new Vector2(place.U, place.V)).ToArray();
        mesh.boneWeights = weights;
        mesh.bindposes = rest;
        mesh.triangles = model.Corners;
        mesh.RecalculateTangents();
        mesh.RecalculateBounds();
        return mesh;
    }

    private static SkinnedMeshRenderer Hang(Mesh mesh, Transform[] bones, SkinnedMeshRenderer like, Material material)
    {
        // Not next to the one that it replaces, or the game would switch it off from far away.
        var thing = new GameObject("Stage Hero figure") { layer = like.gameObject.layer };
        thing.transform.SetParent(like.rootBone.parent, false);
        var skin = thing.AddComponent<SkinnedMeshRenderer>();
        skin.sharedMesh = mesh;
        skin.bones = bones;
        skin.rootBone = like.rootBone;
        skin.sharedMaterial = material;
        skin.updateWhenOffscreen = true; // works out by itself how much room it takes
        skin.shadowCastingMode = like.shadowCastingMode;
        skin.renderingLayerMask = IsShadow(like) ? like.renderingLayerMask : LitAsPerformer;
        return skin;
    }

    /// <summary>Whether it is their set.</summary>
    public bool Brought(Renderer part) => _made.Any(thing => thing != null && thing.Pointer == part.gameObject.Pointer);

    /// <summary>A set does not walk around with the performer.</summary>
    private void PutBehind(Mesh set, Renderer like, Material material)
    {
        var thing = Keep(new GameObject(set.name) { layer = like.gameObject.layer });
        thing.transform.SetParent(_performer.parent, false);
        thing.transform.SetPositionAndRotation(_performer.position, _performer.rotation);
        thing.AddComponent<MeshFilter>().sharedMesh = set;
        var renderer = thing.AddComponent<MeshRenderer>();
        renderer.sharedMaterial = material;
        renderer.shadowCastingMode = like.shadowCastingMode;
        renderer.renderingLayerMask = IsShadow(like) ? like.renderingLayerMask : LitAsPerformer;
    }

    /// <summary>The game's own material with our textures, so that it is lit like everyone else on the stage.</summary>
    private Material Paint(string name, Material like)
    {
        var material = Keep(new Material(like) { name = $"Stage Hero {name}" });
        if (material.shader.name != FullShader)
        {
            if (Resources.FindObjectsOfTypeAll<Shader>().FirstOrDefault(shader => shader.name == FullShader) is { } full) material.shader = full;
            else Plugin.Logger.LogWarning($"The shader '{FullShader}' is not there, so '{name}' looks a little different.");
        }

        foreach (var (number, value) in Light) if (material.HasProperty(number)) material.SetFloat(number, value);
        foreach (var (vector, value) in LightVectors) if (material.HasProperty(vector)) material.SetVector(vector, value);
        material.SetTexture("_Base_C", Texture(name, "color.jpg", isColor: true));
        material.SetTexture("_Normal", Texture(name, "normal.jpg", isColor: false));
        material.SetTexture("_Mask", Texture(name, "mask.jpg", isColor: false));
        material.SetTexture("_IDS_Mask", Texture(name, "kinds.png", isColor: true));
        material.SetTexture("_Emissive", Texture(name, "glow.jpg", isColor: true));
        return material;
    }

    private Texture2D Texture(string name, string kind, bool isColor)
    {
        using var file = File(name, kind);
        var bytes = new MemoryStream();
        file.CopyTo(bytes);
        var texture = Keep(Pictures.Read(bytes.ToArray(), isColor, withSmaller: true) ?? throw new InvalidDataException($"The game cannot read the texture '{kind}' of '{name}'."));
        texture.anisoLevel = 4;
        return texture;
    }

    private T Keep<T>(T made) where T : Object
    {
        _made.Add(made);
        return made;
    }

    private static Stream File(string name, string kind) => typeof(BossFigure).Assembly.GetManifestResourceStream($"StageHero.Figures.{name}.{kind}") ?? throw new FileNotFoundException($"This build has no '{kind}' for '{name}'.");
}
