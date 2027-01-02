using StageHero.Characters;
using StageHero.Look;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Object = UnityEngine.Object;

namespace StageHero.Shop;

using StageHero.Looks; // in here because there is a namespace called Look, which would win over the type

/// <summary>
/// The window of the shop: a small highway far below the menu, with a camera of our own in front of it. It has the same effects as in a song,
/// and a <see cref="ShopSong"/> that plays by itself. If anything about it fails, the shop has the older painted pictures (see <see cref="LookWindow"/>).
/// Another one of these makes the small stills for the list (see <see cref="LookStills"/>).
/// </summary>
internal sealed class LookStage
{
    /// <summary>How big the window is on the page.</summary>
    public const int Width = 852, Height = 596;

    private const float NotesAbove = 0.1f; // as in a song
    private const float SeenFrom = 28f; // notes come into the picture here

    private static readonly Vector3 Below = new(400f, -2000f, 0f); // where none of the game's cameras and lights reach

    /// <summary>Where a picture is taken from.</summary>
    /// <param name="Tilt">How far down it looks, in degrees.</param>
    /// <param name="Angle">How much it sees, in degrees.</param>
    private readonly record struct Shot(Vector3 Eye, float Tilt, float Angle);

    // A lane is seen from where the player sees a highway, but nearer to what matters on it. Stage Power also builds things at the far end,
    // higher than the lane. Notes are small, so the camera goes to them.
    private static readonly Shot ForLane = new(new Vector3(0f, 5.075f, -11.58f), 17.9f, 23.2f), ForPower = new(new Vector3(0f, 5.075f, -11.58f), 12.0f, 34f);
    private static readonly Shot ForNotes = new(new Vector3(0f, 2.8f, -4.2f), 21f, 41f), ForFire = new(new Vector3(0f, 3.6f, -7.4f), 18f, 42f);
    private static readonly Shot StillOfPower = new(new Vector3(0f, 5.075f, -11.58f), 11.0f, 30f), StillOfNotes = new(new Vector3(0f, 2.3f, 6.1f), 36f, 25f), StillOfFire = new(new Vector3(0f, 3.6f, -7.4f), 23f, 20f);

    /// <summary>In seconds of the song: when a look is at its best, for the still.</summary>
    private const double BestOfLane = 4.6, BestOfPower = 3.7, BestOfNotes = 1, BestOfFire = 9.1;

    /// <summary>What a lane is wanted for, close enough to be seen in a small picture: when that is, how far down it is, and how much of the picture it takes.</summary>
    private static readonly Dictionary<string, (double At, float Tilt, float Angle)> BestOf = new()
    {
        ["lane.garage"] = (BestOfLane, 13.5f, 9.7f), // fireworks over the street
        ["lane.bar"] = (5.7, 16.8f, 10.9f), // the bell
        ["lane.static"] = (BestOfLane, 16.4f, 10.5f), // the face
        ["lane.deep"] = (BestOfLane, 17f, 7.7f), // the eye
        ["lane.horizon"] = (BestOfLane, 17.2f, 9.3f), // the black hole
        ["lane.site"] = (BestOfLane, 14.6f, 9.3f), // the hard hat
        ["lane.glass"] = (BestOfLane, 16f, 9.7f), // the rose
        ["lane.gold"] = (BestOfLane, 16f, 10.5f), // the record
    };

    /// <summary>The same for a fire: each in the colour that no other has.</summary>
    private static readonly Dictionary<string, double> BestOfFires = new() { ["fire.own"] = 3.2, ["fire.arcade"] = 5.5, ["fire.ice"] = 3.2, ["fire.ghost"] = 3.2, ["fire.bird"] = 5.5 };

    private static readonly ShopNote[] NotesOfStill = { new(1, 0, 9), new(2, 1, 9), new(3, 0, 9) };

    private readonly ShopSong _song;
    private readonly bool _isForStills;
    private readonly List<Object> _made = new(); // for the highway, until the shop closes
    private readonly List<Object> _dressing = new(); // for what is on it now
    private readonly MeshRenderer[] _notes = new MeshRenderer[ShopSong.Notes];
    private readonly MeshFilter[] _shapes = new MeshFilter[ShopSong.Notes];
    private readonly Transform[] _places = new Transform[ShopSong.Notes];
    private readonly Material?[] _colors = new Material?[(StageMood.PowerColor + 1) * 3];
    private readonly Mesh?[] _kinds = new Mesh?[3]; // each kind of note has a shape of its own
    private RenderTexture? _picture;
    private GameObject? _root;
    private Material? _highway;
    private Camera? _camera;
    private StageShow? _show;
    private LookScene? _shown;
    private bool _hasFailed;

