using StageHero.Careers;
using StageHero.Songs;

namespace StageHero.Play;

/// <summary>Everything the rules of a showdown have to know about a moment.</summary>
/// <param name="Time">In the song, in seconds.</param>
/// <param name="PowerIsOn">The player is using Stage Power.</param>
/// <param name="Turn">What the boss's trick does now, if it is running.</param>
/// <param name="Fires">The player has asked for Stage Power since last time.</param>
/// <param name="Taps">The dead frets that the player has tapped since last time, where green is 0.</param>
/// <param name="IsOver">The player has no notes left.</param>
/// <param name="Pushes">How often they have pushed the whammy bar since last time.</param>
public readonly record struct ShowdownMoment(double Time, Tally Player, Tally Rival, bool PowerIsOn, BossTurn? Turn, IReadOnlyCollection<int> Taps, bool IsOver, bool Fires = false, int Pushes = 0);

/// <summary>Most of the crowd has gone to the other side.</summary>
public sealed record LeadChange(bool ToPlayer, double At);

/// <summary>
/// The rules of a boss battle in The Last Signal. Both play the same notes, and there is one crowd: every mistake moves it to the
/// other side. Every phrase the player finishes loads an attack, and asking for Stage Power sends one of them, so that the boss makes many
/// more mistakes. The boss sends attacks of their own all through the song. Whoever has the crowd at the last note wins, and a player who has lost all of it is out at once. What the
/// boss does to the player's own notes is in <see cref="BossFight"/>.
/// </summary>
public sealed class Showdown
{
    /// <summary>How long an attack of the boss can be seen coming.</summary>
    public const double WarningSeconds = 2;

    /// <summary>An attack of the boss is over after this on Hard, unless it has to be repaired.</summary>
    public const double AttackSeconds = 5;

    private const double FirstAttack = 18;
    private const double SecondsBetweenAttacks = 23;
    private const double Whim = 5; // more at most, so that nobody can count the seconds
    private const double Haste = 8; // less when they are far behind
    private const double Breather = 5; // after an attack, before they fight back with one
    private const double LastCall = 30;
    private const double LongestRewind = 3; // after a pause the game goes back 2.5 seconds
    private const double StrayPart = 0.5; // a stray strum is half a mistake
    private const double FinalWorth = 3; // of a mistake in the last half minute, so that it can still go either way
    private const double SecondsToRead = 4; // two lines
    private const double LongestToCount = 1; // from when the boss gets a note wrong until the game counts it
    private const double Lead = 0.03; // over the middle, so that one note does not change who is said to lead
    private const double SecondsBetweenLeads = 8;
    private const double SlipsWhenFlipped = 0.7;
    private const double SlipsOnOtherStrings = 0.2; // while one is broken
    private const double MostTiredSlips = 0.75; // so that they still play
    private const int MostLosses = 6;
    private const double FocusWhenBehind = 0.5; // fewer mistakes when the player has the whole crowd, so that it stays exciting
    private const double FightsBackAt = 0.75;
    private const double ClearLead = 0.6; // from here on the rest of the crowd is harder to win, but less so with an attack, so that the battle is not decided halfway
    private const double Loyal = 0.95; // of the last fans of the boss
    private const double LoyalUnderAttack = 0.5;
    private const double Full = 0.9;
    private const double LowestByTrick = 0.1; // only the player's own mistakes can put them out
    private const double TrickPart = 0.2; // the tricks were made for the meter of the game, where every hit brings some of it back

    /// <summary>How far the crowd would go if one side missed everything and the other nothing, where 1 is the whole meter.</summary>
    private static readonly ByLevel Reach = new(4, 4.5, 5, 5);

    private static readonly ByLevel Taps = new(2, 3, 4, 5);

    private static readonly ByLevel Pushes = new(1, 1, 1, 2); // it is a matter of noticing it

    /// <summary>How many more mistakes the boss makes for each time that the player has lost to them, so that nobody is stuck for good.</summary>
    private static readonly ByLevel TiredPerLoss = new(0.3, 0.24, 0.12, 0.12);

    /// <summary>What the player has of the crowd after a last stand, which is just out of the red.</summary>
    private const double BackTo = 0.25;

    /// <summary>All frets of the player are dead for this long at most, because no note can be hit then.</summary>
    public const double DeadSeconds = 2;

    /// <summary>And only for this long if they did nothing about it the last time. Not every guitar has a whammy bar that works.</summary>
    public const double DeadSecondsWithoutHelp = 0.8;

    private static readonly ByLevel SecondsOfAttack = new(3, 4, AttackSeconds, AttackSeconds);

