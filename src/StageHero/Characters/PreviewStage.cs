using System.Runtime.InteropServices;
using Cysharp.Threading.Tasks;
using RebirthClient.Common;
using RebirthClient.Common.Cosmetics;
using RebirthClient.Common.Cosmetics.Templates;
using RebirthClient.Common.Menu;
using StageHero.Figures;
using StageHero.Look;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;
using CancellationTokenSource = Il2CppSystem.Threading.CancellationTokenSource;
using Object = UnityEngine.Object;

namespace StageHero.Characters;

/// <summary>
/// Puts a performer in front of a camera of our own, for the window on the character page. The game builds them, in the same way as
/// for its own menus, and also gives back what it loaded when they are destroyed. They stand far below the menu, where none of the
/// game's cameras and lights reach. The player's own character in Stage Tour is only read.
/// </summary>
internal sealed class PreviewStage : IPreviewStage
{
    /// <summary>How big the window is on the page.</summary>
    public const int Width = 520, Height = 788;

    private const string Hand = "MiddleFinger2_L"; // the one on the neck
    private const float HandAngle = 27f, HandAway = 1.5f;
    private const double Measuring = 0.5; // seconds from one measurement to the next, because each takes some milliseconds
    private const int Told = 24; // how many of them are in the log, which is 12 seconds
    private const float BackdropDistance = 20f;
    private const int ShadowLayer = 9; // the game draws these as shadows, but for our camera they are black shapes

    private static readonly Vector3 Place = new(0f, -2000f, 0f);

    /// <summary>With the camera at +Z. The first light is the main one, and the last shows their outline from behind.</summary>
    private static readonly (Vector3 From, Color Color, float Strength)[] Lights =
    {
        (new Vector3(1.6f, 2.7f, 2.6f), new Color(1f, 0.95f, 0.88f), 16f),
        (new Vector3(-2f, 1.4f, 2.4f), new Color(0.72f, 0.84f, 1f), 7f),
        (new Vector3(-1.2f, 2.6f, -2f), new Color(0.45f, 0.7f, 1f), 14f),
    };

    /// <summary>In what the game's people do while they wait, their hand is off the strings now and then. In this one they play.</summary>
    private const string Playing = "Noodling";

    private readonly List<Renderer> _parts = new();
    private readonly List<Object> _made = new();
    private readonly PreviewCamera _filming = new((float)Width / Height);
    private readonly bool _isForHand;
    private Transform? _hand;
    private Vector3 _aim;
    private RenderTexture? _picture;
    private GameObject? _root;
    private Transform? _people;
    private Transform? _around; // everything that stays where it is for the camera
    private Camera? _camera;
    private Mesh? _square;
    private Mesh? _pose;
    private string? _noPose; // why the pose cannot be measured
    private GameObject? _template;
    private static PreviewAssetsUnloader? _unloader; // one for all, or it could take away what another one has just loaded

    private GameObject? _performer;
    private string _name = "";
    private string? _boss;
    private Task<BossFiles>? _files;
    private System.Threading.CancellationTokenSource? _stopReading;
    private BossFigure? _figure;
    private IEnumerator<string>? _making;
    private int _makingFrames;
    private UniTask? _loading;
    private CancellationTokenSource? _stop;
    private Transform[] _bones = Array.Empty<Transform>();
    private Transform? _instrument;
    private Vector3[] _corners = Array.Empty<Vector3>(); // of the room that the instrument takes, in its own axes
    private double? _filmedSince;
    private double _measureAt;
    private int _measured; // how often

    /// <param name="isForHand">For the window of the shop instead: it has the shape of that one, and the camera looks from near at the hand on the neck.</param>
    public PreviewStage(bool isForHand = false) => _isForHand = isForHand;

    /// <summary>What the camera sees. It is always the same one, and empty while the page is closed.</summary>
    public Texture Picture => _picture ??= _isForHand ? Shop.LookStage.NewPicture() : new RenderTexture(2 * Width, 2 * Height, 24, RenderTextureFormat.ARGB32) { name = "Stage Hero preview", hideFlags = HideFlags.HideAndDontSave }; // twice as big, for smooth edges

