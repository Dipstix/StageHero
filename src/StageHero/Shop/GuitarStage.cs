using StageHero.Figures;
using StageHero.Look;
using UnityEngine;
using Object = UnityEngine.Object;

namespace StageHero.Shop;

using StageHero.Looks; // in here because there is a namespace called Look, which would win over the type

/// <summary>
/// The window of the shop for the guitar of a boss: the real one turns there, with everything that is alive on it, and a <see cref="ShopSong"/>
/// plays it. If anything about it fails, the shop has the older painted picture (see <see cref="GuitarFrame"/>).
/// </summary>
internal sealed class GuitarStage
{
    private const float Away = 3f, Angle = 22f; // in metres and degrees
    private const float Lean = -10f; // the head is a little higher
    private const float WideAngle = 25.5f, TrailRoom = 0.115f; // for the deck, whose wheels leave lines of light behind it
    private const double Lingers = 0.85; // how much slower than on average it turns at the front, and how much faster at the back

    private static readonly Vector3 Below = new(500f, -2000f, 0f); // next to the highway of LookStage
    private static readonly int Main = Shader.PropertyToID("_Main"), Glow = Shader.PropertyToID("_Glow");

    // For a still: nearer, with the body in the middle and the neck going up, because a whole guitar is only a line in a small picture.
    private const float StillAngle = 13f, StillLean = -24f;
    private const double BestAt = 3.1; // in seconds of the song

    private readonly ShopSong _song;
    private readonly bool _isForStills;
    private readonly List<Object> _made = new(); // for the guitar that is there now
    private readonly HashSet<string> _failed = new();
    private RenderTexture? _picture;
    private GameObject? _root;
    private Camera? _camera;
    private StageShow? _show;
    private Transform? _guitar;
    private Vector3 _middle;
    private string? _boss; // whose it is
    private (string Boss, Task<Parts> Work)? _reading;
    private double _turned;

    /// <param name="pulses">False for a player who does not want pulses and flashes.</param>
    /// <param name="isSimple">See <see cref="StageMood"/>.</param>
    /// <param name="isForStills">It only takes a picture when it is asked to.</param>
    public GuitarStage(bool pulses, bool? isSimple, bool isForStills = false) => (_song, _isForStills) = (new ShopSong(pulses, isSimple), isForStills);

    private sealed record Parts(GuitarShape Shape, PicturePixels Color, PicturePixels Glow);

    /// <summary>What the camera sees, or null while the guitar is still on its way.</summary>
    public Texture? Picture => _guitar == null ? null : _picture;

    /// <summary>Call this every frame.</summary>
    /// <param name="scene">What to show, or null while the shop is closed.</param>
    /// <returns>False if it is no guitar or cannot be shown, so that something else has to.</returns>
    public bool Update(LookScene? scene, double passed)
    {
        var boss = scene is null ? null : ShopCatalogue.Guitars.FirstOrDefault(guitar => guitar.Id == scene.Selected)?.Boss;
        if (boss is null || _failed.Contains(boss) || !IsThere)
        {
            if (_root != null) Release();
            return false;
        }

        try
        {
            if (_boss != boss && !Take(boss)) return true;
            _song.Move(passed);
            _show!.Show();
            _turned += passed;
            var part = 2 * Math.PI * _turned / GuitarFrame.Turn;
            var (begins, lingers) = boss == "kickflip" ? (Math.PI, 0.35) : (0, Lingers); // the best of that one is on its back
            _camera!.fieldOfView = boss == "kickflip" ? WideAngle : Angle;
            Turn(Lean, (begins + part - lingers * Math.Sin(part)) * 180 / Math.PI, boss == "kickflip" ? _middle + TrailRoom * Vector3.right : _middle);
            return true;
        }
        catch (Exception error)
        {
            _failed.Add(boss);
            Plugin.Logger.LogWarning($"The guitar of '{boss}' has a painted picture in the shop until the game is restarted, because the real thing does not work there. {error}");
            Release();
            return false;
        }
    }

