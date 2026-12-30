using StageHero.Audio;
using StageHero.Play;
using StageHero.Shop;
using UnityEngine;

namespace StageHero;

/// <summary>
/// The pages that come between the last scene of the story and the news on the page of a career: the trophy of a boss, and the player's
/// tour in numbers at the end. They lie on top of that page. If one fails, there are none until the game is restarted, and the
/// player goes on as if they had seen it.
/// </summary>
internal sealed class MomentPages
{
    private const double SecondTapSeconds = 0.5;

    private readonly GreenGuard _green;
    private readonly bool _pulses;
    private readonly TrophyView _trophyView = new();
    private readonly EndingView _endingView = new();
    private Action<bool>? _afterwards;
    private double _redUntil = double.NegativeInfinity;
    private bool _hasFailed;

    /// <param name="green">The one of the page underneath.</param>
    /// <param name="pulses">False for a light that does not flicker when it comes on.</param>
    public MomentPages(GreenGuard green, bool pulses) => (_green, _pulses) = (green, pulses);

    /// <summary>What plays the sounds, or null.</summary>
    public Action<MomentEffect>? Play { get; set; }

    /// <summary>The page that is on, or null.</summary>
    public PageRun? Run { get; private set; }

    public bool IsOn => Run is not null;

    /// <summary>What has to be in the light, or null.</summary>
    public LookScene? Scene => Run is TrophyPage page ? new LookScene(page.Best.Id, null, null, null) : null;

    /// <summary>Shows a page.</summary>
    /// <param name="make">Makes it, or gives null if there is none.</param>
    /// <param name="afterwards">What to do after it, or at once if there is none. It is told whether the player pressed green.</param>
    public void Show(Func<PageRun?> make, double now, Action<bool> afterwards)
    {
        if (IsOn) return; // the page was only away for a moment
        PageRun? run = null;
        Try(() => run = make());
        if (run is null)
        {
            afterwards(false);
            return;
        }

        (Run, _afterwards) = (run, afterwards);
        _green.Raise(now);
    }

    /// <summary>A button is pressed while a page is on. Neither of them counts until it has been left alone for a moment.</summary>
    /// <returns>Whether it did something.</returns>
    public bool Press(MenuButton button, MenuPhase phase, double now)
    {
        if (Run is not { } run || phase != MenuPhase.Press || button is not (MenuButton.Green or MenuButton.Red) || !_green.Allows(now)) return false;
        var press = run.Press(button, phase, now);
        _green.Raise(now); // a second tap must not do the next thing too
        if (press == PagePress.Red) _redUntil = now + SecondTapSeconds;
        if (press is PagePress.Green or PagePress.Red) End(press == PagePress.Green);
        return press != PagePress.Nothing;
    }

    /// <summary>Red has just ended a page and is pressed once more. The page underneath must not close because of that.</summary>
    public bool IsSecondTap(MenuButton button, MenuPhase phase, double now) => !IsOn && button == MenuButton.Red && phase == MenuPhase.Press && now < _redUntil;

    /// <summary>Call this every frame.</summary>
    /// <param name="pageIsOpen">The page of the career is, on which this lies.</param>
    /// <param name="picture">What is in the light, or null as long as there is nothing.</param>
    /// <param name="isPainted">It does not turn, because the real guitar cannot be shown.</param>
    public void Update(bool pageIsOpen, Texture? picture, bool isPainted, double now)
    {
        if (!pageIsOpen || Run is not TrophyPage) _trophyView.Hide();
        if (!pageIsOpen || Run is not EndingPage) _endingView.Hide();
        if (!pageIsOpen || Run is not { } run) return;
        var isShown = Try(() =>
        {
            var buttonsWork = !_green.IsUp(now);
            if (run is TrophyPage trophy) _trophyView.Show(trophy, picture, isPainted, buttonsWork, _pulses, now);
            else if (run is EndingPage ending) _endingView.Show(ending, buttonsWork, now);
            foreach (var sound in run.Sounds(now)) Play?.Invoke(sound);
        });
        if (isShown) return;
        _trophyView.Hide();
        _endingView.Hide();
        End(false);
    }

    /// <summary>The player closes everything, or the page did not come back. What they have not seen to its end can come again.</summary>
    public void Forget()
    {
        (Run, _afterwards) = (null, null);
        _trophyView.Hide();
        _endingView.Hide();
    }

    private void End(bool withGreen)
    {
        var afterwards = _afterwards;
        (Run, _afterwards) = (null, null); // first, because what comes next may be another page
        afterwards?.Invoke(withGreen);
    }

    /// <returns>False if it failed, now or before.</returns>
    private bool Try(Action action)
    {
        if (_hasFailed) return false;
        try
        {
            action();
            return true;
        }
        catch (Exception error)
        {
            _hasFailed = true;
            Plugin.Logger.LogError($"The pages about trophies and the end of a career are off until the game is restarted. What the player has won is theirs. {error}");
            return false;
        }
    }
}
