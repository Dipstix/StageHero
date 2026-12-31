using StageHero.Backdrops;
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
    private const double CameraSeconds = 2.6; // from one shot to the next, softly

    private readonly GreenGuard _green;
    private readonly StoryTeller _teller;
    private readonly SceneView _view = new();
    private Func<ScenePage, Songs.Song?>? _music;
    private ScenePage? _page;
    private bool _hasFailed;

    /// <param name="green">The one of the campaign page.</param>
    /// <param name="tellsByItself">The player wants to see new scenes when it is time for them.</param>
    public StoryPanel(GreenGuard green, bool tellsByItself)
    {
        _green = green;
        _teller = new StoryTeller(green, tellsByItself);
    }

    /// <summary>The player wants to see new scenes when it is time for them.</summary>
    public bool TellsByItself { set => _teller.TellsByItself = value; }

    /// <summary>It is off until the game is restarted.</summary>
    public bool HasFailed => _hasFailed;

    /// <summary>A scene has the screen and the buttons.</summary>
    public bool IsOn => _teller.Run is not null;

    /// <summary>The scene that is on, or null.</summary>
    public SceneRun? Run => _teller.Run;

    /// <summary>How that is staged, or null for a plain one.</summary>
    public SceneDirection? Direction { get; private set; }

    /// <summary>The song that fits it, or null.</summary>
    public Songs.Song? Song { get; private set; }

    /// <summary>The scene has music now.</summary>
    public bool HasMusic(double now) => Run is { } run && Direction?.HasMusic(run, now) is not false;

    /// <summary>Shows the scene that the player has come to in this career, if they have not seen it yet.</summary>
    /// <param name="afterwards">What to do after it, or at once if there is none.</param>
    /// <param name="selected">Where the list of songs is.</param>
    /// <param name="chosen">What comes afterwards is this song.</param>
    public void Tell(CareerBook book, Level level, double now, Action afterwards, Slot? selected, Songs.Song? chosen = null)
    {
        ScenePage? scene = null;
        Try(() => scene = book.DueScene(level));
        if (!IsOn) _music = page => StoryMusic.For(book[level], page, chosen, book.Opened, selected);
        _teller.Tell(scene, now, () => Try(() => book.SceneTold(level)), afterwards, chosen is not null);
        Stage();
    }

    /// <summary>Shows what led to this stage once more.</summary>
    /// <param name="afterwards">What to do after it, or null.</param>
    /// <returns>False if there is nothing to show.</returns>
    public bool TellAgain(Career career, Slot selected, double now, Action? afterwards = null)
    {
        var isOn = false;
        if (!IsOn) _music = page => StoryMusic.For(career, page, null, null, selected);
        Try(() => isOn = _teller.TellAgain(career.ScenesOf(career.Stages[selected.Stage - 1]), now, afterwards));
        Stage();
        return isOn;
    }

    /// <summary>What belongs to the scene that is on now.</summary>
    private void Stage()
    {
        if (ReferenceEquals(Run?.Page, _page)) return;
        _page = Run?.Page;
        (Direction, Song) = (null, null);
        if (_page is { } page) Try(() => (Direction, Song) = (SceneDirections.Of(page.Scene), _music?.Invoke(page)));
    }

    /// <returns>Whether the button did something.</returns>
    public bool Press(MenuButton button, MenuPhase phase, double now)
    {
        var did = _teller.Press(button, phase, now);
        Stage();
        return did;
    }

    /// <summary>This press was still meant for the scene that has just ended.</summary>
    public bool IsSecondTap(MenuButton button, MenuPhase phase, double now) => _teller.IsSecondTap(button, phase, now);

    /// <summary>The player closes the page.</summary>
    public void Close()
    {
        _teller.Close();
        Stage();
    }

    /// <summary>The page went away and did not come back.</summary>
    public void Forget()
    {
        _teller.Forget();
        _view.Hide();
        Stage();
    }

    /// <summary>How its painting is to be shown now.</summary>
    public Staging Staging(double now)
    {
        if (Run is not { } run || Direction is not { } direction) return default;
        var (words, title) = SceneView.Shades(run, now);
        return new Staging(direction.LookAt(run, now), CameraSeconds, run.Signal(now), words, title);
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
            Stage();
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
