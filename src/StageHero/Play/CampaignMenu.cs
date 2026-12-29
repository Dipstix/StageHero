namespace StageHero.Play;

/// <summary>The choice between campaigns: which one is selected.</summary>
public sealed class CampaignMenu
{
    private readonly int _count;

    public CampaignMenu(int count) => _count = count;

    public int Selected { get; private set; }

    /// <summary>A strum goes to the next one, and round from one end to the other. Holding the strum bar moves only once.</summary>
    public void Press(MenuButton button, MenuPhase phase)
    {
        if (phase != MenuPhase.Press) return;
        var step = button switch { MenuButton.Up or MenuButton.Left => -1, MenuButton.Down or MenuButton.Right => 1, _ => 0 };
        Selected = (Selected + step + _count) % _count;
    }
}
