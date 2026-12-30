using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace StageHero.Look;

/// <summary>
/// A see-through sheet over the game that text, boxes and icons are put on. Everything is asked for again every frame,
/// between <see cref="Begin"/> and <see cref="End"/>, but only what changed is passed on to the game. Sizes are for a
/// screen 1080 high, the same as the game's own menus, and are scaled to the real one.
/// </summary>
internal sealed class Sheet
{
    /// <summary>What everything is laid out for. Screens that are less wide for their height get a smaller picture instead.</summary>
    private const float SmallestWidth = 1800f;

    private const float TitleBottom = 110f;

    private readonly string _name;
    private readonly int _order;
    private readonly List<Item> _items = new();
    private readonly Dictionary<(string, Typeface, int, float), Vector2> _sizes = new();
    private GameObject? _root;
    private UnityEngine.Canvas _canvas = null!;
    private CanvasGroup _group = null!;
    private TextMeshProUGUI _ruler = null!;
    private int _used;
    private int _shown;
    private float _away;

    /// <param name="order">Sheets with a higher number are on top.</param>
    public Sheet(string name, int order)
    {
        _name = $"StageHero {name}";
        _order = order;
    }

    public float Width => ScreenWidth;

    public float Height => ScreenHeight;

    /// <summary>The screen in the units of a sheet.</summary>
    public static float ScreenWidth => Screen.width / Scale;

    public static float ScreenHeight => Screen.height / Scale;

    private static float Scale => Math.Min(Screen.height / 1080f, Screen.width / SmallestWidth);

    /// <param name="strength">From 0, invisible, to 1.</param>
    /// <param name="away">How far everything still is from its place: the title above it, and all the rest below it.</param>
    public void Begin(float strength = 1f, float away = 0f)
    {
        _away = away;
        if (_root == null) Create();
        if (!_root!.activeSelf) _root.SetActive(true);
        _canvas.scaleFactor = Scale;
        _group.alpha = strength;
        _used = 0;
    }

    /// <summary>Takes away what was there last time but not this time.</summary>
    public void End()
    {
        for (var i = _used; i < _shown; i++) _items[i].Hide();
        _shown = _used;
    }

    public void Hide()
    {
        if (_root != null && _root.activeSelf) _root.SetActive(false);
    }

    public void Fill(Rect area, Color color) => Show(new Drawing(At(area), Of(color)));

    /// <summary>A straight line in any direction.</summary>
    public void Line(Vector2 from, Vector2 to, float thickness, Color color) => Line(from, to, thickness, color, Shape.Plain);

    /// <summary>The same, but soft like light.</summary>
    public void SoftLine(Vector2 from, Vector2 to, float thickness, Color color) => Line(from, to, thickness, color, Shape.Glow);

    private void Line(Vector2 from, Vector2 to, float thickness, Color color, Shape shape)
    {
        var way = to - from;
        var across = new Vector2(way.y, -way.x).normalized * thickness / 2f;
        Show(new Drawing((from.x + across.x, from.y + across.y, way.magnitude, thickness), Of(color), shape, Turn: -Mathf.Atan2(way.y, way.x) * Mathf.Rad2Deg));
    }

    /// <summary>A box with slightly rounded corners and a thin edge, as the game's menus have them.</summary>
    public void Box(Rect area, Color fill, Color edge)
    {
        if (fill.a > 0f) Show(new Drawing(At(area), Of(fill), Shape: Shape.Rounded));
        if (edge.a > 0f) Show(new Drawing(At(area), Of(edge), Shape: Shape.Edge));
    }

    /// <summary>A rounded box that fades out towards its right side, for the selected item.</summary>
    public void Glow(Rect area, Color color) => Show(new Drawing(At(area), Of(color), Shape: Shape.Fading));

    /// <summary>Darker ground for words that lie on a painting. It fades out around the area.</summary>
    public void Shade(Rect area, float strength)
    {
        const float edge = Shapes.SoftEdge;
        Show(new Drawing((area.x - edge, area.y - edge, area.width + 2f * edge, area.height + 2f * edge), (0f, 0f, 0f, strength), Shape: Shape.Soft));
    }

