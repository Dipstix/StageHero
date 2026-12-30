namespace StageHero.Play;

/// <summary>The first page: which campaign is selected, or the setlists, which come after the last one, or the shop after that.</summary>
public sealed class CampaignMenu
{
    private readonly int _campaigns;

    public CampaignMenu(int campaigns) => _campaigns = campaigns;

    public int Selected { get; private set; }

    /// <summary>The number of the selected campaign, or null on something else.</summary>
    public int? Campaign => Selected < _campaigns ? Selected : null;

    public bool IsOnSetlists => Selected == _campaigns;

    public bool IsOnShop => Selected == _campaigns + 1;

    /// <summary>A strum goes to the next one, and round from one end to the other. Holding the strum bar moves only once.</summary>
    public void Press(MenuButton button, MenuPhase phase)
    {
        if (phase != MenuPhase.Press) return;
        var step = button switch { MenuButton.Up or MenuButton.Left => -1, MenuButton.Down or MenuButton.Right => 1, _ => 0 };
        var count = _campaigns + 2;
        Selected = (Selected + step + count) % count;
    }
}
