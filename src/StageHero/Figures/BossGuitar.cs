using RebirthClient.Common.Cosmetics.Templates;
using UnityEngine;

namespace StageHero.Figures;

/// <summary>
/// Gives a performer the guitar of a boss, in place of what they hold. The game still moves its own instrument, and ours hangs on that. It
/// goes with the performer when the game clears the stage. What it is made of stays until <see cref="Clear"/>.
/// </summary>
/// <remarks>Everything that can go wrong comes before <see cref="PutOn"/>, or is taken back by it.</remarks>
internal sealed class BossGuitar
{
    // What the game calls the places that move the instrument and the left hand.
    private const string Hang = "GuitarIK_base_offset", LowFrets = "GuitarIK_lowerfret_offset", HighFrets = "GuitarIK_upperfret_offset";

    /// <summary>How many there are now, for the log. More than one during a song, or any after it, would be a mistake.</summary>
    public static int Count { get; private set; }

    private readonly FigureMaker _maker = new();
    private readonly GuitaristPersonaTemplate _performer;
    private readonly GuitarFit _fit;
    private readonly Transform _instrument;
    private readonly Renderer[] _usual;
    private readonly SkinnedMeshRenderer _body;
    private readonly SkinnedMeshRenderer? _shadow;
    private readonly (Transform Thing, Shift Shift)[] _shifts;
    private readonly Timings _times = new();
    private readonly Mesh _mesh;
    private readonly Material _look;
    private bool _isThere;

    /// <summary>Makes the guitar. That takes a few tenths of a second, which nobody sees while a song loads.</summary>
    public BossGuitar(GuitaristPersonaTemplate performer, GuitarFit fit)
    {
        (_performer, _fit) = (performer, fit);
        _instrument = (performer.GetComponentInChildren<GuitarAndBassCosmeticInfo>(true) ?? throw new InvalidOperationException("The performer has no instrument.")).transform;
        _usual = _instrument.GetComponentsInChildren<Renderer>(true).Where(part => part.enabled).ToArray();
        var skins = performer.GetComponentsInChildren<SkinnedMeshRenderer>(true).Where(skin => skin.sharedMesh != null && !skin.transform.IsChildOf(_instrument)).OrderByDescending(skin => skin.sharedMesh.vertexCount).ToList();
        _body = skins.FirstOrDefault(skin => !FigureMaker.IsShadow(skin)) ?? throw new InvalidOperationException("The performer has no body.");
        _shadow = skins.FirstOrDefault(FigureMaker.IsShadow);
        var all = performer.GetComponentsInChildren<Transform>(true);
        _shifts = new[] { (Hang, fit.Hang), (LowFrets, fit.LowFrets), (HighFrets, fit.HighFrets) }
            .Select(shift => (all.FirstOrDefault(thing => thing.name == shift.Item1) ?? throw new InvalidOperationException($"The performer has no {shift.Item1}."), shift.Item2)).ToArray();

        (_isThere, Count) = (true, Count + 1);
        try
        {
            var files = BossFiles.Read(fit.Boss, unpacks: false);
            _mesh = _times.Of("mesh", () => MeshOf(GuitarShape.Of(files.Model)));
            _look = _maker.Paint(fit.Boss, _body.sharedMaterial);
            _times.Of("textures", () => { foreach (var texture in files.Textures) _look.SetTexture(texture.Property, _maker.TextureOf(fit.Boss, texture)); });
            Took = $"Reading: {files.Times}. Making: {_times}.";
        }
        catch
        {
            Clear(); // nobody else can
            throw;
        }
    }

    /// <summary>What took how long, in milliseconds.</summary>
    public string Took { get; }

    /// <summary>How both instruments lie in the same axes, to see whether the hands can fit.</summary>
    public string Sizes => $"The usual one goes {SizeOf(_usual.Select(part => part.TryCast<MeshRenderer>()).Where(part => part is not null).SelectMany(part => Corners(part!.localBounds).Select(at => _instrument.InverseTransformPoint(part.transform.TransformPoint(at)))))}, this one {SizeOf(Corners(_mesh.bounds))}.";

    /// <summary>The performer holds this guitar from now on.</summary>
    public void PutOn()
    {
        var usualName = _performer.SpawnedInstrumentName;
        try
        {
            HoldLike(_fit.HeldLike);
            foreach (var (thing, (place, turn)) in _shifts)
            {
                thing.localPosition += new Vector3(place.X, place.Y, place.Z);
                thing.localEulerAngles += new Vector3(turn.X, turn.Y, turn.Z);
            }

            _maker.Place(_mesh, _body, _look).SetParent(_instrument, false);
            if (_shadow != null) _maker.Place(_mesh, _shadow, _shadow.sharedMaterial).SetParent(_instrument, false);
            foreach (var part in _usual) part.enabled = false;
        }
        catch
        {
            Clear();
            foreach (var part in _usual) part.enabled = true;
            HoldLike(usualName);
            throw;
        }
    }

    /// <summary>Takes away all that is left of this guitar.</summary>
    public void Clear()
    {
        _maker.Clear();
        if (_isThere) (_isThere, Count) = (false, Count - 1);
    }

    /// <summary>The game looks up by this name how the instrument hangs, where the hands go, and what to change about that in single moves.</summary>
    private void HoldLike(string instrument)
    {
        _performer.SpawnedInstrumentName = instrument;
        _performer.IKAnimator.Initialize(instrument); // first, because it puts back what a move has changed
        _performer.ApplyInstrumentOffsets(_instrument.gameObject);
    }

    private Mesh MeshOf(GuitarShape shape)
    {
        var mesh = _maker.Keep(new Mesh { name = $"Stage Hero guitar: {_fit.Boss}" });
        mesh.vertices = FigureMaker.ForGame<System.Numerics.Vector3, Vector3>(shape.Places);
        mesh.normals = FigureMaker.ForGame<System.Numerics.Vector3, Vector3>(shape.Normals);
        mesh.uv = FigureMaker.ForGame<System.Numerics.Vector2, Vector2>(shape.TexturePlaces);
        mesh.triangles = shape.Corners;
        mesh.RecalculateTangents();
        mesh.RecalculateBounds();
        return mesh;
    }

    private static IEnumerable<Vector3> Corners(Bounds room) => Enumerable.Range(0, 8).Select(i => new Vector3((i & 1) == 0 ? room.min.x : room.max.x, (i & 2) == 0 ? room.min.y : room.max.y, (i & 4) == 0 ? room.min.z : room.max.z));

    private static string SizeOf(IEnumerable<Vector3> places)
    {
        var all = places.ToList();
        return all.Count == 0 ? "nowhere" : FormattableString.Invariant($"from {all.Min(at => at.x):0.00} {all.Min(at => at.y):0.00} {all.Min(at => at.z):0.00} to {all.Max(at => at.x):0.00} {all.Max(at => at.y):0.00} {all.Max(at => at.z):0.00}");
    }
}
