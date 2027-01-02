namespace StageHero.Play;

/// <summary>The first page: which campaign is selected, or what comes after the last one: the setlists, the shop, the achievements and the options.</summary>
public sealed class CampaignMenu
{
    private readonly int _campaigns;

    public CampaignMenu(int campaigns) => _campaigns = campaigns;

    /// <summary>The player can add songs of their own, which this page then says.</summary>
    public bool HasOwnSongs { get; init; }

    public int Selected { get; private set; }

    /// <summary>How many cards are next to each other. With more careers the others come into view when the player goes there.</summary>
    public const int MostCards = 4;

    /// <summary>How many lines a card has for the stages of its career.</summary>
    public const int MostRows = 9;

    /// <summary>Which stages a card shows: all of them, or those around the player and a line that says how many more there are.</summary>
    /// <param name="current">The number of the stage that the player is at, from 1.</param>
    /// <returns>How many it leaves out before the first one, and how many it shows.</returns>
    public static (int First, int Count) StagesOn(int current, int stages)
    {
        const int before = 3;
        return stages <= MostRows ? (0, stages) : (Math.Clamp(current - 1 - before, 0, stages - (MostRows - 1)), MostRows - 1);
    }

    /// <summary>The first career that is in view.</summary>
    public int First { get; private set; }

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
        if (Campaign is { } campaign) First = Math.Clamp(First, Math.Max(0, campaign - MostCards + 1), campaign);
    }
}
