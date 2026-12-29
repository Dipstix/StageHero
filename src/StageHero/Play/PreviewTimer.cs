namespace StageHero.Play;

/// <summary>Decides which song the player should hear a part of. A song only counts once the player stays on it, so that scrolling past it does not load anything.</summary>
public sealed class PreviewTimer
{
    /// <summary>In seconds. As long as in the game's own song list.</summary>
    public const double Wait = 0.3;

    private string? _song;
    private double _since;

    /// <summary>Call this every frame. Gives the Id of the song to play, or null for silence.</summary>
    /// <param name="song">The Id of the song that is selected, or null if there is none or if it is still a secret.</param>
    public string? Update(string? song, double now)
    {
        if (song != _song) (_song, _since) = (song, now);
        return now - _since >= Wait ? _song : null;
    }
}
