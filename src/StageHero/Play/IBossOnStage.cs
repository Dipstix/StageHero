namespace StageHero.Play;

/// <summary>The boss of a song as someone in the band. This is only for the eye, so a song is the same without it.</summary>
internal interface IBossOnStage
{
    /// <summary>A song is about to be set up with this figure as its boss, or without one if it is null.</summary>
    void Want(string? figure);

    /// <summary>The boss has something to do, and the camera looks at them.</summary>
    /// <param name="now">In seconds, on a clock that stands still during a pause.</param>
    void Act(BossAct act, double now);

    /// <summary>Something hits them, which shakes the picture for a moment.</summary>
    void Jolt(double at);

    /// <summary>They stop what they do and play on.</summary>
    void Rest();

    /// <summary>Call this every frame of a song that is not paused.</summary>
    void Update(double now);

    /// <summary>Call this instead while the results are open.</summary>
    void UpdateInResults(double now);
}
