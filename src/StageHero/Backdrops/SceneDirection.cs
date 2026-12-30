using StageHero.Audio;
using StageHero.Play;

namespace StageHero.Backdrops;

/// <summary>What the camera does until the next shot, or for as long as the player stays.</summary>
/// <param name="Moment">When it begins: 0 is the title, 1 the first line, and after the last line come the band and who waits next.</param>
public sealed record Shot(int Moment, View From, View To);

/// <param name="Moment">As in <see cref="Shot"/>.</param>
/// <param name="Sentence">Which sentence of the line it belongs to. 0 is the first.</param>
/// <param name="After">How many seconds later.</param>
/// <param name="Volume">1 is as loud as it was made.</param>
/// <param name="Pitch">1 is as high as it was made.</param>
public sealed record SoundCue(int Moment, int Sentence, double After, StoryEffect Sound, float Volume = 1f, float Pitch = 1f);

/// <summary>From this moment on it sounds like another place, or like nothing at all.</summary>
/// <param name="Place">Null for silence, also without music.</param>
public sealed record PlaceChange(int Moment, int Sentence, double After, StoryEffect? Place);

/// <summary>How a scene is staged: its painting, where the camera goes, and what there is to hear.</summary>
/// <param name="Place">What the place sounds like all the time.</param>
/// <param name="Change">Null if it stays like that.</param>
public sealed record SceneDirection(Painting Painting, IReadOnlyList<Shot> Shots, StoryEffect Place, IReadOnlyList<SoundCue> Sounds, PlaceChange? Change = null)
{
    private const double LastShotSeconds = 14;

    /// <summary>There is no music before this moment.</summary>
    public int MusicFrom { get; init; }

    /// <summary>Where the camera should look now.</summary>
    public View LookAt(SceneRun run, double now)
    {
        var age = run.Age(now);
        var at = Shots.Count - 1;
        while (at > 0 && run.StartOf(Shots[at].Moment) > age) at--;
        var from = run.StartOf(Shots[at].Moment);
        var to = at < Shots.Count - 1 ? run.StartOf(Shots[at + 1].Moment) : run.StartOf(run.NextMoment) + LastShotSeconds;
        return View.Between(Shots[at].From, Shots[at].To, to > from ? Math.Clamp((age - from) / (to - from), 0, 1) : 1).Inside();
    }

    /// <summary>All places that can be heard in it.</summary>
    public IEnumerable<StoryEffect> Places => Change?.Place is { } other ? new[] { Place, other } : new[] { Place };

    /// <summary>What it sounds like now, or null for silence. If the player hurries, it is as at the end.</summary>
    public StoryEffect? PlaceAt(SceneRun run, double now) => HasChanged(run, now) ? Change!.Place : Place;

    public bool HasMusic(SceneRun run, double now) => run.Age(now) >= run.StartOf(MusicFrom) && PlaceAt(run, now) is not null;

    private bool HasChanged(SceneRun run, double now)
    {
        if (Change is null) return false;
        var at = run.PlannedStartOf(Change.Moment, Change.Sentence) + Change.After;
        return run.Age(now) >= at || run.HasHurriedPast(at);
    }
}
