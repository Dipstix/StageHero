using System.Runtime.InteropServices;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace StageHero.Looks;

/// <summary>Light on one highway, that lies over its lane and under its notes. It is a flat picture of our own, which is drawn again for every frame.</summary>
/// <remarks>
/// The game shows solos in the same way. Notes hide what is behind them, and the far end of the lane fades with all that is on it. The inside of
/// a fret is lower than the lane, so there the game puts a mark on the screen (in the stencil buffer), and leaves out its solos and beat lines
/// wherever that is. We do the same.
/// </remarks>
internal sealed class LaneLight
{
    private const float Above = 0.004f; // lower than the beat lines, which are only 0.02 high
    private const int FretMark = 1;
    private const int Order = 2790; // just before the solos

    private readonly string _id;
    private readonly GameObject _thing;
    private readonly MeshRenderer _renderer;
    private readonly Mesh _mesh;
    private readonly Material _material;
    private readonly Texture2D _picture;
    private readonly bool _sparesFrets;
    private readonly byte[] _pixels = new byte[PowerArt.Width * PowerArt.Height * 4];
    private Task? _drawing;
    private bool _isOld;

    /// <param name="lane">What draws the lane itself.</param>
    public LaneLight(string id, MeshRenderer lane)
    {
        _id = id;
        try
        {
            _picture = new Texture2D(PowerArt.Width, PowerArt.Height, TextureFormat.RGBA32, false) { name = $"Stage Hero {id}", wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.DontUnloadUnusedAsset };
            _material = new Material(Graphic.defaultGraphicMaterial) { name = $"Stage Hero {id}", renderQueue = Order, mainTexture = _picture, hideFlags = HideFlags.DontUnloadUnusedAsset };
            _material.SetInt("unity_GUIZTestMode", (int)CompareFunction.LessEqual); // or it could be over the notes, as the game's pages are over the stage
            _sparesFrets = !_material.HasProperty("_Stencil") || !_material.HasProperty("_StencilComp");
            if (!_sparesFrets)
            {
                _material.SetInt("_Stencil", FretMark);
                _material.SetInt("_StencilComp", (int)CompareFunction.NotEqual);
                _material.SetInt("_StencilOp", (int)StencilOp.Keep);
            }

            _mesh = new Mesh { name = "Stage Hero light", hideFlags = HideFlags.DontUnloadUnusedAsset };
            MakeFlat(_mesh, lane.GetComponent<MeshFilter>().sharedMesh.bounds.max.y + Above);

            _thing = new GameObject("Stage Hero light") { layer = lane.gameObject.layer };
            _thing.transform.SetParent(lane.transform, false);
            _thing.AddComponent<MeshFilter>().sharedMesh = _mesh;
            _renderer = _thing.AddComponent<MeshRenderer>();
            _renderer.sharedMaterial = _material;
            _renderer.renderingLayerMask = lane.renderingLayerMask;
            _renderer.shadowCastingMode = ShadowCastingMode.Off;
            _renderer.receiveShadows = false;
            _renderer.enabled = false;
        }
        catch
        {
            Destroy(); // what there is of it already
            throw;
        }
    }

    /// <summary>Call this every frame. The picture is drawn on another thread and is one frame late. Throws if it could not be drawn.</summary>
    public void Show(PowerMoment moment)
    {
        if (moment.Strength <= 0)
        {
            _renderer.enabled = false;
            _isOld = true;
            return;
        }

        if (_drawing is { IsCompleted: false }) return;
        if (_drawing is not null)
        {
            _drawing.GetAwaiter().GetResult();
            if (!_isOld) // or it would be a picture of the last time that Stage Power was on
            {
                Send();
                _renderer.enabled = true;
            }
        }

        _isOld = false;
        _drawing = Task.Run(() => PowerArt.Draw(_id, moment, _pixels, _sparesFrets));
    }

    /// <summary>For the log.</summary>
    public string Read() => $"light '{_material.shader.name}' at {_thing.transform.position.y - _thing.transform.parent.position.y + _mesh.bounds.max.y:0.000}, layer {_thing.layer}, order {_material.renderQueue}, {(_sparesFrets ? "with a gap for the frets" : "not where the frets are")}, {(_renderer.isVisible ? "seen by a camera" : "not seen yet")}";

    public void Destroy()
    {
        foreach (var made in new Object[] { _thing, _mesh, _material, _picture }) if (made != null) Object.Destroy(made);
    }

    private void Send()
    {
        var bytes = GCHandle.Alloc(_pixels, GCHandleType.Pinned);
        try { _picture.LoadRawTextureData(bytes.AddrOfPinnedObject(), _pixels.Length); }
        finally { bytes.Free(); }
        _picture.Apply(false, false);
    }

    private static void MakeFlat(Mesh mesh, float height)
    {
        var (side, from, to) = ((float)PowerArt.HalfWidth, (float)PowerArt.From, (float)PowerArt.To);
        mesh.vertices = new Vector3[] { new(-side, height, from), new(side, height, from), new(-side, height, to), new(side, height, to) };
        mesh.uv = new Vector2[] { new(0, 0), new(1, 0), new(0, 1), new(1, 1) };
        mesh.colors = new[] { Color.white, Color.white, Color.white, Color.white };
        mesh.triangles = new[] { 0, 2, 1, 1, 2, 3 };
        mesh.RecalculateBounds();
    }
}
