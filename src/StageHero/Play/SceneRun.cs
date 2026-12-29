using StageHero.Careers;

namespace StageHero.Play;

/// <summary>Shows scenes of the story one after another. In each of them the lines come one by one, at the pace of someone who reads them.</summary>
public sealed class SceneRun
{
    private const double FirstLineAt = 0.9;
    private const double SecondsPerLine = 1.0;
    private const double SecondsPerLetter = 0.028;
    private const double FansAfter = 0.6;
    private const double FansSeconds = 2.4;
    private const double FadeSeconds = 0.35;
    private const double BandBefore = 0.6;
    private const double SignalSeconds = 1.2;
    private const double Pause = 0.4;

    private readonly IReadOnlyList<ScenePage> _pages;
    private int _at;
    private double _since;
    private bool _isHurried;

    /// <param name="pages">At least one.</param>
    public SceneRun(IReadOnlyList<ScenePage> pages, double now)
    {
        _pages = pages;
        _since = now;
    }

    public ScenePage Page => _pages[_at];

    public bool IsOver { get; private set; }

    public double Age(double now) => now - _since;

    /// <summary>Everything is there, so green goes on. Before that it makes the rest come at once.</summary>
    public bool IsAllThere(double now) => _isHurried || Age(now) >= LineAt(Page.Scene.Lines.Count) + FadeSeconds + Pause;

    /// <summary>How visible a line is, from 0 to 1. The one after the last line is what comes next in the career.</summary>
    public float Line(int index, double now) => Since(LineAt(index), FadeSeconds, now);

    /// <summary>
    /// How the band is doing. It stays as it was one scene earlier until the last line has been read, because it would give away
    /// what the lines are about to tell. The opening has no earlier scene, and nothing to give away.
    /// </summary>
    public BandLife Band(double now) => IsBandNew(now) ? Page.Scene.Band : Page.Before ?? Page.Scene.Band;

    /// <summary>How visible that is, from 0 to 1.</summary>
    public float BandStrength(double now) => Page.Before is not null && IsBandNew(now) ? Since(BandAt, FadeSeconds, now) : 1f;

    /// <summary>How strong the signal in the amp is, from 0 to 1. It changes with the band.</summary>
    public float Signal(double now)
    {
        var (before, after) = (Page.Before?.Strength ?? Page.Scene.Band.Strength, Page.Scene.Band.Strength);
        return before + (after - before) * Since(BandAt, SignalSeconds, now);
    }

    /// <summary>They count up from how many there were.</summary>
    public long Fans(double now)
    {
        var (before, after) = (Page.Before?.Fans ?? 0, Page.Scene.Band.Fans);
        var part = Since(FansAfter, FansSeconds, now);
        return part >= 1f ? after : before + (long)((after - before) * Math.Pow(part, 3));
    }

    public void GoOn(double now)
    {
        if (!IsAllThere(now)) _isHurried = true;
        else if (_at == _pages.Count - 1) IsOver = true;
        else
        {
            _at++;
            _since = now;
            _isHurried = false;
        }
    }

    /// <summary>Just before who comes next.</summary>
    private double BandAt => LineAt(Page.Scene.Lines.Count) - BandBefore;

    private bool IsBandNew(double now) => _isHurried || Age(now) >= BandAt;

    /// <summary>How far something is that begins at a moment of the scene and takes this long, from 0 to 1.</summary>
    private float Since(double moment, double seconds, double now) => _isHurried ? 1f : (float)Math.Clamp((Age(now) - moment) / seconds, 0, 1);

    private double LineAt(int index) => FirstLineAt + Page.Scene.Lines.Take(index).Sum(line => SecondsPerLine + line.Length * SecondsPerLetter);
}
