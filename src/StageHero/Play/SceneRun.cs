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
    public bool IsAllThere(double now) => _isHurried || Age(now) >= LineAt(Page.Scene.Lines.Count);

    /// <summary>How visible a line is, from 0 to 1. The one after the last line is what comes next in the career.</summary>
    public float Line(int index, double now) => _isHurried ? 1f : (float)Math.Clamp((Age(now) - LineAt(index)) / FadeSeconds, 0, 1);

    /// <summary>They count up from how many there were.</summary>
    public long Fans(double now)
    {
        var (before, after) = (Page.Before?.Fans ?? 0, Page.Scene.Band.Fans);
        var part = _isHurried ? 1 : Math.Clamp((Age(now) - FansAfter) / FansSeconds, 0, 1);
        return before + (long)((after - before) * Math.Pow(part, 3));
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

    public void Skip() => IsOver = true;

    private double LineAt(int index) => FirstLineAt + Page.Scene.Lines.Take(index).Sum(line => SecondsPerLine + line.Length * SecondsPerLetter);
}
