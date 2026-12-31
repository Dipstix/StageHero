namespace StageHero.Play;

/// <summary>The first page: which campaign is selected, or what comes after the last one: the setlists, the shop, the achievements and the options.</summary>
public sealed class CampaignMenu
{
    private readonly int _campaigns;

    public CampaignMenu(int campaigns) => _campaigns = campaigns;

    /// <summary>The player can add songs of their own, which this page then says.</summary>
    public bool HasOwnSongs { get; init; }

    public int Selected { get; private set; }

    /// <summary>The number of the selected campaign, or null on something else.</summary>
    public int? Campaign => Selected < _campaigns ? Selected : null;

    public bool IsOnSetlists => Selected == _campaigns;

    public bool IsOnShop => Selected == _campaigns + 1;

    public bool IsOnAchievements => Selected == _campaigns + 2;

    public bool IsOnOptions => Selected == _campaigns + 3;

    /// <summary>A strum goes to the next one, and round from one end to the other. Holding the strum bar moves only once.</summary>
    public void Press(MenuButton button, MenuPhase phase)
    {
        if (phase != MenuPhase.Press) return;
        var step = button switch { MenuButton.Up or MenuButton.Left => -1, MenuButton.Down or MenuButton.Right => 1, _ => 0 };
        var count = _campaigns + 4;
        Selected = (Selected + step + count) % count;
    }
}
