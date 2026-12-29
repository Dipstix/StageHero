namespace StageHero.Characters;

/// <summary>How much room someone takes in the window on the character page, in metres from the middle of their feet, and how much of the world it shows for that.</summary>
public readonly record struct PreviewFrame(float Left, float Right, float Top)
{
    /// <summary>Small people look small, and nothing that sticks out far makes the others tiny.</summary>
    private const float Least = 1.95f, Most = 2.9f;

    /// <summary>The empty edge around someone, as a part of the window.</summary>
    private const float Edge = 0.05f;

    /// <summary>What is in the middle of the window from left to right.</summary>
    public float Middle => (Left + Right) / 2f;

    /// <summary>How high the window is in the world.</summary>
    /// <param name="shape">The width of the window for its height.</param>
    public float Height(float shape) => Math.Clamp(Math.Max(Top, (Right - Left) / shape) / (1f - 2f * Edge), Least, Most);

    /// <summary>What is in the middle of the window from top to bottom. The feet are always on the same line.</summary>
    public float MiddleHeight(float shape) => Height(shape) * (0.5f - Edge);

    /// <summary>Room for both, so that the picture does not go in and out while they move.</summary>
    public PreviewFrame With(PreviewFrame other) => new(Math.Min(Left, other.Left), Math.Max(Right, other.Right), Math.Max(Top, other.Top));
}
