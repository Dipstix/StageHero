using StageHero.Audio;

namespace StageHero.Play;

/// <summary>One thing that comes on a page, in seconds after the page, and what is heard with it.</summary>
public readonly record struct PageStep(double At, MomentEffect? Sound = null);

public enum PagePress
{
    Nothing,
    ShowedAll,
    Green,
    Red,
}

/// <summary>A page on which things come one after another. Green shows all of them at once, and only then does what the page offers. Red leaves at any time.</summary>
public abstract class PageRun
{
    public const double FadeSeconds = 0.35;

    private readonly IReadOnlyList<PageStep> _steps;
    private readonly double _since;
    private double? _hurriedAt; // in seconds after the page
    private double _heard;

    protected PageRun(IReadOnlyList<PageStep> steps, double now) => (_steps, _since) = (steps, now);

    public double Age(double now) => now - _since;

    /// <summary>Everything is there.</summary>
    public bool IsAllThere(double now) => _hurriedAt is not null || Age(now) >= _steps[^1].At;

    /// <summary>How visible a step is, from 0 to 1.</summary>
    public float Shown(int step, double now, double seconds = FadeSeconds) => (float)Math.Clamp((Age(now) - Math.Min(_steps[step].At, _hurriedAt ?? double.MaxValue)) / seconds, 0, 1);

    /// <summary>What begins to be heard now. Call it every frame. What the player has skipped stays silent.</summary>
    public IEnumerable<MomentEffect> Sounds(double now)
    {
        var (before, age) = (_heard, Age(now));
        _heard = Math.Max(before, age);
        return _steps.Where(step => step.Sound is not null && step.At >= before && step.At < age && !(step.At > _hurriedAt)).Select(step => step.Sound!.Value).ToList();
    }

    public PagePress Press(MenuButton button, MenuPhase phase, double now)
    {
        if (phase != MenuPhase.Press) return PagePress.Nothing;
        if (button == MenuButton.Red) return PagePress.Red;
        if (button != MenuButton.Green) return PagePress.Nothing;
        if (IsAllThere(now)) return PagePress.Green;
        _hurriedAt = Age(now);
        return PagePress.ShowedAll;
    }
}