    /// <param name="pulses">False for a player who does not want pulses and flashes.</param>
    /// <param name="isSimple">See <see cref="StageMood"/>.</param>
    /// <param name="isForStills">It only takes a picture when it is asked to.</param>
    public LookStage(bool pulses, bool? isSimple, bool isForStills = false) => (_song, _isForStills) = (new ShopSong(pulses, isSimple), isForStills);

    /// <summary>How the song in it goes.</summary>
    public StageMood Mood => _song.Mood;

    /// <summary>How much darker the lane is than in the shop, from 0 to 1. For the options.</summary>
    public float Darkness { get; set; }

    /// <summary>What the camera sees, or null while there is nothing to see.</summary>
    public Texture? Picture => _shown is null ? null : _picture;

    /// <summary>Call this every frame.</summary>
    /// <param name="scene">What to show, or null while the shop is closed.</param>
    /// <param name="isBought">The player has just bought it, so it is at its best at once.</param>
    /// <returns>False if it cannot show this one, so that something else has to.</returns>
    public bool Update(LookScene? scene, double passed, bool isBought = false)
    {
        if (scene is null || _hasFailed || !CanShow(scene))
        {
            if (_root != null) Release();
            return false;
        }

        try
        {
            if (_root == null) Build(_picture ??= NewPicture());
            if (scene != _shown || isBought) Dress(scene, isBought);
            _song.Move(passed);
            _show!.Darkness = Darkness;
            _show.Show();
            Place(_song.Coming);
            return true;
        }
        catch (Exception error)
        {
            _hasFailed = true;
            Plugin.Logger.LogWarning($"The window of the shop has painted pictures until the game is restarted, because the real thing does not work there. {error}");
            Release();
            return false;
        }
    }

    /// <summary>Takes one picture of a look at its best.</summary>
    /// <param name="to">Gets the picture. It needs room for how near things are.</param>
    /// <returns>False if it cannot show this one.</returns>
    public bool Shoot(LookScene scene, RenderTexture to)
    {
        if (_hasFailed || !CanShow(scene)) return false;
        try
        {
            if (_root == null) Build(to);
            Dress(scene);
            _song.Skip(LookCatalogue.All.First(look => look.Id == scene.Selected).Kind switch { LookKind.Lane => BestOf.TryGetValue(scene.Selected, out var best) ? best.At : BestOfLane, LookKind.Power => BestOfPower, LookKind.Fire => BestOfFires.GetValueOrDefault(scene.Selected, BestOfFire), _ => BestOfNotes });
            _show!.Show();
            Place(scene.Notes is null ? default : NotesOfStill); // without plain notes, which would only be in the way
            _camera!.Render();
            Undress();
            return true;
        }
        catch (Exception error)
        {
            _hasFailed = true;
            Plugin.Logger.LogWarning($"The list of the shop has icons in place of small pictures until the game is restarted, because those do not work. {error}");
            Release();
            return false;
        }
    }

    /// <summary>Takes everything away. It is built again when it is needed.</summary>
    public void Release()
    {
        Undress();
        foreach (var made in _made) if (made != null) Object.Destroy(made);
        _made.Clear();
        (_root, _highway, _camera) = (null, null, null);
        if (_picture != null) _picture.Release(); // the page may still have it, so only its memory goes
    }

    /// <summary>The selected look must be made of effects that work here. What the player wears around it may be missing.</summary>
    private static bool CanShow(LookScene scene) => WorkingEffectsOf(scene.Selected).Any() && Effects.Has("Shop/Highway") && Effects.Has("Shop/Note") && Effects.Has("Shop/Backdrop");

    private static IReadOnlyList<string> WorkingEffectsOf(string? id) => LookCatalogue.All.FirstOrDefault(look => look.Id == id) is { } look && look.Effects.All(Effects.Has) ? look.Effects : Array.Empty<string>();

    private void Build(RenderTexture picture)
    {
        _root = Keep(new GameObject("Stage Hero shop"), _made);
        Object.DontDestroyOnLoad(_root);
        _root.transform.position = Below + (_isForStills ? 200f * Vector3.right : Vector3.zero);
        Add("Shop/Backdrop");
        _highway = Add("Shop/Highway");
        for (var i = 0; i < ShopSong.Notes; i++)
        {
            var note = new GameObject("Note");
            note.transform.SetParent(_root.transform, false);
            _shapes[i] = note.AddComponent<MeshFilter>();
            (_places[i], _notes[i]) = (note.transform, Plain(note.AddComponent<MeshRenderer>()));
        }

        _camera = Film(_root.transform, ForLane.Eye, picture);
        _camera.enabled = !_isForStills;
        if (!_isForStills) Plugin.Logger.LogInfo($"Shop: the window is {picture.width} by {picture.height}.");
    }

    /// <summary>What the pictures for the window are drawn on. It is twice as big, for smooth edges.</summary>
    public static RenderTexture NewPicture() => new(2 * Width, 2 * Height, 24, RenderTextureFormat.ARGB32) { name = "Stage Hero shop", hideFlags = HideFlags.HideAndDontSave };

