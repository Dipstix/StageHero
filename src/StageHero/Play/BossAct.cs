namespace StageHero.Play;

/// <summary>What the boss does on stage, besides playing.</summary>
public enum BossAct
{
    /// <summary>They are introduced.</summary>
    Enter,

    /// <summary>Their trick is explained.</summary>
    Threaten,

    /// <summary>It is about to begin.</summary>
    Dare,

    /// <summary>They have just sent something to the player.</summary>
    Attack,

    /// <summary>They have had nothing to do for a while, and play to the crowd.</summary>
    ShowOff,

    /// <summary>The player has just sent something to them.</summary>
    Suffer,

    Win,

    Lose,
}

/// <summary>Finds the moments at which the boss has something to do on stage.</summary>
public sealed class BossActs
{
    /// <summary>A boss who does nothing for longer than this shows off.</summary>
    public const double Patience = 11;

    /// <summary>Whoever is still busy does not begin something else because the lead changes.</summary>
    private const double Busy = 3.4;

    /// <summary>Being hit is what the player has earned, so nothing takes it out of the picture before this.</summary>
    private const double Hurts = 2;

    private static readonly (double At, BossAct Act)[] Introduction = { (BossIntro.NameAt, BossAct.Enter), (BossIntro.RuleAt, BossAct.Threaten), (BossIntro.DareAt, BossAct.Dare) };

    private double _lastAct;
    private int _introduced;
    private double _hurtUntil;
    private Shot? _shot;
    private LeadChange? _lead;
    private DuelResult _result;

    public void Reset() => (_introduced, _shot, _lead, _result, _lastAct, _hurtUntil) = (0, null, null, DuelResult.None, 0, double.NegativeInfinity);

    /// <param name="time">In the song.</param>
    /// <param name="introAge">For how long the boss has been introduced, or null if they are not.</param>
    /// <param name="shot">The last attack of either side.</param>
    /// <param name="lead">When one of them last took the lead.</param>
    /// <param name="mayShowOff">False when there is nobody to impress.</param>
    public BossAct? Next(double time, double? introAge, Shot? shot, DuelResult result, LeadChange? lead = null, bool mayShowOff = true)
    {
        while (_introduced > 0 && introAge < Introduction[_introduced - 1].At) _introduced--; // a pause goes back a little
        if (_introduced < Introduction.Length && introAge >= Introduction[_introduced].At) return Introduction[_introduced++].Act;

        if (result != _result)
        {
            _result = result;
            return result switch { DuelResult.Won => BossAct.Lose, DuelResult.Lost => BossAct.Win, _ => null };
        }

        if (result != DuelResult.None) return null;
        if (shot is null || Equals(shot, _shot))
        {
            var isNews = lead is not null && lead != _lead && time >= _lastAct + Busy;
            _lead = lead;
            if (!isNews && (!mayShowOff || time < _lastAct + Patience)) return null;
            _lastAct = time;
            return isNews && lead!.ToPlayer ? BossAct.Suffer : BossAct.ShowOff;
        }

        _shot = shot;
        if (time < _hurtUntil) return null;
        _lastAct = time;
        if (!shot.ByPlayer) return BossAct.Attack;
        _hurtUntil = time + Hurts;
        return BossAct.Suffer;
    }
}
