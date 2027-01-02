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
/// must not start a song, so green only works again after it has been left alone for a moment. For a player who taps on and on
/// it works after two seconds, or it would look as if the game had stopped.
/// </summary>
public sealed class GreenGuard
{
    private const double QuietSeconds = 0.8;
    private const double MostSeconds = 2;

    private double _quietUntil;
    private double _atMostUntil;

    public void Raise(double now)
    {
        _quietUntil = now + QuietSeconds;
        _atMostUntil = now + MostSeconds;
    }

    public bool IsUp(double now) => now < _quietUntil;

    /// <summary>Says whether this press counts.</summary>
    public bool Allows(double now)
    {
        if (!IsUp(now)) return true;
        _quietUntil = Math.Min(now + QuietSeconds, _atMostUntil);
        return false;
    }
}

/// <summary>What a button that belongs to the mod does.</summary>
public enum MenuStep { Nothing, GuitarTest, Close, BackToStart, BackToSetlists, Choose, PlaySong, MoveInSongs, PlaySet, MoveInSetlists, ChangeSet, MoveInAllSongs, PickCharacter, MoveInCharacters, TakeInShop, MoveInShop, TakeInUpdates, MoveInUpdates, TakeInOptions, MoveInOptions, TakeInYourSongs, MoveInYourSongs, MoveInAchievements }

/// <summary>The first page with the campaigns, the songs of one of them, the setlists, all songs to put in a setlist, everyone who can play in a campaign, the shop, a newer version of the mod, its settings, the folders with the player's own songs, or the achievements.</summary>
public enum ModPage { Start, Campaign, Setlists, AllSongs, Characters, Shop, Updates, Options, YourSongs, Achievements }

/// <summary>What the mod has on the screen.</summary>
/// <param name="GuitarTest">The guitar test is over everything else.</param>
/// <param name="Starting">A song is about to begin.</param>
public readonly record struct MenuPage(bool IsOpen, ModPage Page, bool GuitarTest = false, bool Starting = false)
{
    /// <param name="player">The game gives players a number from 0. Other devices, such as a second copy of the same guitar, are below that.</param>
    public MenuStep StepFor(int player, MenuButton button, MenuPhase phase)
    {
        var isPress = phase == MenuPhase.Press;
        if (GuitarTest) return isPress && button == MenuButton.Start ? MenuStep.GuitarTest : MenuStep.Nothing;
        if (!IsOpen || Starting || player < 0) return MenuStep.Nothing;
        if (isPress && button == MenuButton.Red) return Page switch { ModPage.Start => MenuStep.Close, ModPage.AllSongs => MenuStep.BackToSetlists, _ => MenuStep.BackToStart };
        if (isPress && button == MenuButton.Start) return MenuStep.GuitarTest;
        var isGreen = isPress && button == MenuButton.Green;
        return Page switch
        {
            ModPage.Start => MenuStep.Choose,
            ModPage.Campaign => isGreen ? MenuStep.PlaySong : MenuStep.MoveInSongs,
            ModPage.Setlists => isGreen ? MenuStep.PlaySet : MenuStep.MoveInSetlists,
            ModPage.Characters => isGreen ? MenuStep.PickCharacter : MenuStep.MoveInCharacters,
            ModPage.Shop => isGreen ? MenuStep.TakeInShop : MenuStep.MoveInShop,
            ModPage.Updates => isGreen ? MenuStep.TakeInUpdates : MenuStep.MoveInUpdates,
            ModPage.Options => isGreen ? MenuStep.TakeInOptions : MenuStep.MoveInOptions,
            ModPage.YourSongs => isGreen ? MenuStep.TakeInYourSongs : MenuStep.MoveInYourSongs,
            ModPage.Achievements => isGreen ? MenuStep.Nothing : MenuStep.MoveInAchievements,
            _ => isGreen ? MenuStep.ChangeSet : MenuStep.MoveInAllSongs,
        };
    }
}
