using StageHero.Play;

namespace StageHero.Options;

/// <summary>The page with every setting of the mod: which line of which tab is selected, and what the buttons do to it.</summary>
public sealed class OptionsPage
{
    private bool _orangeIsDown;

    /// <param name="options">At least one, and those of a tab next to each other.</param>
    public OptionsPage(IReadOnlyList<Option> options)
    {
        Options = options;
        Tabs = options.Select(option => option.Section).Distinct().ToList();
    }

    public IReadOnlyList<Option> Options { get; }

    public IReadOnlyList<string> Tabs { get; }

    public string Tab => Option.Section;

    /// <summary>What is on the tab.</summary>
    public IEnumerable<Option> OnTab => Options.Where(option => option.Section == Tab);

    /// <summary>Its place among all options, so a strum past the last one of a tab goes on with the next tab.</summary>
    public int Selected { get; private set; }

    public Option Option => Options[Selected];

    /// <summary>Counts up with each change, so that the page is drawn again.</summary>
    public int Changes { get; private set; }

    /// <summary>What to tell the player below the list.</summary>
    public string Hint => Option.IsWaiting ? "Saved. This one counts from the next time you start the game."
        : Options.Any(option => option.IsWaiting) ? "Some of your changes count from the next time you start the game."
        : "Everything here is saved at once.";

    public void ForgetHeldButtons() => _orangeIsDown = false;

    /// <returns>Whether something changed.</returns>
    public bool Press(MenuButton button, MenuPhase phase)
    {
        if (button == MenuButton.Orange) _orangeIsDown = phase != MenuPhase.Release;
        if (button == MenuButton.Yellow && phase == MenuPhase.Press) return Change(-1);
        if (phase is not (MenuPhase.Press or MenuPhase.Repeat)) return false;

        // Gamepads and keyboards have jump buttons. On a guitar, orange turns a strum into one.
        var (step, jumps) = button switch
        {
            MenuButton.Up => (-1, _orangeIsDown),
            MenuButton.Down => (1, _orangeIsDown),
            MenuButton.JumpUp or MenuButton.Left => (-1, true),
            MenuButton.JumpDown or MenuButton.Right => (1, true),
            _ => (0, false),
        };
        if (step == 0) return false;
        if (jumps)
        {
            var next = Tabs[(Tabs.ToList().IndexOf(Tab) + step + Tabs.Count) % Tabs.Count];
            Selected = Options.TakeWhile(option => option.Section != next).Count();
            return true;
        }

        Selected = (Selected + step + Options.Count) % Options.Count;
        return true;
    }

    /// <returns>False if the line opens a page instead.</returns>
    public bool Change(int step)
    {
        if (Option.Step is not { } change) return false;
        if (Option.Overruled?.Invoke() is not null) return true;
        change(step);
        Changes++;
        return true;
    }
}