    /// <summary>What the player can load, and for how many seconds it hits the boss.</summary>
    private static readonly (Attack Attack, double Seconds)[] Weapons = { (Attack.WhammyBar, 4), (Attack.BrokenString, 8), (Attack.LeftyFlip, 6) };

    private readonly string _name;
    private readonly Contender _boss;
    private readonly Level _level;
    private readonly double _end;
    private readonly double _step;
    private readonly double _slips;
    private readonly bool _isTired;
    private readonly Random _random;
    private readonly List<int> _taps = new();
    private readonly Queue<(double Time, bool IsCaused)> _wrong = new(); // the notes that the boss gets wrong, until the game has counted them
    private int _pushes;
    private ShowdownMoment? _last;
    private double? _overSince;
    private Cue? _cue;
    private int _attacks;
    private bool _wasLeftDead;
    private double _attackedAt = double.NegativeInfinity;
    private double _nextAttackAt = FirstAttack;
    private bool _hasWarned;
    private bool _wasFull;
    private bool _hasFoughtBack;
    private bool _hasLoaded;
    private Call? _howToSend;
    private readonly PowerRequest _request = new();
    private double _sentAt = double.NegativeInfinity;
    private bool _mayStand = true;

    /// <param name="notes">How many notes each of them has to play.</param>
    /// <param name="end">When the last note is over, in seconds from the start of the song.</param>
    /// <param name="losses">How often the player has already lost to this boss.</param>
    public Showdown(string name, Contender boss, Level level, int notes, double end, int seed, int losses = 0)
    {
        (_name, _boss, _level, _end) = (name, boss, level, end);
        var rested = boss.Slips[level];
        _slips = Math.Min(Math.Max(MostTiredSlips, rested), rested * (1 + TiredPerLoss[level] * Math.Min(MostLosses, losses)));
        _isTired = losses > 0;
        _step = Math.Clamp(Reach[level] / Math.Max(1, notes), 0.003, 0.025); // the same share of mistakes does the same in a short song and in a long one
        _random = new Random(seed);
    }

    /// <summary>The player's part of the crowd, from 0 to 1.</summary>
    public double Crowd { get; private set; } = 0.5;

    public Duellist Player { get; } = new();

    public Duellist Rival { get; } = new();

    public DuelResult Result { get; private set; }

    public Call? Call { get; private set; }

    /// <summary>The last thing that one of them has sent to the other, also without an attack that has a sign.</summary>
    public Shot? LastShot { get; private set; }

    /// <summary>The boss has the whole crowd, and this is the player's way back. Nothing else moves the crowd in the meantime.</summary>
    public LastStand? Stand { get; private set; }

    /// <summary>When a mistake last moved the crowd, and whether it came to the player.</summary>
    public (double At, bool ToPlayer) LastMove { get; private set; } = (double.NegativeInfinity, true);

    /// <summary>When somebody last took the lead.</summary>
    public LeadChange? LastLead { get; private set; }

    /// <summary>How many attacks the player has sent.</summary>
    public int Sent { get; private set; }

    /// <summary>The player is using Stage Power.</summary>
    public bool IsRattled { get; private set; }

    /// <summary>What is left of the battle, in seconds.</summary>
    public double RemainingAt(double time) => Math.Max(0, _end - time);

