namespace StageHero.Backdrops;

/// <summary>What part of a painting the screen shows.</summary>
/// <param name="X">The middle, from 0 on the left to 1 on the right.</param>
/// <param name="Y">The same from the top down.</param>
/// <param name="Size">How much of the width: 1 is all of it, and a smaller number is closer.</param>
public readonly record struct View(double X, double Y, double Size)
{
    /// <summary>All of the painting, with a little room for the camera to move.</summary>
    public static readonly View Whole = new(0.5, 0.5, 0.96);

    /// <summary>The nearest view that does not look past the edge of the painting.</summary>
    public View Inside()
    {
        var size = Math.Clamp(Size, 0.3, 1);
        var room = (1 - size) / 2;
        return new View(Math.Clamp(X, 0.5 - room, 0.5 + room), Math.Clamp(Y, 0.5 - room, 0.5 + room), size);
    }

    public static View Between(View from, View to, double part) =>
        new(from.X + (to.X - from.X) * part, from.Y + (to.Y - from.Y) * part, from.Size + (to.Size - from.Size) * part);

    /// <summary>
    /// What the screen shows of all that is at one distance. When the camera moves, near things move more than far ones. The
    /// middle of the depth moves as this view says. No distance ever shows more than the painting has if the view is <see cref="Inside"/>.
    /// </summary>
    /// <param name="depth">From 0, the farthest, to 1, the nearest.</param>
    /// <param name="parallax">How much more or less that is, in all.</param>
    /// <param name="aspect">Width of the screen divided by its height. Of a painting that does not fit, the sides or the top and bottom are left out.</param>
    /// <returns>The middle, counted from the lower left corner, and the size.</returns>
    public (float X, float Y, float Width, float Height) At(double depth, double parallax, double aspect)
    {
        var moves = 1 + parallax * (depth - 0.5);
        var size = 1 - (1 - Size) * moves;
        var (width, height) = aspect >= Painting.Aspect ? (1d, Painting.Aspect / aspect) : (aspect / Painting.Aspect, 1d);
        return ((float)(0.5 + (X - 0.5) * moves), (float)(0.5 - (Y - 0.5) * moves), (float)(size * width), (float)(size * height));
    }
}

/// <summary>Moves the view like a heavy camera: it starts and stops softly, never goes too far, and takes the same time at any frame rate.</summary>
public sealed class Camera
{
    private const double LongestStep = 0.1; // after a frame that took long it goes on from where it was

    private View _speed;
    private double? _last;

    public View Now { get; private set; }

    /// <param name="goal">Where to look. It may move too.</param>
    /// <param name="seconds">About how long it takes to get there.</param>
    public View Follow(View goal, double seconds, double now)
    {
        if (_last is not { } last)
        {
            (Now, _last) = (goal, now);
            return Now;
        }

        _last = now;
        var step = Math.Clamp(now - last, 0, LongestStep);
        var pull = 4 / Math.Max(seconds, 0.01);
        var left = Math.Exp(-pull * step);
        var (x, speedX) = Move(Now.X, goal.X, _speed.X);
        var (y, speedY) = Move(Now.Y, goal.Y, _speed.Y);
        var (size, speedSize) = Move(Now.Size, goal.Size, _speed.Size);
        (Now, _speed) = (new View(x, y, size), new View(speedX, speedY, speedSize));
        return Now;

        (double At, double Speed) Move(double at, double to, double speed)
        {
            var away = at - to;
            var push = (speed + pull * away) * step;
            return (to + (away + push) * left, (speed - pull * push) * left);
        }
    }
}
