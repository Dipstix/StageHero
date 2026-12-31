using StageHero.Look;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace StageHero.Backdrops;

/// <summary>A calm, darker place in the picture for text to stand on.</summary>
/// <param name="Area">In the units of a <see cref="Sheet"/>.</param>
/// <param name="Soft">How wide its edge is, as a part of the screen.</param>
/// <param name="Dark">From 0 to 1.</param>
/// <param name="Blur">How often the picture is halved there.</param>
internal readonly record struct Shade(Rect Area, float Soft, float Dark, float Blur);

/// <summary>How the painting is to be shown now.</summary>
/// <param name="Look">Where the camera should go.</param>
/// <param name="Travel">About how many seconds it takes for that.</param>
/// <param name="Signal">How strong the signal in the painting is, from 0 to 1.</param>
internal readonly record struct Staging(View Look, double Travel, float Signal, Shade First, Shade Second, Shade Third = default)
{
    /// <summary>How dark the corners of the picture get.</summary>
    public float Corners { get; init; } = 0.45f;
}

/// <summary>
/// The picture behind the mod's pages and scenes, on a layer of its own, because it moves all the time and the pages do not. It
/// shows our own paintings with the effect "Picture/Backdrop". Each is loaded on another thread when it is needed, fades in over
/// the one before, and is given back when nobody sees it any more. Without a painting there is the game's own moving picture, as
/// in its menus. Something is always there, so the game's menu never shines through.
/// </summary>
internal sealed class Backdrop
{
    private const int Order = 29990;
    private const double FadeSeconds = 0.9;
    private const double PlainWait = 1.2; // the game's picture would only flash up while the first painting loads

    private readonly Sheet _plain = new("background", Order - 1);
    private readonly Func<bool> _moves;
    private readonly Dictionary<string, bool> _known = new(); // whether there is one, and it works
    private readonly List<Layer> _layers = new(); // the last is on top
    private GameObject? _root;
    private Painting? _asked;
    private Painting? _wanted; // the same if this build has it and it works
    private Task<PaintingFiles>? _loading;
    private (Painting Painting, Task<PaintingFiles> Loading)? _next; // read ahead
    private double _since;
    private object? _drawn;
    private bool _isBroken;

    /// <param name="moves">False for pictures that stand still.</param>
    public Backdrop(Func<bool> moves) => _moves = moves;

    /// <summary>The same painting if it can be shown, or else null.</summary>
    public Painting? Known(Painting painting) => !_isBroken && Has(painting) ? painting : null;

    /// <summary>This painting can be seen well.</summary>
    public bool IsSeen(Painting? painting, double now) => painting is not null && _layers.Count > 0 && _layers[^1].Painting == painting && _layers[^1].IsSeen(now);

    /// <summary>Reads a painting that will probably be asked for soon, so that it is there at once. There is only ever one of these.</summary>
    /// <param name="painting">Null if there is none, or not any more.</param>
    public void Expect(Painting? painting)
    {
        if (painting is null || _isBroken || painting == _asked || !Has(painting)) _next = null;
        else if (_next?.Painting != painting) _next = (painting, Task.Run(() => PaintingFiles.Read(painting.Name)));
    }

    /// <summary>Call this every frame while a page or scene of the mod is open.</summary>
    /// <param name="painting">What to show, or null for the game's own picture.</param>
    public void Show(Painting? painting, in Staging staging, double now)
    {
        if (_isBroken) painting = null;
        if (painting != _asked) Want(painting, now);
        Load(now);
        try { ShowLayers(staging, now); }
        catch (Exception error)
        {
            _isBroken = true;
            Plugin.Logger.LogWarning($"The paintings are off until the game is restarted, so the pages look like the game's own. {error}");
            Clear();
        }

        if (_layers.Count > 0 && _layers[0].IsFull(now)) HidePlain();
        else ShowPlain(isWaiting: _wanted is not null && (_loading is null || now - _since < PlainWait), now);
    }

    private void ShowLayers(in Staging staging, double now)
    {
        for (var i = _layers.Count - 1; i >= 0; i--) _layers[i].Show(i == _layers.Count - 1 && _layers[i].Painting == _wanted ? staging : null, _moves(), now);
        while (_layers.Count > 1 && _layers[^1].IsFull(now))
        {
            _layers[0].Release();
            _layers.RemoveAt(0);
        }

        if (_layers.Count > 0 && _wanted is null) Clear();
    }

