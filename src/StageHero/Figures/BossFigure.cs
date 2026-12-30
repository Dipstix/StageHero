using RebirthClient.Common.Cosmetics.Templates;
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
    /// <summary>How many there are now, for the log. More than two during a song, or any after it, would be a mistake.</summary>
    public static int Count { get; private set; }

    private readonly FigureMaker _maker = new();
    private readonly string _name;
    private readonly Transform _performer;
    private readonly List<SkinnedMeshRenderer> _skins;
    private readonly GuitarAndBassCosmeticInfo _instrument;
    private readonly SkinnedMeshRenderer _body;
    private readonly SkinnedMeshRenderer? _shadow;
    private readonly Transform[] _bones;
    private readonly System.Numerics.Matrix4x4[] _atRest;
    private readonly Timings _times = new();
    private readonly Timings _fileTimes;
    private BossFiles? _files;
    private (Mesh Mesh, Material Look)? _figure;
    private (Mesh Mesh, Material Look)? _set;
    private Mesh? _guitar; // once more, for what is alive on it
    private bool _isThere;

    /// <summary>Makes all of the figure at once. That takes a few tenths of a second, which nobody sees while a song loads.</summary>
    /// <param name="performer">With the skeleton and the instrument somewhere below it.</param>
    /// <param name="name">The name of the files of the figure.</param>
    public BossFigure(Transform performer, string name) : this(performer, BossFiles.Read(name, unpacks: false))
    {
        try { foreach (var _ in Make()) { } }
        catch
        {
            Clear(); // nobody else can
            throw;
        }
    }

    /// <summary>Only finds the body. Go through <see cref="Make"/> before <see cref="PutOn"/>.</summary>
    public BossFigure(Transform performer, BossFiles files)
    {
        (_performer, _name, _files, _fileTimes) = (performer, files.Name, files, files.Times);
        var watch = System.Diagnostics.Stopwatch.StartNew();
        _skins = performer.GetComponentsInChildren<SkinnedMeshRenderer>(true).Where(skin => skin.sharedMesh != null).ToList();
        _instrument = performer.GetComponentInChildren<GuitarAndBassCosmeticInfo>(true) ?? throw new InvalidOperationException($"The performer has no instrument for '{_name}'.");
        var model = files.Model;

        var pieces = FigureMaker.MainFirst(_skins, model);
        _body = pieces.FirstOrDefault(skin => !FigureMaker.IsShadow(skin)) ?? throw new InvalidOperationException($"The performer has no body for '{_name}'.");
        (_bones, _atRest) = BonesOf(pieces.Prepend(_body).ToList(), model, performer, _instrument.transform);
        _shadow = pieces.FirstOrDefault(FigureMaker.IsShadow);
        (_isThere, Count) = (true, Count + 1);
        _times.Add("bones", watch);
    }

    /// <summary>What took how long, in milliseconds.</summary>
    public string Took => $"Reading: {_fileTimes}. Making: {_times}.";

    /// <summary>Makes the figure in parts. Each fits in a frame if the files are unpacked.</summary>
    /// <returns>The name of each part, after it is done.</returns>
    public IEnumerable<string> Make()
    {
        foreach (var part in Make(_files!, _atRest, _times, made => _figure = made)) yield return part;
        if (LivingGuitar.IsThere)
        {
            _times.Of("guitar", CutOutGuitar);
            yield return "guitar";
        }

        _files = null; // the unpacked pictures are big
    }

    private void CutOutGuitar()
    {
        try { _guitar = _maker.Keep(BossGuitar.MeshOf(GuitarShape.Of(_files!.Model), _name)); }
        catch (Exception error) { Plugin.Logger.LogWarning($"The guitar of '{_name}' cannot be alive. {error}"); }
    }

    /// <summary>Their guitar is alive from now on, like when the player has it (see <see cref="LivingGuitar"/>). Only for songs, because the effects have to know how one goes. If that does not work, it only looks plain.</summary>
    public void Wake()
    {
        if (_guitar == null || _figure is not var (_, look)) return;
        try { LivingGuitar.Hang(_name, _guitar, look.GetTexture("_Base_C"), _instrument.transform, _body.gameObject.layer, FigureMaker.LitAsPerformer, made => _maker.Keep(made)); }
        catch (Exception error) { Plugin.Logger.LogWarning($"The guitar of '{_name}' is not alive in this song. {error}"); }
    }

    /// <summary>Lets them bring what stands behind them. Call this before <see cref="PutOn"/>.</summary>
    public void BringSet()
    {
        foreach (var _ in Make(BossFiles.Read($"{_name}-set", unpacks: false), new[] { System.Numerics.Matrix4x4.Identity }, new Timings(), made => _set = made)) { }
    }

    /// <summary>The performer is this boss from now on.</summary>
    public void PutOn()
    {
        if (_figure is not var (mesh, look)) throw new InvalidOperationException($"'{_name}' is not made yet.");
        var figure = Hang(mesh, _bones, _body, look);
        if (_shadow != null) Hang(mesh, _bones, _shadow, _shadow.sharedMaterial);
        foreach (var skin in _skins) skin.enabled = false;
        foreach (var part in _instrument.GetComponentsInChildren<MeshRenderer>(true)) part.enabled = false;
        figure.name = $"Stage Hero: {_name}";
        if (_set is not var (set, setLook)) return;
        PutBehind(set, _body, setLook);
        if (_shadow != null) PutBehind(set, _shadow, _shadow.sharedMaterial);
    }

    /// <summary>Takes away all that is left of this boss.</summary>
    public void Clear()
    {
        _maker.Clear();
        if (_isThere) (_isThere, Count) = (false, Count - 1);
    }

    /// <summary>The bones that a model needs, and for each of them, from the axes of the first piece of the performer to those of the bone while they are at rest.</summary>
    private static (Transform[] Bones, System.Numerics.Matrix4x4[] AtRest) BonesOf(IReadOnlyList<SkinnedMeshRenderer> pieces, FigureModel model, Transform performer, Transform instrument)
    {
        var things = pieces.SelectMany(piece => piece.bones).Concat(performer.GetComponentsInChildren<Transform>(true)).Where(thing => thing != null).ToLookup(thing => thing.name);
        var atRest = Skeleton.AtRest(model.Bones, model.Rests, pieces.Select(piece =>
        {
            var (all, rests) = (piece.bones, piece.sharedMesh.bindposes);
            var known = new Dictionary<string, System.Numerics.Matrix4x4>();
            for (var i = 0; i < Math.Min(all.Length, rests.Length); i++) if (all[i] != null) known.TryAdd(all[i].name, Turned(rests[i]));
            return known;
        }));

        var bones = model.Bones.Select(name => name == FigureModel.Guitar ? instrument : things[name].FirstOrDefault() ?? throw new InvalidOperationException($"The performer has no {name}.")).ToArray();
        return (bones, model.Bones.Select((name, i) => name == FigureModel.Guitar ? System.Numerics.Matrix4x4.Identity : atRest[i]).ToArray());
    }

    // Unity has the columns where System.Numerics has the rows.
    private static System.Numerics.Matrix4x4 Turned(Matrix4x4 m) => new(m.m00, m.m10, m.m20, m.m30, m.m01, m.m11, m.m21, m.m31, m.m02, m.m12, m.m22, m.m32, m.m03, m.m13, m.m23, m.m33);

    private static Matrix4x4 Turned(System.Numerics.Matrix4x4 m) => new(new Vector4(m.M11, m.M12, m.M13, m.M14), new Vector4(m.M21, m.M22, m.M23, m.M24), new Vector4(m.M31, m.M32, m.M33, m.M34), new Vector4(m.M41, m.M42, m.M43, m.M44));

    /// <param name="atRest">For each bone of the model, from the axes of the body to those of the bone.</param>
    private IEnumerable<string> Make(BossFiles files, System.Numerics.Matrix4x4[] atRest, Timings times, Action<(Mesh, Material)> done)
    {
        var shape = times.Of("shape", () => FigureShape.Of(files.Model, atRest));
        yield return "shape";

        var mesh = _maker.Keep(new Mesh { name = $"Stage Hero {files.Name}", indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 });
        times.Of("mesh", () =>
        {
            mesh.vertices = FigureMaker.ForGame<System.Numerics.Vector3, Vector3>(shape.Places);
            mesh.normals = FigureMaker.ForGame<System.Numerics.Vector3, Vector3>(shape.Normals);
            mesh.uv = FigureMaker.ForGame<System.Numerics.Vector2, Vector2>(files.Model.TexturePlaces.Select(place => new System.Numerics.Vector2(place.U, place.V)).ToArray());
            mesh.boneWeights = FigureMaker.ForGame<BoneHolds, BoneWeight>(shape.Holds);
            mesh.bindposes = atRest.Select(Turned).ToArray();
            mesh.triangles = files.Model.Corners;
        });
        yield return "mesh";

        times.Of("tangents", () =>
        {
            mesh.RecalculateTangents();
            mesh.RecalculateBounds();
        });
        yield return "tangents";

        var look = times.Of("material", () => _maker.Paint(files.Name, _body.sharedMaterial));
        yield return "material";
        foreach (var texture in files.Textures)
        {
            times.Of(texture.Kind, () => look.SetTexture(texture.Property, _maker.TextureOf(files.Name, texture)));
            yield return texture.Kind;
        }

        done((mesh, look));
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
        skin.renderingLayerMask = FigureMaker.IsShadow(like) ? like.renderingLayerMask : FigureMaker.LitAsPerformer;
        return skin;
    }

    /// <summary>Whether it is their set.</summary>
    public bool Brought(Renderer part) => _maker.HasMade(part.gameObject);

    /// <summary>A set does not walk around with the performer.</summary>
    private void PutBehind(Mesh set, Renderer like, Material material)
    {
        var thing = _maker.Place(set, like, material);
        thing.SetParent(_performer.parent, false);
        thing.SetPositionAndRotation(_performer.position, _performer.rotation);
    }
}
