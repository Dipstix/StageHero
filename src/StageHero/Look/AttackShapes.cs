using StageHero.Play;

namespace StageHero.Look;

/// <summary>A simple picture of our own for each attack, so that it can be told apart at a glance. They are drawn on 64 by 64 points, counted from the bottom.</summary>
public static class AttackShapes
{
    public const int Size = 64;

    private static readonly (float X, float Y)[] Bolt = { (38, 61), (13, 28), (29, 28), (24, 3), (51, 38), (34, 38) };

    /// <summary>How solid the picture is at a point, from 0 to 1.</summary>
    public static float At(Attack attack, float x, float y) => Math.Clamp(attack switch
    {
        Attack.AmpOverload => Inside(Bolt, x, y),
        Attack.DoubleNotes => Math.Max(Math.Min(Ring(x, y, 22, 41, 17, 6), -Disc(x, y, 41, 23, 21)), Disc(x, y, 41, 23, 18)), // one note behind the other
        Attack.LeftyFlip => Math.Max(Arrow(x, y, 45, pointsRight: true), Arrow(x, y, 19, pointsRight: false)),
        Attack.BrokenString => Strings(x, y),
        Attack.WhammyBar => Math.Max(Block(x, y, 5, 33, 6, 19), Math.Max(Math.Max(Line(x, y, 19, 17, 24, 36, 4), Line(x, y, 24, 36, 48, 47, 4)), Disc(x, y, 51, 49, 8))), // the bridge with its arm
        Attack.DifficultyUp => Math.Max(Math.Max(Block(x, y, 6, 20, 5, 20), Block(x, y, 25, 39, 5, 38)), Block(x, y, 44, 58, 5, 58)), // steps that get higher
        _ => Skull(x, y),
    } + 0.5f, 0f, 1f);

    // Each of these says how far a point is inside the shape. It is negative outside.
    private static float Disc(float x, float y, float middleX, float middleY, float radius) => radius - Length(x - middleX, y - middleY);

    private static float Ring(float x, float y, float middleX, float middleY, float radius, float thickness) => thickness / 2f - Math.Abs(Length(x - middleX, y - middleY) - radius + thickness / 2f);

    private static float Line(float x, float y, float fromX, float fromY, float toX, float toY, float halfThickness)
    {
        var (dx, dy) = (toX - fromX, toY - fromY);
        var part = Math.Clamp(((x - fromX) * dx + (y - fromY) * dy) / (dx * dx + dy * dy), 0f, 1f);
        return halfThickness - Length(x - fromX - part * dx, y - fromY - part * dy);
    }

    private static float Arrow(float x, float y, float middleY, bool pointsRight)
    {
        if (!pointsRight) x = Size - x;
        var shaft = Math.Min(4f - Math.Abs(y - middleY), Math.Min(x - 5f, 44f - x));
        var head = Math.Min(x - 40f, (60f - x) * 0.6f - Math.Abs(y - middleY) * 0.8f);
        return Math.Max(shaft, head);
    }

    private static float Block(float x, float y, float left, float right, float bottom, float top) => Math.Min(Math.Min(x - left, right - x), Math.Min(y - bottom, top - y));

    /// <summary>The one in the middle has snapped, and its ends curl up.</summary>
    private static float Strings(float x, float y)
    {
        var whole = Math.Max(Line(x, y, 9, 6, 9, 58, 2.5f), Line(x, y, 55, 6, 55, 58, 2.5f));
        var lower = Math.Max(Line(x, y, 27, 6, 27, 20, 3.5f), Math.Min(Ring(x, y, 34, 20, 10.5f, 7), y - 20f));
        var upper = Math.Max(Line(x, y, 37, 58, 37, 44, 3.5f), Math.Min(Ring(x, y, 30, 44, 10.5f, 7), 44f - y));
        return Math.Max(whole, Math.Max(lower, upper));
    }

    private static float Skull(float x, float y)
    {
        var side = Math.Abs(x - 32f);
        var head = Disc(x, y, 32, 38, 23);
        var jaw = Math.Min(13f - side, Math.Min(y - 5f, 26f - y));
        var holes = Math.Max(6f - Length(side - 9f, y - 36f), Math.Max(Math.Min(3f - side, 3.5f - Math.Abs(y - 25f)), Math.Min(1.5f - Math.Abs(side - 4.5f), 14f - y)));
        return Math.Min(Math.Max(head, jaw), -holes);
    }

    private static float Inside((float X, float Y)[] corners, float x, float y)
    {
        var (isInside, nearest) = (false, float.MaxValue);
        for (var i = 0; i < corners.Length; i++)
        {
            var (a, b) = (corners[i], corners[(i + 1) % corners.Length]);
            if (a.Y > y != b.Y > y && x < (b.X - a.X) * (y - a.Y) / (b.Y - a.Y) + a.X) isInside = !isInside;
            nearest = Math.Min(nearest, -Line(x, y, a.X, a.Y, b.X, b.Y, 0f));
        }

        return isInside ? nearest : -nearest;
    }

    private static float Length(float x, float y) => MathF.Sqrt(x * x + y * y);
}
