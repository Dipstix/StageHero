using System.Globalization;
using StageHero.Play;
using StageHero.Setlists;
using StageHero.Shop;

namespace StageHero.Achievements;

/// <summary>One line of the page.</summary>
/// <param name="Progress">How much of the goal the player has.</param>
public sealed record AchievementLine(Achievement Achievement, bool IsDone, int Progress)
{
    /// <summary>Whether there is something to count, or it just happens at some point.</summary>
    public bool HasSteps => Achievement.Goal > 1;

    /// <summary>Such as "12 of 40", or nothing.</summary>
    public string Count => IsDone || !HasSteps ? "" : $"{Text(Progress)} of {Text(Achievement.Goal)}";

    private string Text(int number) => AchievementList.IsMoney(Achievement) ? Tips.Money(number) : number.ToString("N0", CultureInfo.InvariantCulture);
}

/// <summary>The page with all achievements: which line is selected.</summary>
public sealed class AchievementPage
{
    private bool _orangeIsDown;

    /// <param name="lines">At least one, and those of a group next to each other.</param>
    /// <param name="isSaved">What the player has reached is in their file.</param>
    public AchievementPage(IReadOnlyList<AchievementLine> lines, bool isSaved) => (Lines, IsSaved) = (lines, isSaved);

    public IReadOnlyList<AchievementLine> Lines { get; }

    public bool IsSaved { get; }

    public int Selected { get; private set; }

    public AchievementLine Line => Lines[Selected];

    public int Done => Lines.Count(line => line.IsDone);

    /// <summary>What to tell the player below the list.</summary>
    public string Hint => !IsSaved ? "These could not be saved. See BepInEx\\LogOutput.log."
        : Done == Lines.Count ? "That is all of them. Now what?"
        : "These are Stage Hero's own. They are not on Steam, and Stage Tour does not know about them.";

    /// <returns>Whether something changed.</returns>
    public bool Press(MenuButton button, MenuPhase phase)
    {
        if (button == MenuButton.Orange) _orangeIsDown = phase != MenuPhase.Release;
        if (phase is not (MenuPhase.Press or MenuPhase.Repeat)) return false;
        var before = Selected;
        var isPress = phase == MenuPhase.Press;
        Selected = button switch
        {
            MenuButton.Up when _orangeIsDown => GroupFrom(-1),
            MenuButton.Down when _orangeIsDown => GroupFrom(1),
            MenuButton.Up => Steps.Move(Selected, -1, Lines.Count, isPress),
            MenuButton.Down => Steps.Move(Selected, 1, Lines.Count, isPress),
            MenuButton.JumpUp or MenuButton.Left => GroupFrom(-1),
            MenuButton.JumpDown or MenuButton.Right => GroupFrom(1),
            MenuButton.JumpStart => 0,
            MenuButton.JumpEnd => Lines.Count - 1,
            _ => Selected,
        };
        return before != Selected;
    }

    /// <summary>The first line of the next group, or of the one before.</summary>
    private int GroupFrom(int step)
    {
        var groups = Lines.Select(line => line.Achievement.Group).Distinct().ToList();
        var next = groups[(groups.IndexOf(Line.Achievement.Group) + step + groups.Count) % groups.Count];
        return Lines.TakeWhile(line => line.Achievement.Group != next).Count();
    }
}