    /// <summary>Takes one picture of a guitar.</summary>
    /// <param name="to">Gets the picture. It needs room for how near things are.</param>
    /// <returns>Whether it is done, or null while the files are still being read.</returns>
    public bool? Shoot(string boss, RenderTexture to)
    {
        if (_failed.Contains(boss) || !IsThere) return false;
        try
        {
            _picture = to;
            if (!Take(boss)) return null;
            _song.Skip(BestAt);
            _show!.Show();
            Turn(StillLean, boss == "kickflip" ? 160 : -12, new Vector3(0f, _middle.y, _middle.z));
            _camera!.fieldOfView = StillAngle;
            _camera.Render();
            PutAway();
            return true;
        }
        catch (Exception error)
        {
            _failed.Add(boss);
            Plugin.Logger.LogWarning($"The guitar of '{boss}' has an icon in the list of the shop until the game is restarted, because its small picture does not work. {error}");
            PutAway();
            return false;
        }
    }

    /// <param name="around">Around its neck, in degrees.</param>
    /// <param name="middle">What part of the guitar is in the middle of the picture.</param>
    private void Turn(float lean, double around, Vector3 middle)
    {
        var turn = Quaternion.Euler(0f, 0f, lean) * Quaternion.Euler((float)around, 0f, 0f);
        _guitar!.localRotation = turn;
        _guitar.localPosition = turn * -middle;
    }

    private static bool IsThere => LivingGuitar.IsThere && Effects.Has("Guitars/Body") && Effects.Has("Shop/Backdrop");

    /// <summary>Takes everything away. It is built again when it is needed.</summary>
    public void Release()
    {
        PutAway();
        if (_root != null) Object.Destroy(_root);
        _root = null;
        if (_picture != null && !_isForStills) _picture.Release(); // the page may still have it, so only its memory goes
    }

    /// <summary>The files are read on another thread, one guitar at a time.</summary>
    /// <returns>True when the guitar is there.</returns>
    private bool Take(string boss)
    {
        if (_boss is not null) PutAway();
        if (_reading is { } reading)
        {
            if (!reading.Work.IsCompleted) return false;
            _reading = null;
            if (reading.Boss == boss)
            {
                Build(boss, reading.Work.GetAwaiter().GetResult());
                return true;
            }
        }

        _reading = (boss, Task.Run(() => new Parts(GuitarShape.Of(BossFiles.ReadModel(boss)),
            PicturePixels.UnpackHalf(BossFiles.ReadPicture(boss, "color.jpg"), null), PicturePixels.UnpackHalf(BossFiles.ReadPicture(boss, "glow.jpg"), null))));
        return false;
    }

    private void Build(string boss, Parts parts)
    {
        if (_picture == null) _picture = LookStage.NewPicture();
        if (_root == null)
        {
            _root = new GameObject("Stage Hero guitars");
            Object.DontDestroyOnLoad(_root);
            _root.transform.position = Below + (_isForStills ? 200f * Vector3.right : Vector3.zero);
            _camera = LookStage.Film(_root.transform, new Vector3(0f, 0f, Away), _picture);
            _camera.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
            _camera.fieldOfView = Angle;
            _camera.enabled = !_isForStills;
        }

        var (shape, color, glow) = (Keep(BossGuitar.MeshOf(parts.Shape, boss)), Keep(Pictures.From(parts.Color, isColor: true)), Keep(Pictures.From(parts.Glow, isColor: true)));
        _show = new StageShow(_song.Mood);
        _show.Add(new[] { "Shop/Backdrop" }, _root.transform, _root.layer, uint.MaxValue);
        var body = Keep(EffectThing.MaterialOf("Guitars/Body"));
        body.SetTexture(Main, color);
        body.SetTexture(Glow, glow);
        var guitar = Keep(new GameObject($"Guitar: {boss}"));
        guitar.transform.SetParent(_root.transform, false);
        guitar.AddComponent<MeshFilter>().sharedMesh = shape;
        guitar.AddComponent<MeshRenderer>().sharedMaterial = body;
        LivingGuitar.Hang(boss, shape, color, guitar.transform, _root.layer, uint.MaxValue, made => Keep(made));
        _middle = shape.bounds.center;
        (_guitar, _boss, _turned) = (guitar.transform, boss, 0);
        _song.Begin(kind: null);
    }

    private void PutAway()
    {
        (_boss, _guitar) = (null, null);
        _show?.Destroy();
        _show = null;
        foreach (var made in _made) if (made != null) Object.Destroy(made);
        _made.Clear();
    }

    private T Keep<T>(T made) where T : Object
    {
        _made.Add(made);
        return made;
    }
}