    /// <summary>Not in the same place as on the character page, because the one there may not be gone yet.</summary>
    private Vector3 Stand => _isForHand ? Place + 300f * Vector3.left : Place;

    /// <summary>Who is in the window, or null until they are ready.</summary>
    public Transform? Performer { get; private set; }

    public int Count => _people == null ? 0 : _people.childCount;

    public void Load(Pick pick)
    {
        if (_root == null) Build();
        if (_template == null) _template = FindTemplate();
        var usual = GlobalVariables.Players.GetFirstValidPlayer().Profile.Persona;
        var character = pick.Character is null ? usual.Character : CharacterReader.Character(pick.Character);
        var guitar = pick.Character is null || pick.Guitar is null ? usual.GetInstrumentCosmetic(PersonaInstrument.Guitarist) : CharacterReader.Guitar(pick.Guitar);
        if (character is null || guitar is null) throw new InvalidOperationException("The game does not have this character or this guitar.");

        _name = pick.Boss ?? character.Id;
        _boss = pick.Boss; // who needs someone of the game to be put on
        if (_boss is { } boss)
        {
            var stop = (_stopReading = new System.Threading.CancellationTokenSource()).Token;
            _files = Task.Run(() => BossFiles.Read(boss, unpacks: true, stop));
        }

        _makingFrames = 0;
        _filmedSince = null;
        _parts.Clear();
        (_unloader ??= new PreviewAssetsUnloader("StageHero")).Cancel();
        _performer = Object.Instantiate(_template, Stand, Quaternion.identity, _people);
        foreach (var effect in _performer.GetComponentsInChildren<ParticleSystem>(true)) effect.gameObject.SetActive(false); // the game's flash for a new character
        _stop = new CancellationTokenSource();
        var template = _performer.GetComponent<GuitaristPersonaTemplate>();
        var playing = template._idleAnimations.Where(idle => idle.StateName.Contains(Playing, StringComparison.Ordinal)).ToArray();
        if (playing.Length > 0) template._idleAnimations = playing;
        _loading = template.Initialize(character, guitar, GlobalVariables.Cosmetics.Cast<ICosmeticLoader>(), _stop.Token);
    }

    public void Stop()
    {
        _stop?.Cancel();
        _stopReading?.Cancel();
    }

    public PreviewLoad Check()
    {
        if (_loading is { } loading)
        {
            var result = loading.GetAwaiter();
            if (!result.IsCompleted) return PreviewLoad.Running;
            _loading = null; // it can only be asked once
            try { result.GetResult(); }
            catch (Exception) when (_stop!.IsCancellationRequested)
            {
                Clear();
                return PreviewLoad.Stopped;
            }

            if (_boss is not null) return PreviewLoad.Running; // the boss is put on in the next frames
        }

        if (_boss is not null && _stop!.IsCancellationRequested)
        {
            Clear();
            return PreviewLoad.Stopped;
        }

        if (_boss is not null && !HasPutOnBoss()) return PreviewLoad.Running;
        _noPose = null;

        foreach (var part in _performer!.GetComponentsInChildren<Renderer>())
        {
            if (!part.enabled) continue; // replaced by the boss
            var skin = part.TryCast<SkinnedMeshRenderer>();
            if (skin is null && part.TryCast<MeshRenderer>() is null) continue;
            if (part.sharedMaterial != null && part.sharedMaterial.shader.name.Contains("Shadow", StringComparison.Ordinal)) part.enabled = false;
            else _parts.Add(part);
            if (skin is not null) skin.updateWhenOffscreen = true; // works out by itself how much room it takes
        }

        if (_isForHand) _hand = _performer.GetComponentsInChildren<Transform>(true).FirstOrDefault(bone => bone.name == Hand) ?? throw new InvalidOperationException($"They have no '{Hand}'.");
        else FindGuides();
        Performer = _performer.transform;
        return PreviewLoad.Ready;
    }

