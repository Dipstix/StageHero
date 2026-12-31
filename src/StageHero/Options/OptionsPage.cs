using StageHero.Play;

namespace StageHero.Options;

/// <summary>The page with every setting of the mod: which line is selected, and what the buttons do to it.</summary>
public sealed class OptionsPage
{
    public OptionsPage(IReadOnlyList<Option> options) => Options = options;

    /// <summary>At least one.</summary>
    public IReadOnlyList<Option> Options { get; }

    public int Selected { get; private set; }

    public Option Option => Options[Selected];

    /// <summary>Counts up with each change, so that the page is drawn again.</summary>
    public int Changes { get; private set; }

    /// <summary>What to tell the player below the list.</summary>
    public string Hint => Option.IsWaiting ? "Saved. This one counts from the next time you start the game."
        : Options.Any(option => option.IsWaiting) ? "Some of your changes count from the next time you start the game."
        : "Everything here is saved at once.";

    /// <returns>Whether something changed.</returns>
    public bool Press(MenuButton button, MenuPhase phase)
    {
        if (button == MenuButton.Yellow && phase == MenuPhase.Press) return Change(-1);
        if (phase is not (MenuPhase.Press or MenuPhase.Repeat)) return false;
        var step = button switch { MenuButton.Up => -1, MenuButton.Down => 1, _ => 0 };
        if (step == 0) return false;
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