    /// <summary>Does nothing if the game does not have the icon.</summary>
    public void Icon(float x, float y, float size, Icon icon, Color? color = null)
    {
        if (icon == Look.Icon.Tick) // has a wide empty border
        {
            x -= size * 0.3f;
            y -= size * 0.3f;
            size *= 1.6f;
        }

        if (icon == Look.Icon.Lock) Show(new Drawing((x, y, size, size), Of(color ?? Color.white), Shape: Shape.Padlock));
        else if (GameLook.Get(icon) is { } sprite) Show(new Drawing((x, y, size, size), Of(color ?? Color.white), Picture: sprite.Pointer), sprite: sprite);
    }

    /// <summary>A star of our own, for where the game does not have one.</summary>
    /// <param name="light">For the sides that the light falls on.</param>
    public void Star(Rect area, Color color, Color light)
    {
        Show(new Drawing(At(area), Of(color), Shape: Shape.Star));
        Show(new Drawing(At(area), Of(light), Shape: Shape.StarLight));
    }

    /// <summary>The picture of an attack in a guitar battle.</summary>
    public void Icon(float x, float y, float size, Play.Attack attack, Color color)
    {
        var sprite = Shapes.Get(attack);
        Show(new Drawing((x, y, size, size), Of(color), Picture: sprite.Pointer), sprite: sprite);
    }

    public void Picture(Rect area, Texture picture, Color color) => Show(new Drawing(At(area), Of(color), Picture: picture.Pointer), picture: picture);

    /// <param name="wrap">Goes on over more lines. Otherwise text that does not fit in the width ends in dots.</param>
    /// <param name="turn">In degrees, against the clock, around the top left corner of the area. Then the area has to be high enough for the text.</param>
    public void Text(Rect area, string text, Typeface typeface, int size, Color color, TextAnchor anchor = TextAnchor.MiddleLeft, bool wrap = false, float turn = 0f)
    {
        // A text that is taller than its area would not be shown at all.
        if (!wrap && turn == 0f && area.height < size * 2f) area = new Rect(area.x, area.y + area.height / 2f - size, area.width, size * 2f);
        if (text != "") Show(new Drawing(At(area), Of(color), Text: text, Typeface: typeface, Size: size, Anchor: anchor, Wrap: wrap, Turn: turn));
    }

    /// <summary>How big a text will be.</summary>
    public Vector2 Measure(string text, Typeface typeface, int size, float maxWidth = 10000f)
    {
        var key = (text, typeface, size, maxWidth);
        if (_sizes.TryGetValue(key, out var measured)) return measured;
        if (_sizes.Count > 200) _sizes.Clear();

        var font = GameLook.Get(typeface);
        if (font != null) _ruler.font = font;
        _ruler.fontSize = size;
        _ruler.textWrappingMode = TextWrappingModes.Normal;
        measured = _ruler.GetPreferredValues(text, maxWidth, 10000f);
        if (font != null) _sizes[key] = measured; // or measure again once the game has loaded it
        return measured;
    }

    private static (float, float, float, float) At(Rect area) => (area.x, area.y, area.width, area.height);

    private static (float, float, float, float) Of(Color color) => (color.r, color.g, color.b, color.a);

    private void Show(Drawing drawing, Sprite? sprite = null, Texture? picture = null)
    {
        if (_away != 0f) drawing = drawing with { Area = drawing.Area with { Y = drawing.Area.Y + (drawing.Area.Y < TitleBottom ? -_away : _away) } };
        if (_used == _items.Count) _items.Add(new Item(_root!.transform));
        _items[_used++].Show(drawing, sprite, picture);
    }

    private void Create()
    {
        _items.Clear();
        _sizes.Clear();
        _shown = 0;
        _root = new GameObject(_name);
        Object.DontDestroyOnLoad(_root);
        _canvas = _root.AddComponent<UnityEngine.Canvas>();
        _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        _canvas.sortingOrder = _order;
        _canvas.additionalShaderChannels = AdditionalCanvasShaderChannels.TexCoord1; // the game's text needs it
        _group = _root.AddComponent<CanvasGroup>();
        _group.blocksRaycasts = false;

        var ruler = new GameObject("Ruler");
        ruler.transform.SetParent(_root.transform, false);
        _ruler = ruler.AddComponent<TextMeshProUGUI>();
        _ruler.enabled = false;
    }

