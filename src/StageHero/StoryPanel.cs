using StageHero.Careers;
using StageHero.Play;
using StageHero.Songs;

namespace StageHero;

/// <summary>
/// Tells the story of a campaign between its stages, on top of the campaign page. Without it everything can still be played,
/// so if it fails it is off until the game is restarted, and the page goes on as if there were no story.
/// </summary>
internal sealed class StoryPanel
{
    private readonly GreenGuard _green;
    private readonly SceneView _view = new();
    private bool _isOff;
    private SceneRun? _run;
    private Action? _seen;
    private Action? _afterwards;

    /// <param name="green">The one of the campaign page. A tap that was meant for one of the two must not count in the other.</param>
    /// <param name="isOn">The player wants the story.</param>
    public StoryPanel(GreenGuard green, bool isOn)
    {
        _green = green;
        _isOff = !isOn;
    }

    /// <summary>A scene has the screen and the buttons.</summary>
    public bool IsOn => _run is not null;

    /// <summary>Shows the scene that the player has come to in this career, if they have not seen it yet.</summary>
    /// <param name="afterwards">What to do after it, or at once if there is none.</param>
    public void Tell(CareerBook book, Level level, double now, Action afterwards)
    {
        if (IsOn) return; // the page was only away for a moment
        ScenePage? due = null;
        if (!_isOff) Try(() => due = book[level].DueScene);
        if (due is null) afterwards();
        else Start(new[] { due }, now, () => book.SceneTold(level), afterwards);
    }

    /// <summary>Shows what led to this stage once more.</summary>
    /// <returns>False if there is nothing to show.</returns>
    public bool TellAgain(Career career, int stage, double now)
    {
        if (_isOff || IsOn || career.ScenesOf(career.Stages[stage - 1]) is not { Count: > 0 } scenes) return false;
        Start(scenes, now, null, null);
        return true;
    }

    /// <returns>Whether the button did something.</returns>
    public bool Press(MenuButton button, MenuPhase phase, double now)
    {
        if (_run is not { } run || phase != MenuPhase.Press) return false;
        if (button == MenuButton.Red) run.Skip();
        else if (button == MenuButton.Green && _green.Allows(now)) run.GoOn(now);
        else return false;

        if (run.IsOver) End(now);
        return true;
    }

    /// <summary>The player closes the page. They have seen the scene, but do not go on to what it was in front of.</summary>
    public void Close()
    {
        if (!IsOn) return;
        Forget();
        if (_seen is not null) Try(_seen);
    }

    /// <summary>The game took the page away and it did not come back, so the scene can come again.</summary>
    public void Forget()
    {
        _run = null;
        _view.Hide();
    }

    /// <summary>Call this every frame.</summary>
    /// <param name="pageIsOpen">The campaign page is, on which this lies.</param>
    public void Update(bool pageIsOpen, double now)
    {
        if (_run is not { } run || !pageIsOpen) _view.Hide();
        else if (!Try(() => _view.Show(run, greenWorks: !_green.IsUp(now), now))) End(now);
    }

    private void Start(IReadOnlyList<ScenePage> scenes, double now, Action? seen, Action? afterwards)
    {
        _run = new SceneRun(scenes, now);
        _seen = seen;
        _afterwards = afterwards;
        _green.Raise(now);
    }

    private void End(double now)
    {
        Close();
        _green.Raise(now); // a second tap must not start a song
        _afterwards?.Invoke();
    }

    private bool Try(Action action)
    {
        try
        {
            action();
            return true;
        }
        catch (Exception error)
        {
            _isOff = true;
            Plugin.Logger.LogError($"The story is off until the game is restarted. The careers can still be played. {error}");
            return false;
        }
    }
}