    /// <summary>Follows the song. Call this every frame, and not while it is paused.</summary>
    public void Update(ShowdownMoment now)
    {
        if (Result != DuelResult.None)
        {
            Player.Forget(now.Time);
            Rival.Forget(now.Time);
            return;
        }

        if (_last is not { } last)
        {
            _last = now;
            Say("Win the crowd!", true, now.Time, _isTired ? $"{_name} is getting tired, and misses more notes." : $"Miss less than {_name}! Phrases load attacks. Tilt to send one.");
            return;
        }

        // After a pause nothing happens until the song is back where it was. What is counted then was counted before.
        _taps.AddRange(now.Taps);
        _pushes += now.Pushes;
        if (now.Fires) _request.Ask(Math.Max(now.Time, last.Time));
        if (now.Time < last.Time)
        {
            if (last.Time - now.Time > LongestRewind)
            {
                _last = now;
                _request.Forget();
            }

            return;
        }

        _last = now;
        for (var i = last.Player.Phrases; i < now.Player.Phrases; i++) Load(NextWeapon(), now.Time);
        Rival.Forget(now.Time);
        // Half, but never nothing.
        if (now.Turn is { PowerLoss: > 0 } taken && !now.PowerIsOn) for (var left = (int)Math.Ceiling(Player.Held.Count * taken.PowerLoss); left > 0; left--) Player.Next();
        if (_request.Take(now.Time, canSend: Player.Held.Count > 0)) Send(now.Time);
        Rattle(now);
        var (forBoss, forPlayer) = (now.Turn?.CrowdPerHit ?? 1, now.Turn?.CrowdPerSlip ?? 1);
        if (now.PowerIsOn) forBoss = Math.Max(1, forBoss); // Stage Power is there to help
        var forCaused = forBoss; // or it would be best to save all attacks for the end
        if (RemainingAt(now.Time) <= LastCall) (forBoss, forPlayer) = (Math.Min(FinalWorth, forBoss * FinalWorth), Math.Min(FinalWorth, forPlayer * FinalWorth));
        var caused = CountCaused(now.Rival.Missed - last.Rival.Missed, now.Time);
        Move(((SlipsBetween(last.Rival, now.Rival) - caused) * forBoss + caused * forCaused) * _step, now.Time);
        Move(-SlipsBetween(last.Player, now.Player) * forPlayer * _step, now.Time);
        if (now.Turn is { CrowdLoss: > 0 } turn && Crowd > LowestByTrick) Crowd = Math.Max(LowestByTrick, Crowd - turn.CrowdLoss * TrickPart);

        foreach (var lane in _taps) Player.Repair(Attack.BrokenString, lane, 1, now.Time);
        if (_pushes > 0 && Player.Suffers(Attack.WhammyBar, now.Time)) _wasLeftDead = false;
        Player.Repair(Attack.WhammyBar, 0, _pushes, now.Time);
        _taps.Clear();
        _pushes = 0;
        Player.Forget(now.Time);
        if (now.Time >= _nextAttackAt - (Crowd > FightsBackAt && !IsReading(now.Time, 0) ? Haste : 0) && CanAttack(now)) LetBossAttack(now.Time);
        ShowTrick(now);

        if (!_hasWarned && RemainingAt(now.Time) <= LastCall && !now.IsOver)
        {
            _hasWarned = true;
            _nextAttackAt = now.Time + SecondsToRead; // nobody gets through this part for free
            Say($"{LastCall:0} seconds left!", Crowd > 0.5, now.Time, Crowd > 0.5 ? "Mistakes count triple. Hold on to the crowd!" : "Mistakes count triple. Win the crowd back!", CallSound.LastCall);
        }
        else if (Stand is null) SeeWhoLeads(now);

        if (!now.IsOver) _overSince = null;
        else _overSince ??= now.Time;

        if (Stand is { } stand && !now.IsOver)
        {
            var isUp = stand.Follow(now.Player.Hit - last.Player.Hit, Math.Max(0, now.Player.Missed - last.Player.Missed) + Math.Max(0, now.Player.Stray - last.Player.Stray), now.Time);
            if (isUp is true) StandUp(now.Time);
            else if (isUp is false) End(DuelResult.Lost, now.Time);
        }
        else if (Crowd <= 0 && _mayStand && !now.IsOver) BeginStand(now.Time);
        else if (Crowd <= 0) End(DuelResult.Lost, now.Time);
        else if (now.Time - _overSince >= Finale.SettleSeconds) End(Crowd > 0.5 ? DuelResult.Won : DuelResult.Lost, now.Time);
        _mayStand |= Crowd >= LastStand.EarnedAt && Stand is null;
        (Player.Health, Rival.Health) = (Crowd, 1 - Crowd);
    }

    /// <summary>Whether the boss gets the next note wrong. Ask once for each note.</summary>
    /// <param name="lanes">The frets of the note, where green is 1 and orange is 16.</param>
    public bool BossMisses(double time, int lanes)
    {
        var chance = _slips * (1 - FocusWhenBehind * Math.Max(0, Crowd * 2 - 1));
        var more = (IsRattled ? Contender.RattledOn(_level) : 0) + Rival.Strikes.Where(strike => strike.IsOn(time)).Sum(strike => strike.Attack switch
        {
            Attack.WhammyBar => 1,
            Attack.BrokenString when (lanes & 1 << strike.Lane) != 0 => 1,
            Attack.BrokenString => SlipsOnOtherStrings,
            Attack.LeftyFlip => SlipsWhenFlipped,
            _ => 0,
        });
        var luck = _random.NextDouble();
        if (luck >= chance + more) return false;
        _wrong.Enqueue((time, IsCaused: luck >= chance));
        return true;
    }

