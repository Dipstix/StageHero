namespace StageHero.Play;

/// <summary>When someone in the band has to begin another move, because theirs is about to start again.</summary>
public static class MoveEnd
{
    /// <summary>For how long one move becomes the next.</summary>
    public const float BlendSeconds = 0.6f;

    private const float SpareSeconds = 0.1f; // a few frames, so that the last move is out of sight when it starts again

    /// <param name="played">In lengths of the move, since it began. It goes on counting when the move starts again.</param>
    /// <param name="length">In seconds, at the speed of now.</param>
    public static bool IsNear(float played, float length)
    {
        if (!(length > 3f * BlendSeconds)) return false; // so short that it is made to go round
        return (1f - (played - MathF.Floor(played))) * length <= BlendSeconds + SpareSeconds;
    }
}
