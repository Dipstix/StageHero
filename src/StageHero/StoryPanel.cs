using StageHero.Careers;
using StageHero.Play;
using StageHero.Songs;

namespace StageHero;

/// <summary>
/// Tells the story of a campaign between its stages, on top of the campaign page. <see cref="StoryTeller"/> has the rules and
/// <see cref="SceneView"/> draws it. Everything can be played without it, so if it fails it is off until the game is restarted,
/// and the page goes on as if there were no story.
/// </summary>
internal sealed class StoryPanel
{
    private readonly GreenGuard _green;
    private readonly StoryTeller _teller;
    private readonly SceneView _view = new();
    private bool _hasFailed;

    /// <param name="green">The one of the campaign page.</param>
    /// <param name="tellsByItself">The player wants to see new scenes when it is time for them.</param>
    public StoryPanel(GreenGuard green, bool tellsByItself)
    {
        _green = green;
        _teller = new StoryTeller(green, tellsByItself);
    }

    /// <summary>It is off until the game is restarted.</summary>
    public bool HasFailed => _hasFailed;

    /// <summary>A scene has the screen and the buttons.</summary>
    public bool IsOn => _teller.Run is not null;

    /// <summary>Shows the scene that the player has come to in this career, if they have not seen it yet.</summary>
    /// <param name="afterwards">What to do after it, or at once if there is none.</param>
    /// <param name="isBeforeSong">That is to start a song.</param>
    public void Tell(CareerBook book, Level level, double now, Action afterwards, bool isBeforeSong = false)
    {
        ScenePage? scene = null;
        Try(() => scene = book.DueScene(level));
        _teller.Tell(scene, now, () => Try(() => book.SceneTold(level)), afterwards, isBeforeSong);
    }

    /// <summary>Shows what led to this stage once more.</summary>
    /// <returns>False if there is nothing to show.</returns>
    public bool TellAgain(Career career, int stage, double now)
    {
        var isOn = false;
        Try(() => isOn = _teller.TellAgain(career.ScenesOf(career.Stages[stage - 1]), now));
        return isOn;
    }

    /// <returns>Whether the button did something.</returns>
    public bool Press(MenuButton button, MenuPhase phase, double now) => _teller.Press(button, phase, now);

    /// <summary>This press was still meant for the scene that has just ended.</summary>
    public bool IsSecondTap(MenuButton button, MenuPhase phase, double now) => _teller.IsSecondTap(button, phase, now);

    /// <summary>The player closes the page.</summary>
    public void Close() => _teller.Close();

    /// <summary>The page went away and did not come back.</summary>
    public void Forget()
    {
        _teller.Forget();
        _view.Hide();
    }

    /// <summary>Call this every frame.</summary>
    /// <param name="pageIsOpen">The campaign page is, on which this lies.</param>
    public void Update(bool pageIsOpen, double now)
    {
        if (_teller.Run is not { } run || !pageIsOpen) _view.Hide();
        else if (!Try(() => _view.Show(run, _teller.IsBeforeSong, buttonsWork: !_green.IsUp(now), now)))
        {
            _view.Hide();
            _teller.Fail();
        }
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
            Plugin.Logger.LogError($"The story is off until the game is restarted. The careers can still be played. {error}");
            return false;
        }
    }
}
