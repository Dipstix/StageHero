using System.Numerics;

namespace StageHero.Characters;

/// <summary>How much room someone takes in the window on the character page, in metres from the middle of their feet, and how much of the world it shows for that.</summary>
public readonly record struct PreviewFrame(float Left, float Right, float Top)
{
    /// <summary>How much of the height of the window someone fills if they are all shown as big as they can be.</summary>
    private const float Fill = 0.88f;

    /// <summary>What the window shows of a tall person of the game. Everyone is half-way between that and as big as they can be, so small people still look small.</summary>
    private const float Usual = 1.95f;

    /// <summary>Nothing that sticks out far makes someone tiny.</summary>
    private const float Most = 2.9f;

    /// <summary>The empty edge around someone, as a part of the window.</summary>
    private const float Edge = 0.03f;

    /// <summary>About how far away the camera is, in metres. What is in front of the body looks bigger from there.</summary>
    private const float Distance = 6.5f;

    /// <summary>Where the feet are, as a part of the window from below.</summary>
    private const float Floor = 0.07f;

    /// <summary>The room for all these points while the camera goes around them to both sides. What is far in front or behind moves the most then.</summary>
    /// <param name="place">From the axes of the points to those of the feet, with the camera at +Z.</param>
    /// <param name="sway">How far the camera goes to each side, in degrees.</param>
    public static PreviewFrame Of(ReadOnlySpan<Vector3> points, Matrix4x4 place, float sway)
    {
        var (left, right, top) = (0f, 0f, 0f);
        var aside = MathF.Sin(sway * MathF.PI / 180f);
        foreach (var point in points)
        {
            var at = Vector3.Transform(point, place);
            var (moves, looks) = (Math.Abs(at.Z) * aside, Distance / (Distance - at.Z));
            left = Math.Min(left, (at.X - moves) * looks);
            right = Math.Max(right, (at.X + moves) * looks);
            top = Math.Max(top, at.Y);
        }

        return new PreviewFrame(left, right, top);
    }

    /// <summary>What is in the middle of the window from left to right.</summary>
    public float Middle => (Left + Right) / 2f;

    /// <summary>How high the window is in the world.</summary>
    /// <param name="shape">The width of the window for its height.</param>
    public float Height(float shape)
    {
        var least = Math.Max(Top / (1f - Floor - Edge), (Right - Left) / shape / (1f - 2f * Edge));
        return Math.Min(Most, Math.Max(least, (Top / Fill + Usual) / 2f));
    }

    /// <summary>What is in the middle of the window from top to bottom. The feet are always on the same line.</summary>
    /// <param name="height">How high the window is in the world.</param>
    public static float MiddleHeight(float height) => height * (0.5f - Floor);

    /// <summary>Room for both, so that the picture does not go in and out while they move.</summary>
    public PreviewFrame With(PreviewFrame other) => new(Math.Min(Left, other.Left), Math.Max(Right, other.Right), Math.Max(Top, other.Top));
}