    /// <summary>How many of the notes that the boss has now missed they would have hit without the attacks and the Stage Power of the player.</summary>
    private int CountCaused(int missed, double time)
    {
        while (_wrong.TryPeek(out var oldest) && time - oldest.Time > LongestToCount) _wrong.Dequeue();
        var caused = 0;
        for (; missed > 0 && _wrong.TryDequeue(out var note); missed--) caused += note.IsCaused ? 1 : 0;
        return caused;
    }

    /// <summary>The song is over, whatever the notes say.</summary>
    public void RunOut()
    {
        if (Result == DuelResult.None) End(Crowd > 0.5 ? DuelResult.Won : DuelResult.Lost, _last?.Time ?? 0);
    }

    /// <summary>They get their frets back at once, and the boss waits.</summary>
    private void BeginStand(double time)
    {
        _mayStand = false;
        Player.Clear();
        Stand = new LastStand(_level, time);
        Say("Last stand!", false, time, Stand.Rule, CallSound.Crowd);
    }

    private void StandUp(double time)
    {
        Stand = null;
        Crowd = BackTo;
        _nextAttackAt = Math.Max(_nextAttackAt, time + LastStand.CalmSeconds);
        Say("You're back!", true, time, sound: CallSound.Crowd);
    }

    private static double SlipsBetween(Tally before, Tally after) =>
        Math.Max(0, after.Missed - before.Missed) + StrayPart * Math.Max(0, after.Stray - before.Stray);

    private void Move(double by, double time)
    {
        if (by == 0 || Stand is not null) return;
        var loyal = IsHeldUp(time) ? LoyalUnderAttack : Loyal;
        if (by > 0) by *= 1 - loyal * Math.Max(0, Crowd - ClearLead) / (1 - ClearLead);
        var lowest = by < 0 && IsSpared(time) ? Math.Min(Crowd, 0.2) : 0;
        Crowd = Math.Clamp(Crowd + by, lowest, 1);
        LastMove = (time, by > 0);
    }

    /// <summary>An attack of the player is on the boss. Stage Power alone is not one.</summary>
    private bool IsHeldUp(double time) => Rival.Strikes.Any(strike => strike.Attack != Attack.AmpOverload && strike.IsOn(time));

    /// <summary>On the lower difficulties nobody is out at the start of the song.</summary>
    private bool IsSpared(double time) => time < _end * _level switch { Level.Easy => 0.4, Level.Medium => 0.25, _ => 0 };

    private void Load(Attack attack, double time)
    {
        Player.Take(attack, time);
        if (_hasLoaded) return;
        _hasLoaded = true;
        Say($"{NameAtBoss(attack)} loaded!", true, time, "Tilt or press Stage Power to send it!", CallSound.Loaded);
        _howToSend = Call;
    }

    /// <summary>What an attack is called on the side of the boss.</summary>
    public static string NameAtBoss(Attack attack) => attack switch
    {
        Attack.AmpOverload => "Rattled",
        Attack.WhammyBar => "Dead frets",
        _ => Duel.NameOf(attack),
    };

    /// <summary>Never the same one twice in a row, also when it takes the place of the last one.</summary>
    private Attack NextWeapon()
    {
        Attack? neighbour = Player.Held.Count == Duellist.MostHeld ? Player.Held[Duellist.MostHeld - 2] : null;
        var others = Weapons.Where(weapon => weapon.Attack != Player.LastDealt && weapon.Attack != neighbour).ToList();
        return others[_random.Next(others.Count)].Attack;
    }

    /// <summary>The bar at the top is far from the notes, so the player is told when it matters.</summary>
    private void SeeWhoLeads(ShowdownMoment now)
    {
        var time = now.Time;
        if (Crowd >= Full && !_wasFull && !IsReading(time, 0))
        {
            _wasFull = true;
            LastLead = new LeadChange(true, time);
            Say("The crowd is all yours!", true, time);
            return;
        }

        // From here on the lead grows slowly, because the boss makes fewer mistakes and each of them counts for less. That is said, or it would only look like hits that do not count.
        if (Crowd >= FightsBackAt && !_hasFoughtBack && CanAttack(now) && !IsReading(time, 2) && time - _attackedAt > WarningSeconds + AttackSeconds + Breather)
        {
            _hasFoughtBack = true;
            Say($"{_name} is fighting back!", false, time);
            LetBossAttack(time);
            return;
        }

        if (Math.Abs(Crowd - 0.5) < Lead || IsReading(time, 0) || time - LastLead?.At < SecondsBetweenLeads) return;
        var isPlayer = Crowd > 0.5;
        if (LastLead?.ToPlayer == isPlayer) return;
        LastLead = new LeadChange(isPlayer, time);
        Call = new Call(isPlayer ? "You lead!" : $"{_name} leads!", isPlayer, time, CallSound.Crowd);
    }

