using StageHero.Audio;
using StageHero.Careers;
using StageHero.Play;

namespace StageHero.Backdrops;

/// <summary>Says when the sounds of a scene have to begin. Each comes once.</summary>
public sealed class CueTimer
{
    private readonly List<SoundCue> _left = new();
    private ScenePage? _page;

    /// <summary>Call this every frame. A sound that is due is handed out. If the player hurries, nothing begins any more but the last one, which says who waits next.</summary>
    /// <param name="direction">Null for a scene without sounds of its own.</param>
    public void Update(SceneRun run, SceneDirection? direction, double now, Action<SoundCue> play)
    {
        if (!ReferenceEquals(run.Page, _page))
        {
            _page = run.Page;
            _left.Clear();
            _left.AddRange(SceneDirections.Always);
            if (direction is not null) _left.AddRange(direction.Sounds);
        }

        for (var i = _left.Count - 1; i >= 0; i--)
        {
            var cue = _left[i];
            var at = run.PlannedStartOf(cue.Moment, cue.Sentence) + cue.After;
            var isSkipped = run.HasHurriedPast(at);
            if (run.Age(now) < at && !isSkipped) continue;
            _left.RemoveAt(i);
            if (!isSkipped || cue.Sound == StoryEffect.Next) play(cue);
        }
    }

    public void Forget() => _page = null;
}
