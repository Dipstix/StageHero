using StageHero.Play;
using UnityEngine;

namespace StageHero.Look;

internal enum Shape { Plain, Rounded, Edge, Fading, Padlock, Glow, Pool, Soft, Star, StarLight }

/// <summary>Draws the few shapes that the mod needs itself. Their corners keep their size when a box is stretched.</summary>
internal static class Shapes
{
    private const int Size = 32;
    private const float Radius = 6f;
    private const int Border = 10;

    /// <summary>How wide the edge of a soft box is.</summary>
    public const int SoftEdge = 28;

    private static readonly Dictionary<Shape, Sprite> Made = new();
    private static readonly Dictionary<Attack, Sprite> Attacks = new();

    /// <summary>Null is a plain rectangle.</summary>
    public static Sprite? Get(Shape shape)
    {
        if (shape == Shape.Plain) return null;
        if (Made.TryGetValue(shape, out var sprite) && sprite != null) return sprite;

        return Made[shape] = shape switch
        {
            Shape.Padlock => Make(2 * Size, 0, Padlock),
            Shape.Glow => Make(2 * Size, 0, Glow),
            Shape.Pool => Make(2 * Size, 0, Pool),
            Shape.Soft => Make(2 * Size, SoftEdge, Soft),
            Shape.Star => Make(4 * Size, 0, (x, y) => Star(x, y, onlyLight: false)),
            Shape.StarLight => Make(4 * Size, 0, (x, y) => Star(x, y, onlyLight: true)),
            _ => Make(Size, Border, (x, y) => Strength(shape, x, y)),
        };
    }

    public static Sprite Get(Attack attack) =>
        Attacks.TryGetValue(attack, out var sprite) && sprite != null ? sprite : Attacks[attack] = Make(AttackShapes.Size, 0, (x, y) => AttackShapes.At(attack, x, y));

    private static Sprite Make(int size, int border, Func<float, float, float> strength)
    {
        var texture = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.HideAndDontSave };
        for (var y = 0; y < size; y++)
        {
            for (var x = 0; x < size; x++) texture.SetPixel(x, y, new Color(1f, 1f, 1f, strength(x + 0.5f, y + 0.5f)));
        }

        texture.Apply();
        var sprite = Sprite.Create(texture, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(border, border, border, border));
        sprite.hideFlags = HideFlags.HideAndDontSave;
        return sprite;
    }

    /// <summary>A closed padlock, on 64 by 64 points counted from the bottom. The game only has an open one.</summary>
    private static float Padlock(float x, float y)
    {
        var side = Math.Abs(x - 32f);
        var body = Math.Min(21f - side, Math.Min(y - 5f, 36f - y));

        // Two straight legs with half a ring on top, 6 thick.
        var fromMiddle = y > 44f ? (float)Math.Sqrt(side * side + (y - 44f) * (y - 44f)) : side;
        var shackle = y < 34f ? -1f : 3f - Math.Abs(fromMiddle - 12f);

        var keyhole = Math.Max(4f - (float)Math.Sqrt(side * side + (y - 23f) * (y - 23f)), Math.Min(2f - side, Math.Min(y - 13f, 23f - y)));
        return Math.Clamp(Math.Max(body, shackle) + 0.5f, 0f, 1f) * Math.Clamp(0.5f - keyhole, 0f, 1f);
    }

    /// <summary>Brightest along the middle, and gone at all four sides.</summary>
    private static float Glow(float x, float y)
    {
        var across = Mathf.SmoothStep(0f, 1f, 1f - Math.Abs(y / Size - 1f));
        var along = Mathf.SmoothStep(0f, 1f, 2.5f * (1f - Math.Abs(x / Size - 1f)));
        return across * across * along;
    }

    /// <summary>Brightest in the middle, and gone at the edge of a circle.</summary>
    private static float Pool(float x, float y) => Mathf.SmoothStep(0f, 1f, 1f - (float)Math.Sqrt((x / Size - 1f) * (x / Size - 1f) + (y / Size - 1f) * (y / Size - 1f)));

    /// <summary>A box that fades out to all sides.</summary>
    private static float Soft(float x, float y) => Mathf.SmoothStep(0f, 1f, (Size - Math.Abs(x - Size)) / SoftEdge) * Mathf.SmoothStep(0f, 1f, (Size - Math.Abs(y - Size)) / SoftEdge);

    /// <summary>A star with five points, on 128 by 128 points counted from the bottom.</summary>
    /// <param name="onlyLight">Just the side of each point that the light falls on, so that it looks cut like a stone.</param>
    private static float Star(float x, float y, bool onlyLight)
    {
        const float tip = 62f, dent = 29f, middle = 2f * Size, half = Mathf.PI / 5f;
        var (right, up) = (x - middle, y - middle + 3f); // it has two points below and one above, so its middle is a little higher
        var far = (float)Math.Sqrt(right * right + up * up);
        var angle = Mathf.Atan2(right, up); // from the top, to the right
        var fromTip = angle - 2f * half * Mathf.Round(angle / (2f * half));
        var (along, aside) = (far * Mathf.Cos(fromTip), far * Mathf.Abs(Mathf.Sin(fromTip)));

        // The edge runs from the tip to the dent next to it.
        var edge = new Vector2(dent * Mathf.Cos(half) - tip, dent * Mathf.Sin(half));
        var inside = ((tip - along) * edge.y + aside * edge.x) / edge.magnitude;
        var light = onlyLight ? Math.Clamp(0.5f - far * Mathf.Sin(fromTip), 0f, 1f) : 1f;
        return Math.Clamp(inside + 0.5f, 0f, 1f) * light;
    }

    private static float Strength(Shape shape, float x, float y)
    {
        // How far this point is inside the edge.
        var dx = Math.Max(Math.Abs(x - Size / 2f) - (Size / 2f - Radius), 0f);
        var dy = Math.Max(Math.Abs(y - Size / 2f) - (Size / 2f - Radius), 0f);
        var straight = Math.Min(Size / 2f - Math.Abs(x - Size / 2f), Size / 2f - Math.Abs(y - Size / 2f));
        var inside = dx > 0f && dy > 0f ? Radius - (float)Math.Sqrt(dx * dx + dy * dy) : straight;

        var filled = Math.Clamp(inside + 0.5f, 0f, 1f);
        return shape switch
        {
            Shape.Edge => filled * Math.Clamp(2f - inside, 0f, 1f),
            Shape.Fading => filled * (1f - 0.85f * Math.Clamp((x - Border) / (Size - 2f * Border), 0f, 1f)),
            _ => filled,
        };
    }
}