    /// <summary>The pages are closed. Nothing is kept.</summary>
    public void Hide()
    {
        _next = null;
        if (_asked is null && _drawn is null && _layers.Count == 0) return;
        _asked = _wanted = null;
        _loading = null;
        Clear();
        HidePlain();
    }

    private void Want(Painting? painting, double now)
    {
        _asked = painting;
        _wanted = painting is not null && Has(painting) ? painting : null;
        (_since, _loading) = (now, null);
        if (_wanted is not { Name: var name } || _layers.Count > 0 && _layers[^1].Painting == _wanted) return;
        _loading = _next is { } next && next.Painting == _wanted ? next.Loading : Task.Run(() => PaintingFiles.Read(name));
        _next = null;
    }

    /// <summary>This build has the painting, as far as we know. It is asked every frame.</summary>
    private bool Has(Painting painting)
    {
        if (!_known.TryGetValue(painting.Name, out var has)) _known[painting.Name] = has = PaintingFiles.Has(painting.Name);
        return has;
    }

    private void Load(double now)
    {
        if (_wanted is not { } wanted || _loading is not { IsCompleted: true } loading) return;
        try
        {
            // Giving a big picture to the graphics card takes a few milliseconds, so each has a frame of its own.
            var files = loading.GetAwaiter().GetResult();
            if (_layers.Count == 0 || _layers[^1].Painting != wanted) _layers.Add(new Layer(wanted, Root(), now));
            if (_layers[^1].Take(files, now)) _loading = null;
        }
        catch (Exception error)
        {
            _loading = null;
            _known[wanted.Name] = false;
            if (_layers.Count > 0 && _layers[^1].Painting == wanted)
            {
                _layers[^1].Release();
                _layers.RemoveAt(_layers.Count - 1);
            }

            Plugin.Logger.LogWarning($"The painting '{wanted.Name}' cannot be shown, so the page looks like the game's own. {error}");
            _wanted = null;
        }
    }

    private Transform Root()
    {
        if (_root != null) return _root.transform;
        _root = new GameObject("StageHero paintings");
        Object.DontDestroyOnLoad(_root);
        var canvas = _root.AddComponent<UnityEngine.Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = Order;
        return _root.transform;
    }

    private void Clear()
    {
        foreach (var layer in _layers) layer.Release();
        _layers.Clear();
        if (_root != null) Object.Destroy(_root);
        _root = null;
    }

    private void HidePlain()
    {
        _plain.Hide();
        _drawn = null;
    }

    private void ShowPlain(bool isWaiting, double now)
    {
        var wanted = (isWaiting, Screen.width, Screen.height, (long)now);
        if (wanted.Equals(_drawn)) return;
        _drawn = wanted;
        var all = new Rect(0f, 0f, _plain.Width, _plain.Height);
        _plain.Begin();
        _plain.Fill(all, new Color(0.006f, 0.007f, 0.015f));
        if (!isWaiting && GameLook.Background() is { } background) _plain.Picture(all, background, new Color(0.55f, 0.55f, 0.55f));
        _plain.End();
    }

    /// <summary>One painting on the screen.</summary>
    private sealed class Layer
    {
        private static readonly int Behind = Shader.PropertyToID("_Behind"), Cut = Shader.PropertyToID("_Cut"), Depth = Shader.PropertyToID("_Depth"), Mask = Shader.PropertyToID("_Mask");
        private static readonly int Far = Shader.PropertyToID("_Far"), Near = Shader.PropertyToID("_Near"), Clock = Shader.PropertyToID("_Clock"), Signal = Shader.PropertyToID("_Signal");
        private static readonly int ShadeA = Shader.PropertyToID("_ShadeA"), ShadeB = Shader.PropertyToID("_ShadeB"), ShadeC = Shader.PropertyToID("_ShadeC"), SoftA = Shader.PropertyToID("_SoftA"), SoftB = Shader.PropertyToID("_SoftB"), SoftC = Shader.PropertyToID("_SoftC"), Look = Shader.PropertyToID("_Look");

        private readonly Camera _camera = new();
        private readonly List<Texture2D> _textures = new();
        private readonly Material _material;
        private readonly RawImage _image;
        private readonly double _begun;
        private double? _shownSince;
        private Staging _staging;

