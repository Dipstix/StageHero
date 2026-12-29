namespace StageHero.Play;

public enum BattleStep
{
    None,

    /// <summary>Count the lost battle, whatever the player does next.</summary>
    CountLoss,

    /// <summary>Count the song as passed now, because the player still has a part to play and may quit during it.</summary>
    CountWin,

    /// <summary>Show the game's fail menu.</summary>
    Fail,

    /// <summary>End the song.</summary>
    EndSong,

    /// <summary>Let the player play the last part of the song alone.</summary>
    PlayLastPart,
}

/// <summary>What has to happen once somebody has won a guitar battle, in the right order and each only once.</summary>
public sealed class BattleEnd
{
    public const double UsualWin = 0.8;
    public const double UsualLoss = 1.5;

    // The game may take a moment to open its fail menu. After that the player can also choose to play on.
    private const double MenuSeconds = 1;

    private readonly bool _hasLastPart;
    private readonly double _winSeconds;
    private readonly double _lossSeconds;
    private double _shown;
    private bool _isCounted;
    private bool _isDone;

    /// <param name="hasLastPart">After a win the player plays the last part of the song alone.</param>
    /// <param name="winSeconds">How long after a win the song goes on.</param>
    /// <param name="lossSeconds">The same after a loss, before the fail menu.</param>
    public BattleEnd(bool hasLastPart, double winSeconds = UsualWin, double lossSeconds = UsualLoss) =>
        (_hasLastPart, _winSeconds, _lossSeconds) = (hasLastPart, winSeconds, lossSeconds);

    /// <summary>The player has lost. This stays, also if the battle breaks down after it, or the song could still be passed.</summary>
    public bool IsLost { get; private set; }

    /// <summary>The song may not end yet: nobody has won, or the player has not seen who has.</summary>
    public bool HoldsTheSong { get; private set; } = true;

    /// <summary>The player quits in the fail menu. The game ends the song for that, just as it does when the song is over.</summary>
    public void GiveUp()
    {
        _shown = _lossSeconds + MenuSeconds;
        HoldsTheSong = false;
    }

    /// <summary>What to do now. Call this every frame.</summary>
    /// <param name="elapsed">Seconds since the last frame, without pauses. Not from the song, which can already be over.</param>
    public BattleStep Next(DuelResult result, double elapsed)
    {
        if (result == DuelResult.None) return BattleStep.None;
        IsLost = result == DuelResult.Lost;
        if (!_isCounted)
        {
            _isCounted = true;
            if (IsLost) return BattleStep.CountLoss;
            if (_hasLastPart) return BattleStep.CountWin;
        }

        _shown += elapsed;
        if (_shown < (IsLost ? _lossSeconds : _winSeconds)) return BattleStep.None;
        HoldsTheSong = IsLost && _shown < _lossSeconds + MenuSeconds;
        if (_isDone) return BattleStep.None;
        _isDone = true;
        return IsLost ? BattleStep.Fail : _hasLastPart ? BattleStep.PlayLastPart : BattleStep.EndSong;
    }
}
