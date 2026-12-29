namespace StageHero.Play;

/// <summary>
/// Follows a song from the moment the mod starts it until the menu is back. Everything the mod changes about playing a
/// song applies only while this is active, so songs started in the game's own menus are left alone.
/// </summary>
public sealed class SongRun
{
    private const double SecondsToStart = 5;

    private double _startedAt;
    private RunChange _ending;

    /// <summary>The song is being loaded, played or shown on the results screen.</summary>
    public SongChoice? Choice { get; private set; }

    /// <summary>The game has not left the menu yet.</summary>
    public bool Starting { get; private set; }

    public void Start(SongChoice choice, double now)
    {
        Choice = choice;
        Starting = true;
        _startedAt = now;
        _ending = RunChange.BackInMenu;
    }

    /// <summary>The game is on its way back to the menu for a reason the player should hear about there.</summary>
    public void WillEndAs(RunChange reason) => _ending = reason;

    /// <summary>The song is on without protection for the saves and leaderboards, and nobody is leaving it yet.</summary>
    public bool MustLeave(bool inSong, bool isProtected) =>
        Choice is not null && !Starting && inSong && !isProtected && _ending == RunChange.BackInMenu;

    public RunChange Update(bool inMenu, bool loading, double now)
    {
        if (Choice is null) return RunChange.None;

        if (Starting)
        {
            if (!inMenu) Starting = false;
            else if (!loading && now - _startedAt >= SecondsToStart) return End(RunChange.FailedToStart);
            return RunChange.None;
        }

        return inMenu ? End(_ending) : RunChange.None;
    }

    private RunChange End(RunChange how)
    {
        Choice = null;
        Starting = false;
        return how;
    }
}

public enum RunChange
{
    None,
    BackInMenu,
    FailedToStart,

    /// <summary>Back in the menu because the song could not be kept out of the saves and off the leaderboards.</summary>
    Unprotected,
}