    /// <summary>A camera of our own for the window.</summary>
    /// <param name="on">What it goes with.</param>
    /// <param name="from">Where it is on that.</param>
    public static Camera Film(Transform on, Vector3 from, RenderTexture picture)
    {
        var holder = new GameObject("Camera");
        holder.transform.SetParent(on, false);
        holder.SetActive(false); // until it knows where its picture goes, or it would fill the screen for a frame
        holder.transform.localPosition = from;
        var camera = holder.AddComponent<Camera>();
        camera.targetTexture = picture;
        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = Color.black;
        camera.nearClipPlane = 0.3f;
        camera.farClipPlane = 60f;
        camera.allowHDR = false;
        var settings = holder.AddComponent<UniversalAdditionalCameraData>();
        settings.renderPostProcessing = false;
        settings.renderShadows = false;
        if (PreviewStage.PlainRenderer() is >= 0 and var renderer) settings.SetRenderer(renderer);
        holder.SetActive(true);
        return camera;
    }

    private Material Add(string effect)
    {
        var thing = new GameObject(effect);
        thing.transform.SetParent(_root!.transform, false);
        thing.AddComponent<MeshFilter>().sharedMesh = Keep(EffectThing.MeshOf(effect), _made);
        var material = Keep(EffectThing.MaterialOf(effect), _made);
        Plain(thing.AddComponent<MeshRenderer>()).sharedMaterial = material;
        return material;
    }

    private static MeshRenderer Plain(MeshRenderer renderer)
    {
        renderer.shadowCastingMode = ShadowCastingMode.Off;
        renderer.receiveShadows = false;
        return renderer;
    }

    /// <summary>Puts the looks on the highway, and begins the song again.</summary>
    private void Dress(LookScene scene, bool isForPower = false)
    {
        Undress();
        _show = new StageShow(_song.Mood);
        var lane = WorkingEffectsOf(scene.Lane);
        var notes = WorkingEffectsOf(scene.Notes);
        foreach (var look in new[] { lane, notes, WorkingEffectsOf(scene.Power), WorkingEffectsOf(scene.Fire) }) _show.Add(look.Where(effect => !effect.StartsWith("Notes/")), _root!.transform, _root.layer, uint.MaxValue);
        _highway!.SetFloat("_Plain", lane.Count == 0 ? 1 : 0);
        var note = notes.FirstOrDefault(effect => effect.StartsWith("Notes/")) ?? "Shop/Note";
        for (var kind = 0; kind < _kinds.Length; kind++) _kinds[kind] = Keep(EffectThing.MeshOf(note, kind), _dressing);
        for (var i = 0; i < _colors.Length; i++)
        {
            var material = _colors[i] = Keep(EffectThing.MaterialOf(note), _dressing);
            material.EnableKeyword("ONE_BY_ONE");
            material.SetFloat("_Color", i / 3);
            material.SetFloat("_Kind", i % 3);
        }

        var selected = LookCatalogue.All.First(look => look.Id == scene.Selected).Kind;
        var shot = selected switch
        {
            LookKind.Lane => !_isForStills ? ForLane : BestOf.TryGetValue(scene.Selected, out var best) ? ForLane with { Tilt = best.Tilt, Angle = best.Angle } : ForLane,
            LookKind.Power => _isForStills ? StillOfPower : ForPower,
            LookKind.Fire => _isForStills ? StillOfFire : ForFire,
            _ => _isForStills ? StillOfNotes : ForNotes,
        };
        _camera!.transform.localPosition = shot.Eye;
        _camera.transform.localRotation = Quaternion.Euler(shot.Tilt, 0f, 0f);
        _camera.fieldOfView = shot.Angle;
        _song.Begin(selected, isForPower);
        _shown = scene;
    }

    private void Undress()
    {
        _shown = null;
        _show?.Destroy();
        _show = null;
        foreach (var made in _dressing) if (made != null) Object.Destroy(made);
        _dressing.Clear();
    }

    private void Place(ReadOnlySpan<ShopNote> coming)
    {
        for (var i = 0; i < _notes.Length; i++)
        {
            var (fret, kind, away) = i < coming.Length ? coming[i] : new ShopNote(-1, 0, 0);
            var isSeen = fret >= 0 && away < SeenFrom;
            if (_notes[i].enabled != isSeen) _notes[i].enabled = isSeen;
            if (!isSeen) continue;
            _places[i].localPosition = new Vector3(fret - 2, NotesAbove, (float)away);
            _shapes[i].sharedMesh = _kinds[kind];
            _notes[i].sharedMaterial = _colors[(_song.IsPowerOn ? StageMood.PowerColor : fret) * 3 + kind];
        }
    }

    private static T Keep<T>(T made, List<Object> on) where T : Object
    {
        on.Add(made);
        return made;
    }
}
