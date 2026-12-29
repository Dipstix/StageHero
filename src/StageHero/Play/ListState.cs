namespace StageHero.Play;

/// <summary>Whether the song list is open, and when it opens by itself.</summary>
public sealed class ListState
{
    private bool _comesBack;

    public bool IsOpen { get; private set; }

    public void Open()
    {
        IsOpen = true;
        _comesBack = false;
    }

    public void Close()
    {
        IsOpen = false;
        _comesBack = false;
    }

    /// <summary>Call this every frame. Says whether the list should open by itself now.</summary>
    /// <param name="songIsOver">A song from the list has just ended.</param>
    /// <param name="songIsOn">A song from the list is on.</param>
    /// <param name="gameIsBusy">The game is loading, or needs the menu for a message of its own.</param>
    public bool Update(bool songIsOver, bool songIsOn, bool inMenu, bool gameIsBusy)
    {
        if (songIsOver)
        {
            _comesBack = true;
        }
        else if (!inMenu && !songIsOn)
        {
            Close(); // The game started a song itself, for example for an online party.
        }
        else if (IsOpen && gameIsBusy)
        {
            Close();
            _comesBack = true;
        }

        if (!_comesBack || !inMenu || gameIsBusy) return false;
        _comesBack = false;
        return true;
    }
}
