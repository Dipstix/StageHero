using StageHero.Play;
using StageHero.Setlists;

namespace StageHero.Updates;

public enum UpdateChoice { Site, NotThisVersion, Never }

/// <summary>One line of the page.</summary>
/// <param name="More">What there is to know about it, for next to the list.</param>
/// <param name="Address">Only for a page on the internet.</param>
public sealed record UpdateLine(UpdateChoice Choice, string Title, string About, string More, string Address = "");

/// <summary>The page about a newer version: where to get it, or not to hear about it again.</summary>
public sealed class UpdatePage
{
    /// <param name="hasCampaigns">The player has the version with the Guitar Hero careers, and needs that one again.</param>
    public UpdatePage(ReleaseVersion latest, bool hasCampaigns)
    {
        Latest = latest;
        Lines = UpdateTexts.Lines(latest, hasCampaigns);
    }

    public ReleaseVersion Latest { get; }

    public IReadOnlyList<UpdateLine> Lines { get; }

    public int Selected { get; private set; }

    public UpdateLine Line => Lines[Selected];

    /// <returns>Whether something changed.</returns>
    public bool Press(MenuButton button, MenuPhase phase)
    {
        if (phase is not (MenuPhase.Press or MenuPhase.Repeat)) return false;
        var before = Selected;
        Selected = button switch
        {
            MenuButton.Up => Steps.Move(Selected, -1, Lines.Count, phase == MenuPhase.Press),
            MenuButton.Down => Steps.Move(Selected, 1, Lines.Count, phase == MenuPhase.Press),
            MenuButton.JumpStart or MenuButton.JumpUp => 0,
            MenuButton.JumpEnd or MenuButton.JumpDown => Lines.Count - 1,
            _ => Selected,
        };
        return Selected != before;
    }
}
