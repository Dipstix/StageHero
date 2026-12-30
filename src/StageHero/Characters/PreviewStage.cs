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

    private const float Wide = (float)Width / Height;
    private const float Angle = 18f; // narrow, so that nothing looks bent
    private const float Sway = 9f, SwayTime = 11f; // how far the camera goes around them, in degrees, and how long that takes
    private const double Measuring = 30; // for how long their moves are measured, in seconds, because after that they only do the same again
    private const float Tilt = 6f; // how far it looks down, so that there is a floor to see
    private const float BackdropDistance = 20f;
    private const int ShadowLayer = 9; // the game draws these as shadows, but for our camera they are black shapes

    private static readonly Vector3 Place = new(0f, -2000f, 0f);

    /// <summary>The performer looks along z. The first light is the main one, and the last shows their outline from behind.</summary>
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
    private RenderTexture? _picture;
    private GameObject? _root;
    private Transform? _people;
    private Camera? _camera;
    private Mesh? _square;
    private Mesh? _pose;
    private string? _noPose; // why the pose cannot be measured
    private GameObject? _template;
    private PreviewAssetsUnloader? _unloader;

    private GameObject? _performer;
    private string _name = "";
    private string? _boss;
    private Task<BossFiles>? _files;
    private BossFigure? _figure;
    private IEnumerator<string>? _making;
    private int _makingFrames;
    private UniTask? _loading;
    private CancellationTokenSource? _stop;
    private PreviewFrame? _frame;
    private float _shownHeight, _shownMiddle;
    private double _filmedSince, _measureAt;

    /// <summary>What the camera sees. It is always the same one, and empty while the page is closed.</summary>
    public Texture Picture => _picture ??= new RenderTexture(2 * Width, 2 * Height, 24, RenderTextureFormat.ARGB32) { name = "Stage Hero preview", hideFlags = HideFlags.HideAndDontSave }; // twice as big, for smooth edges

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
        _files = _boss is { } boss ? Task.Run(() => BossFiles.Read(boss, unpacks: true)) : null;
        _makingFrames = 0;
        _frame = null;
        _parts.Clear();
        (_unloader ??= new PreviewAssetsUnloader("StageHero")).Cancel();
        _performer = Object.Instantiate(_template, Place, Quaternion.identity, _people);
        foreach (var effect in _performer.GetComponentsInChildren<ParticleSystem>(true)) effect.gameObject.SetActive(false); // the game's flash for a new character
        _stop = new CancellationTokenSource();
        var template = _performer.GetComponent<GuitaristPersonaTemplate>();
        var playing = template._idleAnimations.Where(idle => idle.StateName.Contains(Playing, StringComparison.Ordinal)).ToArray();
        if (playing.Length > 0) template._idleAnimations = playing;
        _loading = template.Initialize(character, guitar, GlobalVariables.Cosmetics.Cast<ICosmeticLoader>(), _stop.Token);
    }

    public void Stop() => _stop?.Cancel();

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

        Aim(new PreviewFrame(-0.6f, 0.6f, 1.7f), 0f, 1f);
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
        var isFirst = _frame is null;
        if (isFirst) (_filmedSince, _measureAt) = (now, now);
        if (now >= _measureAt && now - _filmedSince < Measuring)
        {
            _measureAt = now + 0.5;
            _frame = _frame is { } known ? known.With(Measure()) : Measure();
        }

        if (isFirst) Describe(_frame!.Value);
        var turn = Sway * (float)Math.Sin((now - _filmedSince) * 2 * Math.PI / SwayTime);
        Aim(_frame!.Value, turn, isFirst ? 1f : 1f - (float)Math.Exp(-3f * Time.unscaledDeltaTime));
    }

    public void Clear()
    {
        _parts.Clear();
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
        (_figure, _files, _making) = (null, null, null); // files that are still being read are forgotten when they are done
    }

    public void Release()
    {
        Stop();
        Clear();
        foreach (var made in _made) if (made != null) Object.Destroy(made);
        _made.Clear();
        (_root, _people, _camera, _square, _pose) = (null, null, null, null, null);
        if (_picture != null) _picture.Release(); // the page keeps the picture, so only its memory goes
    }

    private void Build()
    {
        _root = Keep(new GameObject("Stage Hero preview"));
        Object.DontDestroyOnLoad(_root);
        _root.transform.position = Place;
        _people = Add("People").transform;
        _pose = Keep(new Mesh { name = "Stage Hero pose" });
        _square = Keep(new Mesh { name = "Stage Hero square" });
        _square.vertices = new[] { new Vector3(-0.5f, -0.5f), new Vector3(-0.5f, 0.5f), new Vector3(0.5f, 0.5f), new Vector3(0.5f, -0.5f) };
        _square.uv = new[] { new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(1f, 0f) };
        _square.colors = Enumerable.Repeat(Color.white, 4).ToArray();
        _square.triangles = new[] { 0, 1, 2, 0, 2, 3 };

        var holder = Add("Camera");
        holder.SetActive(false); // until it knows where its picture goes, or it would fill the screen for a frame
        _camera = holder.AddComponent<Camera>();
        _camera.targetTexture = Picture.Cast<RenderTexture>();
        _camera.clearFlags = CameraClearFlags.SolidColor;
        _camera.backgroundColor = new Color(0.012f, 0.016f, 0.034f);
        _camera.cullingMask = ~(1 << ShadowLayer);
        _camera.fieldOfView = Angle;
        _camera.nearClipPlane = 0.5f;
        _camera.farClipPlane = 30f;
        _camera.allowHDR = false;
        var renderer = PlainRenderer();
        var settings = holder.AddComponent<UniversalAdditionalCameraData>();
        settings.renderPostProcessing = false;
        settings.renderShadows = false;
        if (renderer >= 0) settings.SetRenderer(renderer);

        // Behind the performer a soft blue light, so that dark clothes stand out, and on the floor a pool of light with their shadow in it.
        var height = 2f * BackdropDistance * (float)Math.Tan(Angle / 2f * Mathf.Deg2Rad);
        Paint(holder.transform, Shape.Glow, new Vector3(0f, 0f, BackdropDistance), Quaternion.identity, new Vector2(1.6f * height * Wide, 1.3f * height), new Color(0.16f, 0.27f, 0.46f, 0.8f), 0);
        var flat = Quaternion.Euler(90f, 0f, 0f);
        Paint(_root.transform, Shape.Pool, Vector3.zero, flat, new Vector2(1.7f, 1.7f), new Color(0.35f, 0.56f, 0.9f, 0.5f), 1);
        Paint(_root.transform, Shape.Pool, Vector3.zero, flat, new Vector2(1.05f, 0.75f), new Color(0f, 0f, 0f, 0.8f), 2);
        holder.SetActive(true);

        foreach (var (from, color, strength) in Lights)
        {
            var light = Add("Light").AddComponent<Light>(); // to all sides and without shadows, because the game has no code left to change that
            light.transform.localPosition = from;
            light.range = 9f;
            light.color = color;
            light.intensity = strength;
            light.gameObject.AddComponent<UniversalAdditionalLightData>().renderingLayers = uint.MaxValue; // the game's people are not all in the same ones
        }

        Plugin.Logger.LogInfo($"Preview: the window is {Picture.width} by {Picture.height}, with {(renderer >= 0 ? $"renderer {renderer}" : "the game's usual renderer, because the plain one was not found")}.");
    }

    private GameObject Add(string name)
    {
        var thing = new GameObject(name);
        thing.transform.SetParent(_root!.transform, false);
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
    private static int PlainRenderer()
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

    private PreviewFrame Measure()
    {
        var all = new PreviewFrame(0f, 0f, 0f);
        foreach (var part in _parts)
        {
            if (part == null || !part.enabled || !part.gameObject.activeInHierarchy) continue;
            all = all.With(FrameOf(part));
        }

        return all;
    }

    /// <summary>For something that bends, the game only knows how much room it could take at most. That can be a fifth too much, so this works out the pose of now.</summary>
    private PreviewFrame FrameOf(Renderer part)
    {
        if (_noPose is not null || part.TryCast<SkinnedMeshRenderer>() is not { } skin) return FrameOf(part.bounds);
        try
        {
            skin.BakeMesh(_pose, true);
            if (_pose!.vertexCount == 0) throw new InvalidOperationException($"'{part.name}' has no shape.");
            var m = skin.transform.localToWorldMatrix;
            var place = new System.Numerics.Matrix4x4(m.m00, m.m10, m.m20, 0f, m.m01, m.m11, m.m21, 0f, m.m02, m.m12, m.m22, 0f, m.m03 - Place.x, m.m13 - Place.y, m.m23 - Place.z, 1f); // that kind has its rows where Unity has the columns
            return PreviewFrame.Of(MemoryMarshal.Cast<Vector3, System.Numerics.Vector3>(_pose.vertices.AsSpan()), place, Sway);
        }
        catch (Exception error)
        {
            _noPose = error.Message;
            return FrameOf(part.bounds);
        }
    }

    private static PreviewFrame FrameOf(Bounds room)
    {
        var (least, most) = (room.min - Place, room.max - Place);
        var corners = new System.Numerics.Vector3[8];
        for (var i = 0; i < corners.Length; i++) corners[i] = new((i & 1) == 0 ? least.x : most.x, (i & 2) == 0 ? least.y : most.y, (i & 4) == 0 ? least.z : most.z);
        return PreviewFrame.Of(corners, System.Numerics.Matrix4x4.Identity, Sway);
    }

    /// <param name="turn">How far the camera has gone around the performer, in degrees.</param>
    /// <param name="speed">How much of the way to go, from 0 to 1.</param>
    private void Aim(PreviewFrame frame, float turn, float speed)
    {
        _shownHeight = Mathf.Lerp(_shownHeight, frame.Height(Wide), speed);
        _shownMiddle = Mathf.Lerp(_shownMiddle, frame.Middle, speed);
        var distance = _shownHeight / 2f / (float)Math.Tan(Angle / 2f * Mathf.Deg2Rad);
        var middle = Place + new Vector3(_shownMiddle, PreviewFrame.MiddleHeight(_shownHeight), 0f);
        var way = Quaternion.Euler(-Tilt, turn, 0f) * Vector3.forward;
        _camera!.transform.SetPositionAndRotation(middle + way * distance, Quaternion.LookRotation(-way));
    }

    /// <summary>For the log: what to look at if someone is dark, missing or cut off.</summary>
    private void Describe(PreviewFrame frame)
    {
        var parts = _parts.Where(part => part != null).ToList();
        Plugin.Logger.LogInfo(FormattableString.Invariant($"Preview: '{_name}' is {frame.Top:0.00} m high and goes from {frame.Left:0.00} to {frame.Right:0.00}, the window shows {frame.Height(Wide):0.00} m. ") + $"Measured from {(_noPose is null ? "the pose" : $"the most room that they could take, because {_noPose}")} " +
            $"{parts.Count} parts, layers {List(parts.Select(part => $"{part.gameObject.layer}"))}, light layers {List(parts.Select(part => $"{part.renderingLayerMask}"))}, shaders {List(parts.Where(part => part.sharedMaterial != null).Select(part => part.sharedMaterial.shader.name))}.");

        static string List(IEnumerable<string> all) => string.Join(" and ", all.Distinct());
    }
}