    /// <summary>The last call is still on the screen.</summary>
    /// <param name="seconds">How long one without a second line stays by itself.</param>
    private bool IsReading(double time, double seconds) => Call is { } call && time < call.At + (call.Detail is null ? seconds : SecondsToRead);

    /// <summary>For as long as the player uses Stage Power, the boss's highway shakes and they lose the thread.</summary>
    private void Rattle(ShowdownMoment now)
    {
        if (now.PowerIsOn == IsRattled) return;
        IsRattled = now.PowerIsOn;
        if (IsRattled)
        {
            Rival.Hit(new Strike(Attack.AmpOverload, now.Time, now.Time + Duel.BoltSeconds, double.PositiveInfinity, Left: 1));
            if (now.Time - _sentAt > PowerRequest.SecondsBetween) LastShot = new Shot(Attack.AmpOverload, ByPlayer: true, now.Time);
        }
        else Rival.Repair(Attack.AmpOverload, 0, 1, Math.Max(now.Time, Rival.HitAt));
    }

    /// <summary>One for each time the player asks, and the newest goes first.</summary>
    private void Send(double time)
    {
        if (Player.Next() is not { } attack) return;
        _sentAt = time;
        Sent++;
        if (Call == _howToSend) Call = null; // they have found out
        var start = time + Duel.BoltSeconds;
        Rival.Hit(new Strike(attack, time, start, start + Weapons.First(weapon => weapon.Attack == attack).Seconds, attack == Attack.BrokenString ? _random.Next(Duel.FretsOn(_level)) : 0) { HitAt = start });
        LastShot = new Shot(attack, ByPlayer: true, time);
    }

    /// <summary>
    /// A boss who is under attack has other things to do, so an attack of the player also holds theirs up. And one thing at a time:
    /// they wait while their trick is busy, or their last attack has not been dealt with.
    /// </summary>
    private bool CanAttack(ShowdownMoment now) =>
        Stand is null && _boss.Attacks is { Count: > 0 } && Rival.Strikes.Count == 0 && Player.Strikes.Count == 0
        && RemainingAt(now.Time) >= WarningSeconds + AttackSeconds + _boss.CalmAtEnd
        && now.Turn is null or { LeavesRoom: true, Darkness: <= 0, Alert: null or { Cue: not (Cue.LightsOut or Cue.Bell or Cue.Silence) } };

    private void LetBossAttack(double time)
    {
        var attack = _boss.Attacks![_attacks++ % _boss.Attacks.Count].Attack;
        _nextAttackAt = time + SecondsBetweenAttacks + Whim * _random.NextDouble();
        var start = time + WarningSeconds;
        var end = start + (attack != Attack.WhammyBar ? SecondsOfAttack[_level] : _wasLeftDead ? DeadSecondsWithoutHelp : DeadSeconds);
        _wasLeftDead |= attack == Attack.WhammyBar; // until they push it
        _attackedAt = time;
        Player.Hit(attack switch
        {
            Attack.BrokenString => new Strike(attack, time, start, double.PositiveInfinity, _random.Next(Duel.FretsOn(_level)), (int)Taps[_level]),
            Attack.WhammyBar => new Strike(attack, time, start, end, Left: (int)Pushes[_level]),
            _ => new Strike(attack, time, start, end),
        });
        LastShot = new Shot(attack, ByPlayer: false, time);
    }

    /// <summary>What the boss's trick does also comes from their side.</summary>
    private void ShowTrick(ShowdownMoment now)
    {
        var cue = now.Turn?.Alert?.Cue;
        if (cue != _cue && cue is Cue.LightsOut or Cue.Bell or Cue.Overtime or Cue.PaidAgain or Cue.Silence) LastShot = new Shot(null, ByPlayer: false, now.Time);
        _cue = cue;
    }

    private void End(DuelResult result, double time)
    {
        Result = result;
        Stand = null;
        IsRattled = false;
        Player.Clear();
        Rival.Clear();
        Say(result == DuelResult.Won ? "The crowd is yours!" : $"{_name} has the crowd!", result == DuelResult.Won, time);
    }

    private void Say(string text, bool isGood, double time, string? detail = null, CallSound? sound = null) => Call = new Call(text, isGood, time, sound ?? (detail is null ? CallSound.News : CallSound.None), detail);
}
