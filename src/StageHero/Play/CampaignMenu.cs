namespace StageHero.Play;

/// <summary>The first page: which campaign is selected, or the setlists, which come after the last one.</summary>
public sealed class CampaignMenu
{
    private readonly int _count;

    public CampaignMenu(int campaigns) => _count = campaigns + 1;

    public int Selected { get; private set; }

    public bool IsOnSetlists => Selected == _count - 1;

    /// <summary>A strum goes to the next one, and round from one end to the other. Holding the strum bar moves only once.</summary>
    public void Press(MenuButton button, MenuPhase phase)
    {
        if (phase != MenuPhase.Press) return;
        var step = button switch { MenuButton.Up or MenuButton.Left => -1, MenuButton.Down or MenuButton.Right => 1, _ => 0 };
        Selected = (Selected + step + _count) % _count;
    }
}