    /// <summary>Does one part of the work in each frame, or the page would stand still for a moment.</summary>
    private bool HasPutOnBoss()
    {
        if (!_files!.IsCompleted) return false;
        _makingFrames++;
        if (_figure is null)
        {
            _figure = new BossFigure(_performer!.transform, _files.GetAwaiter().GetResult());
            _making = _figure.Make().GetEnumerator();
            return false;
        }

        if (_making!.MoveNext()) return false;
        _figure.PutOn();
        (_files, _making) = (null, null);
        Plugin.Logger.LogInfo($"Preview: '{_boss}' was put on in {_makingFrames} frames. Boss figures now: {BossFigure.Count}. {_figure.Took}");
        return true;
    }

    public void Film(double now)
    {
        if (_isForHand)
        {
            FilmHand(now);
            return;
        }

        if (_filmedSince is null)
        {
            (_filmedSince, _measureAt, _measured) = (now, now, 0);
            var sides = Measure(PreviewCamera.Sides);
            _filming.Begin(sides);
            Describe(sides[sides.Length / 2]);
        }

        _filming.Turn(now - _filmedSince.Value);
        var guide = MeasureGuides();
        PreviewFrame? all = null;
        if (now >= _measureAt)
        {
            _measureAt = now + Measuring;
            all = Measure(new[] { _filming.Lens })[0];
            _filming.Learn(all.Value, guide);
        }

        _filming.Follow(guide, Time.unscaledDeltaTime);
        Aim();
        if (all is { } seen && _measured++ is var before && before <= Told && before % 2 == 0) Follow(seen, now - _filmedSince.Value);
    }

    public void Clear()
    {
        _parts.Clear();
        (Performer, _hand) = (null, null);
        (_bones, _instrument) = (Array.Empty<Transform>(), null);
        _loading = null;
        _stop = null;
        if (_performer != null)
        {
            _performer.SetActive(false);
            Object.Destroy(_performer);
            _unloader?.Schedule(); // like the game's own menus, which free the memory a few seconds after the last one
        }

        _performer = null;
        _figure?.Clear();
        _stopReading?.Cancel();
        (_figure, _files, _stopReading, _making) = (null, null, null, null);
    }

    public void Release()
    {
        Stop();
        Clear();
        foreach (var made in _made) if (made != null) Object.Destroy(made);
        _made.Clear();
        (_root, _people, _around, _camera, _square, _pose) = (null, null, null, null, null, null);
        if (_picture != null) _picture.Release(); // the page keeps the picture, so only its memory goes
    }

