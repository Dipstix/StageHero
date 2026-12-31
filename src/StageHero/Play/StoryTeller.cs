using StageHero.Careers;

namespace StageHero.Play;

/// <summary>
/// Whether a scene of the story has the screen, what each button does to it, and what comes after it. A scene lies in front of
/// something: the news about the player's last song, or a song that they have just chosen.
/// </summary>
public sealed class StoryTeller
{
    private const double SecondTapSeconds = 0.5;

    private readonly GreenGuard _guard;
    private Telling? _now;
    private double _redUntil = double.NegativeInfinity;

    /// <param name="guard">The one of the page underneath. A tap that was meant for one of the two must not count in the other.</param>
    /// <param name="tellsByItself">New scenes come when it is time for them. Without this the player can still ask for old ones.</param>
    public StoryTeller(GreenGuard guard, bool tellsByItself)
    {
        _guard = guard;
        TellsByItself = tellsByItself;
    }

    /// <summary>New scenes come when it is time for them.</summary>
    public bool TellsByItself { get; set; }

    private sealed record Telling(SceneRun Run, Action? Seen, Action? Afterwards, bool IsBeforeSong);

    /// <summary>The scene that is on, or null.</summary>
    public SceneRun? Run => _now?.Run;

    /// <summary>The player has chosen a song, which starts after the scene.</summary>
    public bool IsBeforeSong => _now is { IsBeforeSong: true };

    /// <summary>Shows a new scene, if there is one.</summary>
    /// <param name="seen">The player has had their chance to read it, so it does not come again.</param>
    /// <param name="afterwards">What it is in front of. This happens at once if there is no scene.</param>
    public void Tell(ScenePage? scene, double now, Action seen, Action afterwards, bool isBeforeSong = false)
    {
        if (_now is not null) return; // the page was only away for a moment
        if (scene is null || !TellsByItself) afterwards();
        else Start(new Telling(new SceneRun(new[] { scene }, now), seen, afterwards, isBeforeSong), now);
    }

    /// <summary>Shows old scenes, because the player asks for them.</summary>
    /// <param name="afterwards">What comes after them, or null.</param>
    /// <returns>False if there are none.</returns>
    public bool TellAgain(IReadOnlyList<ScenePage> scenes, double now, Action? afterwards = null)
    {
        if (_now is not null || scenes.Count == 0) return false;
        Start(new Telling(new SceneRun(scenes, now), null, afterwards, false), now);
        return true;
    }

    /// <summary>
    /// Green shows the rest and then goes on. Red leaves, and then a song that was chosen does not start. Neither counts until it
    /// has been left alone for a moment, because the player may still be on their way through the game's own screens.
    /// </summary>
    /// <returns>Whether the button did something.</returns>
    public bool Press(MenuButton button, MenuPhase phase, double now)
    {
        if (_now is not { } telling || phase != MenuPhase.Press || button is not (MenuButton.Green or MenuButton.Red) || !_guard.Allows(now)) return false;
        if (button == MenuButton.Green) telling.Run.GoOn(now);
        _guard.Raise(now); // a second tap must not do the next thing too
        if (button == MenuButton.Red) _redUntil = now + SecondTapSeconds;
        if (button == MenuButton.Red || telling.Run.IsOver) End(goesOn: button == MenuButton.Green || !telling.IsBeforeSong);
        return true;
    }

    /// <summary>Red has just ended a scene and is pressed once more. The page underneath must not close because of that.</summary>
    public bool IsSecondTap(MenuButton button, MenuPhase phase, double now) => _now is null && button == MenuButton.Red && phase == MenuPhase.Press && now < _redUntil;

    /// <summary>The player closes the page with the scene on it.</summary>
    public void Close() => End(goesOn: false);

    /// <summary>The page went away and did not come back, so the scene can come again.</summary>
    public void Forget() => _now = null;

    /// <summary>The scene cannot be shown. It can come again after a restart, and what it was in front of goes on.</summary>
    public void Fail()
    {
        var afterwards = _now?.Afterwards;
        _now = null;
        afterwards?.Invoke();
    }

    private void Start(Telling telling, double now)
    {
        _now = telling;
        _guard.Raise(now);
    }

    private void End(bool goesOn)
    {
        if (_now is not { } telling) return;
        _now = null; // first, because what comes next may be another scene
        telling.Seen?.Invoke();
        if (goesOn) telling.Afterwards?.Invoke();
    }
}
