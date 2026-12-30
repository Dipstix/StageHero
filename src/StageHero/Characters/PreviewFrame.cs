using System.Numerics;

namespace StageHero.Characters;

/// <summary>From where the camera of the window on the character page looks.</summary>
/// <param name="Turn">How far whoever it looks at is turned away from it, in degrees. Over 0 the neck of the guitar comes towards it.</param>
/// <param name="Middle">How far the camera has moved aside, in metres.</param>
/// <param name="Height">How much of the world the window shows from top to bottom, in metres.</param>
public readonly record struct PreviewLens(float Turn, float Middle, float Height)
{
    /// <summary>How much the camera sees from top to bottom, in degrees. It is narrow, so that nothing looks bent.</summary>
    public const float Angle = 18f;

    /// <summary>How far it looks down, in degrees, so that there is a floor to see.</summary>
    public const float Tilt = 6f;

    /// <summary>Where the feet are, as a part of the window from below.</summary>
    public const float Floor = 0.07f;

    /// <summary>What is in the middle of the window from top to bottom. The feet are always on the same line.</summary>
    public float MiddleHeight => Height * (0.5f - Floor);

    /// <summary>How far away the camera is.</summary>
    public float Distance => Height / 2f / MathF.Tan(Angle / 2f * Radians);

    private const float Radians = MathF.PI / 180f;

    /// <summary>To the axes of the camera, which looks from +Z at the middle of the window.</summary>
    /// <param name="place">From the axes of some points to those of the feet, with the face to +Z.</param>
    public Matrix4x4 From(Matrix4x4 place) => place * Matrix4x4.CreateRotationY(Turn * Radians) * Matrix4x4.CreateTranslation(-Middle, -MiddleHeight, 0f) * Matrix4x4.CreateRotationX(Tilt * Radians);
}

/// <summary>How much room someone takes, in metres in front of the camera. What is nearer than the middle of their feet looks bigger, so it takes more.</summary>
/// <param name="Left">Seen by themselves, so it is on the right of the picture.</param>
/// <param name="Top">From the feet.</param>
public readonly record struct PreviewFrame(float Left, float Right, float Top)
{
    /// <summary>For those who take no room yet.</summary>
    public static readonly PreviewFrame Nothing = new(float.MaxValue, float.MinValue, 0f);

    /// <param name="place">From the axes of the points to those of the feet.</param>
    public static PreviewFrame Of(ReadOnlySpan<Vector3> points, Matrix4x4 place, PreviewLens lens)
    {
        var (all, toCamera, distance) = (Nothing, lens.From(place), lens.Distance);
        foreach (var point in points)
        {
            var at = Vector3.Transform(point, toCamera);
            var looks = distance / (distance - at.Z);
            var aside = lens.Middle + at.X * looks;
            all = all.With(new PreviewFrame(aside, aside, lens.MiddleHeight + at.Y * looks));
        }

        return all;
    }

    public float Width => Math.Max(0f, Right - Left);

    /// <summary>Room for both.</summary>
    public PreviewFrame With(PreviewFrame other) => new(Math.Min(Left, other.Left), Math.Max(Right, other.Right), Math.Max(Top, other.Top));
}