        public Layer(Painting painting, Transform root, double now)
        {
            Painting = painting;
            _begun = now;
            _material = Effects.Make("Picture/Backdrop") ?? throw new InvalidOperationException("Its effect does not work here.");
            var holder = new GameObject(painting.Name);
            holder.transform.SetParent(root, false);
            _image = holder.AddComponent<RawImage>();
            _image.raycastTarget = false;
            _image.material = _material;
            _image.enabled = false;
            var place = _image.rectTransform;
            (place.anchorMin, place.anchorMax, place.offsetMin, place.offsetMax) = (Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        }

        public Painting Painting { get; }

        public bool IsSeen(double now) => _shownSince is { } since && now - since >= FadeSeconds / 2;

        /// <summary>Nothing below it can be seen.</summary>
        public bool IsFull(double now) => _shownSince is { } since && now - since >= FadeSeconds;

        /// <summary>Takes one more of the pictures.</summary>
        /// <returns>Whether that was the last one.</returns>
        public bool Take(PaintingFiles files, double now)
        {
            var (pixels, isColor) = _textures.Count switch { 0 => (files.Color, true), 1 => (files.Behind, true), 2 => (files.Cut, false), 3 => (files.Depth, false), _ => (files.Mask, false) };
            var texture = Pictures.From(pixels, isColor);
            texture.wrapMode = TextureWrapMode.Clamp;
            texture.filterMode = FilterMode.Trilinear;
            _textures.Add(texture);
            if (_textures.Count < 5) return false;

            _image.texture = _textures[0];
            _material.mainTexture = _textures[0];
            _material.SetTexture(Behind, _textures[1]);
            _material.SetTexture(Cut, _textures[2]);
            _material.SetTexture(Depth, _textures[3]);
            _material.SetTexture(Mask, _textures[4]);
            _shownSince = now;
            return true;
        }

        /// <param name="staging">How to show it, or null to go on as before, because another one is about to take its place.</param>
        public void Show(Staging? staging, bool moves, double now)
        {
            if (_shownSince is not { } since) return;
            _staging = staging ?? _staging;
            var age = moves ? (float)(now - _begun) : 0f;
            var look = moves ? _camera.Follow(_staging.Look, _staging.Travel, now) : View.Whole;
            var aspect = Screen.width / (double)Screen.height;
            var (far, near) = (look.At(0, moves ? Painting.Parallax : 0, aspect), look.At(1, moves ? Painting.Parallax : 0, aspect));

            _material.SetVector(Far, new Vector4(far.X, far.Y, far.Width, far.Height));
            _material.SetVector(Near, new Vector4(near.X, near.Y, near.Width, near.Height));
            _material.SetVector(Clock, new Vector4(age, moves ? Painting.Flicker : 0f, moves ? Painting.Haze : 0f, moves ? Painting.Dust : 0f));
            _material.SetVector(Signal, new Vector4(_staging.Signal, Painting.Glow, moves ? (float)(now % 1) + 0.01f : 0f, age));
            Cover(ShadeA, SoftA, _staging.First);
            Cover(ShadeB, SoftB, _staging.Second);
            Cover(ShadeC, SoftC, _staging.Third);
            _material.SetVector(Look, new Vector4(Painting.Light, (float)aspect, _staging.Corners, 1.04f));

            var part = Mathf.Clamp01((float)((now - since) / FadeSeconds));
            _image.color = new Color(1f, 1f, 1f, part * part * (3f - 2f * part));
            if (!_image.enabled) _image.enabled = true;
        }

        public void Release()
        {
            if (_image != null) Object.Destroy(_image.gameObject);
            Object.Destroy(_material);
            foreach (var texture in _textures) Object.Destroy(texture);
        }

        private void Cover(int area, int soft, in Shade shade)
        {
            var (width, height) = (Sheet.ScreenWidth, Sheet.ScreenHeight);
            _material.SetVector(area, new Vector4(shade.Area.x / width, shade.Area.y / height, shade.Area.xMax / width, shade.Area.yMax / height));
            _material.SetVector(soft, new Vector4(Mathf.Max(shade.Soft, 0.001f), shade.Dark, shade.Blur, 0f));
        }
    }
}
