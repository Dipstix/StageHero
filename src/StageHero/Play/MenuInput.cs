namespace StageHero.Play;

/// <summary>The game's menu buttons, with the same numbers as its own MenuAction.</summary>
public enum MenuButton : byte { Green, Red, Yellow, Blue, Orange, Start, Select, Up, Down, Left, Right, JumpUp, JumpDown, JumpStart, JumpEnd }

/// <summary>What happened to a menu button, with the same numbers as the game's own MenuInputState.</summary>
public enum MenuPhase { Press, Hold, Repeat, Release }

/// <summary>
/// Decides whether a button belongs to the mod or to the game's menu underneath. A button pressed while the mod had the
/// menu stays the mod's until it is let go, so closing the list with red does not also go back a page in the game.
/// </summary>
public sealed class MenuGate
{
    private readonly HashSet<(int Player, MenuButton Button)> _held = new();

    public bool BelongsToMod(int player, MenuButton button, MenuPhase phase, bool modHasMenu)
    {
        if (phase == MenuPhase.Press && modHasMenu) _held.Add((player, button));
        else if (phase == MenuPhase.Press) _held.Remove((player, button));

        var held = _held.Contains((player, button));
        if (phase == MenuPhase.Release) _held.Remove((player, button));

        // A button that was already down when the list opened is let go in the game's menu, where it was pressed.
        return held || (modHasMenu && phase != MenuPhase.Release);
    }
}

/// <summary>
/// The list can open by itself while the player is still pressing green to get past the game's own screens. Those presses
/// must not start a song, so green only works again after it has been left alone for a moment.
/// </summary>
public sealed class GreenGuard
{
    private const double QuietSeconds = 0.8;

    private double _quietUntil;

    public void Raise(double now) => _quietUntil = now + QuietSeconds;

    public bool IsUp(double now) => now < _quietUntil;

    /// <summary>Says whether this press counts.</summary>
    public bool Allows(double now)
    {
        if (!IsUp(now)) return true;
        Raise(now);
        return false;
    }
}

/// <summary>What a button that belongs to the mod does.</summary>
public enum MenuStep { Nothing, GuitarTest, Close, BackToCampaigns, ChooseCampaign, PlaySong, MoveInSongs }

/// <summary>What the mod has on the screen.</summary>
/// <param name="GuitarTest">The guitar test is over everything else.</param>
/// <param name="Starting">A song is about to begin.</param>
/// <param name="ManyCampaigns">There is more than one, so there is a page to choose from.</param>
/// <param name="Choosing">That page is open, and not the songs of a campaign.</param>
public readonly record struct MenuPage(bool IsOpen, bool GuitarTest = false, bool Starting = false, bool ManyCampaigns = false, bool Choosing = false)
{
    /// <param name="player">The game gives players a number from 0. Other devices, such as a second copy of the same guitar, are below that.</param>
    public MenuStep StepFor(int player, MenuButton button, MenuPhase phase)
    {
        var isPress = phase == MenuPhase.Press;
        if (GuitarTest) return isPress && button == MenuButton.Start ? MenuStep.GuitarTest : MenuStep.Nothing;
        if (!IsOpen || Starting || player < 0) return MenuStep.Nothing;
        if (isPress && button == MenuButton.Red) return ManyCampaigns && !Choosing ? MenuStep.BackToCampaigns : MenuStep.Close;
        if (isPress && button == MenuButton.Start) return MenuStep.GuitarTest;
        if (Choosing) return MenuStep.ChooseCampaign;
        return isPress && button == MenuButton.Green ? MenuStep.PlaySong : MenuStep.MoveInSongs;
    }
}