    /// <summary>What is in one place of the sheet, in simple types that are quick to compare. An equal one looks the same, so it is not passed on.</summary>
    private readonly record struct Drawing(
        (float X, float Y, float Width, float Height) Area, (float R, float G, float B, float A) Color, Shape Shape = Shape.Plain, IntPtr Picture = default,
        string? Text = null, Typeface Typeface = Typeface.Body, int Size = 0, TextAnchor Anchor = TextAnchor.MiddleLeft, bool Wrap = false, float Turn = 0f);

    /// <summary>One place of the sheet, which can hold any kind of drawing.</summary>
    private sealed class Item
    {
        private readonly Transform _sheet;
        private Image? _image;
        private RawImage? _picture;
        private TextMeshProUGUI? _text;
        private Drawing? _now;
        private bool _hasFont;

        public Item(Transform sheet)
        {
            _sheet = new GameObject("Item").AddComponent<RectTransform>();
            _sheet.SetParent(sheet, false);
            Place(_sheet.Cast<RectTransform>(), (0f, 0f, 0f, 0f));
        }

        public void Hide()
        {
            _now = null;
            Use(null);
        }

        public void Show(in Drawing drawing, Sprite? sprite = null, Texture? picture = null)
        {
            if (_now == drawing && (drawing.Text is null || _hasFont)) return;
            _now = drawing;

            Graphic graphic;
            if (drawing.Text is not null) graphic = ShowText(drawing);
            else if (picture is not null)
            {
                _picture ??= Add<RawImage>("Picture");
                _picture.texture = picture;
                graphic = _picture;
            }
            else
            {
                _image ??= Add<Image>("Image");
                _image.sprite = sprite ?? Shapes.Get(drawing.Shape);
                _image.type = sprite is null && drawing.Shape is not (Shape.Plain or Shape.Padlock or Shape.Glow) ? Image.Type.Sliced : Image.Type.Simple;
                _image.preserveAspect = sprite is not null;
                graphic = _image;
            }

            graphic.color = new Color(drawing.Color.R, drawing.Color.G, drawing.Color.B, drawing.Color.A);
            Place(graphic.rectTransform, drawing.Area);
            graphic.rectTransform.localEulerAngles = new Vector3(0f, 0f, drawing.Turn); // around its top left corner
            Use(graphic);
        }

        private Graphic ShowText(in Drawing drawing)
        {
            _text ??= Add<TextMeshProUGUI>("Text");
            var font = GameLook.Get(drawing.Typeface);
            _hasFont = font != null;
            if (_hasFont) _text.font = font;
            _text.richText = false; // a song title may have anything in it
            _text.fontSize = drawing.Size;
            _text.alignment = drawing.Anchor switch
            {
                TextAnchor.UpperLeft => TextAlignmentOptions.TopLeft,
                TextAnchor.MiddleCenter => TextAlignmentOptions.Center,
                TextAnchor.MiddleRight => TextAlignmentOptions.Right,
                _ => TextAlignmentOptions.Left,
            };
            _text.textWrappingMode = drawing.Wrap ? TextWrappingModes.Normal : TextWrappingModes.NoWrap;
            _text.overflowMode = TextOverflowModes.Ellipsis;
            _text.text = drawing.Text;
            return _text;
        }

        private void Use(Graphic? graphic)
        {
            Set(_image);
            Set(_picture);
            Set(_text);

            void Set(Graphic? each)
            {
                if (each is not null && each.enabled != (each == graphic)) each.enabled = each == graphic;
            }
        }

        private T Add<T>(string name) where T : Graphic
        {
            var holder = new GameObject(name);
            holder.transform.SetParent(_sheet, false);
            var graphic = holder.AddComponent<T>();
            graphic.raycastTarget = false;
            return graphic;
        }

        /// <summary>Places are counted from the top left corner, downwards.</summary>
        private static void Place(RectTransform transform, (float X, float Y, float Width, float Height) area)
        {
            transform.anchorMin = transform.anchorMax = transform.pivot = new Vector2(0f, 1f);
            transform.anchoredPosition = new Vector2(area.X, -area.Y);
            transform.sizeDelta = new Vector2(area.Width, area.Height);
        }
    }
}