    private void Build()
    {
        _root = Keep(new GameObject("Stage Hero preview"));
        Object.DontDestroyOnLoad(_root);
        _root.transform.position = Stand;
        _people = Add("People", _root.transform).transform;
        _around = Add("Around", _root.transform).transform;
        _around.localRotation = Quaternion.Euler(0f, -PreviewCamera.Turned, 0f); // the camera goes to their side, because the game may not expect them to be turned
        _pose = Keep(new Mesh { name = "Stage Hero pose" });
        _square = Keep(new Mesh { name = "Stage Hero square" });
        _square.vertices = new[] { new Vector3(-0.5f, -0.5f), new Vector3(-0.5f, 0.5f), new Vector3(0.5f, 0.5f), new Vector3(0.5f, -0.5f) };
        _square.uv = new[] { new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(1f, 0f) };
        _square.colors = Enumerable.Repeat(Color.white, 4).ToArray();
        _square.triangles = new[] { 0, 1, 2, 0, 2, 3 };

        var holder = Add("Camera", _root.transform);
        holder.SetActive(false); // until it knows where its picture goes, or it would fill the screen for a frame
        _camera = holder.AddComponent<Camera>();
        _camera.targetTexture = Picture.Cast<RenderTexture>();
        _camera.clearFlags = CameraClearFlags.SolidColor;
        _camera.backgroundColor = new Color(0.012f, 0.016f, 0.034f);
        _camera.cullingMask = ~(1 << ShadowLayer);
        var angle = _camera.fieldOfView = _isForHand ? HandAngle : PreviewLens.Angle;
        var wide = (float)Picture.width / Picture.height;
        _camera.nearClipPlane = 0.5f;
        _camera.farClipPlane = 30f;
        _camera.allowHDR = false;
        var renderer = PlainRenderer();
        var settings = holder.AddComponent<UniversalAdditionalCameraData>();
        settings.renderPostProcessing = false;
        settings.renderShadows = false;
        if (renderer >= 0) settings.SetRenderer(renderer);

        // Behind the performer a soft blue light, so that dark clothes stand out, and on the floor a pool of light with their shadow in it.
        var height = 2f * BackdropDistance * (float)Math.Tan(angle / 2f * Mathf.Deg2Rad);
        Paint(holder.transform, Shape.Glow, new Vector3(0f, 0f, BackdropDistance), Quaternion.identity, new Vector2(1.6f * height * wide, 1.3f * height), _isForHand ? new Color(0.06f, 0.09f, 0.17f, 0.8f) : new Color(0.16f, 0.27f, 0.46f, 0.8f), 0);
        var flat = Quaternion.Euler(90f, 0f, 0f);
        Paint(_around, Shape.Pool, Vector3.zero, flat, new Vector2(1.7f, 1.7f), new Color(0.35f, 0.56f, 0.9f, 0.5f), 1);
        Paint(_around, Shape.Pool, Vector3.zero, flat, new Vector2(1.05f, 0.75f), new Color(0f, 0f, 0f, 0.8f), 2);
        holder.SetActive(true);

        foreach (var (from, color, strength) in Lights)
        {
            var light = Add("Light", _around).AddComponent<Light>(); // to all sides and without shadows, because the game has no code left to change that
            light.transform.localPosition = from;
            light.range = 9f;
            light.color = color;
            light.intensity = _isForHand ? 0.6f * strength : strength; // a fire is brighter in the dark
            light.gameObject.AddComponent<UniversalAdditionalLightData>().renderingLayers = uint.MaxValue; // the game's people are not all in the same ones
        }

        Plugin.Logger.LogInfo($"Preview: the window is {Picture.width} by {Picture.height}, with {(renderer >= 0 ? $"renderer {renderer}" : "the game's usual renderer, because the plain one was not found")}.");
    }

    private static GameObject Add(string name, Transform on)
    {
        var thing = new GameObject(name);
        thing.transform.SetParent(on, false);
        return thing;
    }

    /// <param name="layer">Those with a higher number are over the others. The performer is over all of them.</param>
    private void Paint(Transform on, Shape shape, Vector3 place, Quaternion turn, Vector2 size, Color color, int layer)
    {
        var thing = new GameObject($"{shape}");
        thing.transform.SetParent(on, false);
        thing.transform.localPosition = place;
        thing.transform.localRotation = turn;
        thing.transform.localScale = new Vector3(size.x, size.y, 1f);
        thing.AddComponent<MeshFilter>().sharedMesh = _square;
        thing.AddComponent<MeshRenderer>().sharedMaterial = Keep(new Material(Graphic.defaultGraphicMaterial) { name = $"Stage Hero {shape}", renderQueue = 1000 + layer, mainTexture = Shapes.Get(shape)!.texture, color = color });
    }

    private T Keep<T>(T made) where T : Object
    {
        _made.Add(made);
        return made;
    }

    /// <summary>The game draws its text and buttons with a renderer that has no effects and leaves out no layer. The usual one is made for a whole stage.</summary>
    internal static int PlainRenderer()
    {
        var all = UniversalRenderPipeline.asset.m_RendererDataList;
        for (var i = 0; i < all.Length; i++) if (all[i] != null && all[i].name == "HUDRenderer") return i;
        return -1;
    }

    /// <summary>What the game makes a guitarist from in its menus.</summary>
    private static GameObject FindTemplate()
    {
        var (template, from) = Resources.FindObjectsOfTypeAll<CollectionsCosmeticSpawner>().Select(spawner => (spawner._guitaristCharacterPersonaTemplate, "the collection"))
            .Concat(Resources.FindObjectsOfTypeAll<BandMembersSpawner>().Select(spawner => (spawner._guitaristTemplate, "the band screen")))
            .Concat(Resources.FindObjectsOfTypeAll<GuitaristPersonaTemplate>().Where(one => !one.gameObject.scene.IsValid()).Select(one => (one.gameObject, "the loaded files")))
            .FirstOrDefault(found => found.Item1 != null);
        if (template == null) throw new InvalidOperationException("The game has nothing to make a guitarist from here.");
        Plugin.Logger.LogInfo($"Preview: people are made like in {from}, from '{template.name}'.");
        return template;
    }

    /// <summary>Finds what moves like the rest and costs nothing to look at in every frame.</summary>
    private void FindGuides()
    {
        _bones = _parts.Select(part => part.TryCast<SkinnedMeshRenderer>()).Where(skin => skin is not null).SelectMany(skin => skin!.bones).Where(bone => bone != null).GroupBy(bone => bone.Pointer).Select(same => same.First()).ToArray();
        var info = _performer!.GetComponentInChildren<GuitarAndBassCosmeticInfo>(true);
        if (info == null) return;
        _instrument = info.transform;
        var toInstrument = _instrument.worldToLocalMatrix;
        Bounds? room = null;
        foreach (var part in info.GetComponentsInChildren<MeshRenderer>(true))
        foreach (var corner in Corners(part.localBounds))
        {
            var at = toInstrument.MultiplyPoint3x4(part.transform.TransformPoint(corner));
            var known = room ?? new Bounds(at, Vector3.zero);
            known.Encapsulate(at);
            room = known;
        }

        _corners = room is { } all ? Corners(all) : new[] { Vector3.zero };
    }

    private PreviewFrame MeasureGuides()
    {
        var points = new List<System.Numerics.Vector3>(_bones.Length + _corners.Length);
        foreach (var bone in _bones) if (bone != null) points.Add(FromFeet(bone.position));
        if (_instrument != null)
        {
            var toWorld = _instrument.localToWorldMatrix;
            foreach (var corner in _corners) points.Add(FromFeet(toWorld.MultiplyPoint3x4(corner)));
        }

        if (points.Count == 0) points.Add(default);
        return PreviewFrame.Of(CollectionsMarshal.AsSpan(points), System.Numerics.Matrix4x4.Identity, _filming.Lens);
    }

    /// <returns>How much room the performer takes now, from each of these sides.</returns>
    private PreviewFrame[] Measure(IReadOnlyList<PreviewLens> lenses)
    {
        var all = lenses.Select(_ => PreviewFrame.Nothing).ToArray();
        foreach (var part in _parts)
        {
            if (part == null || !part.enabled || !part.gameObject.activeInHierarchy) continue;
            var (points, place) = PoseOf(part);
            for (var i = 0; i < all.Length; i++) all[i] = all[i].With(PreviewFrame.Of(points, place, lenses[i]));
        }

        return all[0].Right < all[0].Left ? lenses.Select(_ => new PreviewFrame(-0.6f, 0.6f, 1.7f)).ToArray() : all; // about as big as most, if there is nobody to see yet
    }

    /// <summary>For something that bends, the game only knows how much room it could take at most. That can be a fifth too much, so this works out the pose of now.</summary>
    /// <returns>The points, and from their axes to those of the feet.</returns>
    private (System.Numerics.Vector3[] Points, System.Numerics.Matrix4x4 Place) PoseOf(Renderer part)
    {
        if (_noPose is not null || part.TryCast<SkinnedMeshRenderer>() is not { } skin) return RoomOf(part);
        try
        {
            skin.BakeMesh(_pose, true);
            if (_pose!.vertexCount == 0) throw new InvalidOperationException($"'{part.name}' has no shape.");
            var m = skin.transform.localToWorldMatrix;
            var place = new System.Numerics.Matrix4x4(m.m00, m.m10, m.m20, 0f, m.m01, m.m11, m.m21, 0f, m.m02, m.m12, m.m22, 0f, m.m03 - Place.x, m.m13 - Place.y, m.m23 - Place.z, 1f); // that kind has its rows where Unity has the columns
            return (MemoryMarshal.Cast<Vector3, System.Numerics.Vector3>(_pose.vertices.AsSpan()).ToArray(), place);
        }
        catch (Exception error)
        {
            _noPose = error.Message;
            return RoomOf(part);
        }
    }

    private static (System.Numerics.Vector3[] Points, System.Numerics.Matrix4x4 Place) RoomOf(Renderer part) => (Corners(part.bounds).Select(FromFeet).ToArray(), System.Numerics.Matrix4x4.Identity);

    private static System.Numerics.Vector3 FromFeet(Vector3 at) => new(at.x - Place.x, at.y - Place.y, at.z - Place.z);

    private static Vector3[] Corners(Bounds room)
    {
        var (least, most) = (room.min, room.max);
        return Enumerable.Range(0, 8).Select(i => new Vector3((i & 1) == 0 ? least.x : most.x, (i & 2) == 0 ? least.y : most.y, (i & 4) == 0 ? least.z : most.z)).ToArray();
    }

    /// <summary>Goes after the hand, but slower, so that the player sees it move, and a little around it.</summary>
    private void FilmHand(double now)
    {
        var goal = _hand!.position + new Vector3(-0.04f, 0.10f, 0f);
        _aim = _filmedSince is null ? goal : Vector3.Lerp(_aim, goal, 1f - Mathf.Exp(-5f * Time.unscaledDeltaTime));
        _filmedSince ??= now;
        var way = Quaternion.Euler(-4f, 12f + 9f * (float)Math.Sin((now - _filmedSince.Value) * 0.6), 0f) * Vector3.forward;
        _camera!.transform.SetPositionAndRotation(_aim + way * HandAway, Quaternion.LookRotation(-way));
    }

    private void Aim()
    {
        var lens = _filming.Lens;
        var middle = Place + Quaternion.Euler(0f, -lens.Turn, 0f) * Vector3.right * lens.Middle + Vector3.up * lens.MiddleHeight;
        var way = Quaternion.Euler(-PreviewLens.Tilt, -lens.Turn, 0f) * Vector3.forward;
        _camera!.transform.SetPositionAndRotation(middle + way * lens.Distance, Quaternion.LookRotation(-way));
    }

    /// <summary>For the log: whether someone stays inside the window, and as big as they were.</summary>
    private void Follow(PreviewFrame seen, double seconds)
    {
        var (left, right, top) = _filming.InPicture(seen);
        Plugin.Logger.LogDebug(FormattableString.Invariant($"Preview: '{_name}' after {seconds:0.0} s: from {left * 100:0.0} to {right * 100:0.0} % of the width, middle {(left + right) * 50:0.0} %, top at {top * 100:0.0} % of the height. The window shows {_filming.Lens.Height:0.00} m, moved aside by {_filming.Lens.Middle:0.00} m. Nearest to a side so far {_filming.Nearest * 100:0.0} %."));
    }

    /// <summary>For the log: what to look at if someone is dark, missing or cut off.</summary>
    private void Describe(PreviewFrame frame)
    {
        var parts = _parts.Where(part => part != null).ToList();
        Plugin.Logger.LogInfo(FormattableString.Invariant($"Preview: '{_name}' is {frame.Top:0.00} m high and goes from {frame.Left:0.00} to {frame.Right:0.00}, the window shows {_filming.Lens.Height:0.00} m. The camera follows {_bones.Length} bones{(_instrument == null ? "" : " and the instrument")}. ") + $"Measured from {(_noPose is null ? "the pose" : $"the most room that they could take, because {_noPose}")} " +
            $"{parts.Count} parts, layers {List(parts.Select(part => $"{part.gameObject.layer}"))}, light layers {List(parts.Select(part => $"{part.renderingLayerMask}"))}, shaders {List(parts.Where(part => part.sharedMaterial != null).Select(part => part.sharedMaterial.shader.name))}.");

        static string List(IEnumerable<string> all) => string.Join(" and ", all.Distinct());
    }
}
