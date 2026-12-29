using StageHero.Careers;
using StageHero.Songs;

namespace StageHero.Play;

/// <summary>How the player is doing at some moment.</summary>
/// <param name="Played">How many notes have been hit or missed.</param>
/// <param name="Left">How many notes are still to come.</param>
/// <param name="Streak">How many notes were hit in a row.</param>
/// <param name="PowerIsReady">There is enough Stage Power to use it, or an attack to send.</param>
/// <param name="PowerIsOn">Stage Power is being used now.</param>
/// <param name="IsUnderAttack">The boss has just sent them something, or it is not dealt with yet.</param>
public readonly record struct Playing(int Played, int Left, int Streak, bool PowerIsReady, bool PowerIsOn, bool IsUnderAttack = false);

public enum Cue
{
    LightsOut,
    Bell,
    Safe,
    PowerLost,
    Overtime,
    PaidAgain,
    CrowdWon,
    Silence,
    LightBack,
    LightBackForGood,
}

/// <summary>What the boss tells the player next to the stage.</summary>
/// <param name="Age">For how many seconds it has been there.</param>
/// <param name="Seconds">How long it stays.</param>
public sealed record Announcement(string Title, string Detail, double Age = 1, double Seconds = 2);

/// <summary>What something is about, and so where it lights up.</summary>
public enum Side
{
    /// <summary>The notes, between both edges of the highway.</summary>
    Both,

    /// <summary>The crowd meter.</summary>
    Crowd,

    /// <summary>The Stage Power meter.</summary>
    Power,
}

/// <summary>Something happens now. The player hears it and sees a glow, and only reads something if they have to act.</summary>
/// <param name="Count">The seconds that are left to do something about it.</param>
public sealed record Alert(Cue Cue, double Age, double Seconds, int? Count = null)
{
    public bool IsGood => Cue is Cue.Safe or Cue.CrowdWon or Cue.LightBack or Cue.LightBackForGood;

    public Side Side => Cue switch
    {
        Cue.Bell or Cue.Safe or Cue.PowerLost => Side.Power,
        Cue.Overtime or Cue.PaidAgain or Cue.CrowdWon => Side.Crowd,
        _ => Side.Both,
    };
}

public enum SignKind
{
    /// <summary>The player works towards something.</summary>
    Goal,

    /// <summary>The player has just done that.</summary>
    Done,

    /// <summary>Something runs out.</summary>
    Countdown,
}

/// <summary>What the player has to keep an eye on, below the stars.</summary>
/// <param name="Status">How it is going, or empty if there is nothing to count.</param>
/// <param name="Part">The same as a part of the whole, from 0 to 1.</param>
public sealed record Sign(string Name, string Status, double Part = 0, SignKind Kind = SignKind.Goal);

/// <summary>Everything the boss does at some moment.</summary>
/// <param name="Rule">What to show while the player has paused.</param>
/// <param name="Darkness">How dark the room and the far part of the note highway are, from 0 to 1.</param>
/// <param name="CrowdPerHit">How much of the usual a hit pleases the crowd.</param>
/// <param name="CrowdPerSlip">How much of the usual a miss or a stray strum upsets the crowd.</param>
/// <param name="CrowdLoss">The part of the crowd meter that is lost now.</param>
/// <param name="PowerLoss">The part of the player's Stage Power that is lost now.</param>
/// <param name="LeavesRoom">An attack of the boss would be over before the trick asks for all of the player's attention.</param>
public sealed record BossTurn(
    Announcement? Announcement, Alert? Alert, Sign Sign, Announcement Rule, double Darkness = 0,
    double CrowdPerHit = 1, double CrowdPerSlip = 1, double CrowdLoss = 0, double PowerLoss = 0, bool LeavesRoom = true);

/// <summary>The rules of a boss's song. When things happen follows from the time in the song, except the bell, which waits for the player.</summary>
public sealed class BossFight
{
    private const double IntroSeconds = 6;
    private const double IntroSecondsOfRounds = 3; // the first round is called right after it
    private const double AlertSeconds = 1.5;
    private const double RoundCallSeconds = 4; // before the round, so that the player can read it first

    private const double FirstBlackout = 16;
    private const double WarningSeconds = 1.5;
    private const double BlackoutSeconds = 4;
    private const double FirstBlackoutOfRound = 7; // the crowd is paid every 30 seconds, and with 15 between blackouts that is never in the dark

    private const double RoomForAttack = Showdown.WarningSeconds + Showdown.AttackSeconds;

    private const double SecondsBetweenBells = 30;
    private const double FirstBell = 16;
    private const double BellSeconds = 6;

    private const double SecondsBetweenShifts = 30;
    private const double FirstShift = 20;
    private const double ShiftSeconds = 10;

    private const double SecondsBetweenPayments = 30;
    private const double CrowdLossPerSecond = 0.01;
    private const double LastPaymentBefore = 10; // there has to be time to win the crowd back

    private const double LastStandSeconds = 40;
    private const double LightBetweenSilences = 5;
    private const double ShortestSecondSilence = 10;
    private const double DarkUntil = 0.8; // the light only starts to come back when this part of the streak is there

    /// <summary>After a pause the game goes back 2.5 seconds. Anything longer is a part that is practised again.</summary>
    private const double LongestRewind = 3;

    private readonly Boss _boss;
    private readonly Level _level;
    private readonly IReadOnlyList<Round> _rounds;
    private readonly double _introSeconds;

    private double _time = double.NegativeInfinity;
    private bool _startsAgain;
    private Round? _round;
    private Challenge? _challenge;
    private int _payDay;
    private double _darkness;
    private double _nextBell;
    private double? _bell;
    private double? _nextSilence;
    private bool _isOnlySilence;
    private BossTurn? _turn;
    private (Cue Cue, double At)? _alert;

    /// <param name="lastNoteAt">When the last note is over, in seconds from the start of the song.</param>
    /// <param name="isKnown">The player has been told what the boss does, just now or before they lost to them.</param>
    public BossFight(Boss boss, double lastNoteAt, bool isKnown = false, Level level = Level.Hard)
    {
        (_boss, _level) = (boss, level);
        _rounds = RoundsOf(boss.Gimmick, lastNoteAt);
        _introSeconds = isKnown ? 0 : _rounds.Count > 1 ? IntroSecondsOfRounds : IntroSeconds;
    }

    public BossTurn Update(double time, Playing player)
    {
        // After a pause nothing happens until the song is back where it was. A longer way back is also gone in small steps.
        _startsAgain = time < _time - LongestRewind || (_startsAgain && time <= _time);
        if (_startsAgain) Forget();
        else if (time < _time && _turn is not null) return _turn with { CrowdLoss = 0, PowerLoss = 0 };

        var elapsed = Math.Clamp(time - _time, 0, 0.1);
        _time = time;

        var round = _rounds.Last(each => time >= each.Start || each.Start == 0);
        if (round != _round)
        {
            _round = round;
            _payDay = 0;
            _bell = null;
            _nextBell = round.Start + FirstBell;
            _nextSilence = null;
            _challenge = round.Gimmick.Trick switch
            {
                Trick.PaidCrowd => new Challenge((int)Gimmick.NotesForCrowd[_level], player.Streak),
                Trick.Silence => new Challenge(Gimmick.NotesForLight(player.Left / 3), player.Streak),
                _ => null,
            };
            if (round.Gimmick.Trick == Trick.Silence) Raise(Cue.Silence);
        }

        var hasWon = _challenge is { IsWon: true };
        _challenge?.Follow(player.Streak);
        var wins = !hasWon && _challenge is { IsWon: true };

        var turn = new BossTurn(
            AnnouncementAt(time), null, new Sign(round.Gimmick.Name, ""), time < _introSeconds ? RuleOf(_boss.Gimmick) : RuleOf(round.Gimmick));
        turn = round.Gimmick.Trick switch
        {
            Trick.LastCall => RingBell(turn, time, round, player),
            Trick.PaidCrowd => PayCrowd(turn, time, round, elapsed, wins, player),
            Trick.Silence => GoSilent(turn, time, round, elapsed, wins, player),
            Trick.AllStrums or Trick.Overtime => CallShift(turn, time, round),
            _ => turn,
        };
        if (round.SecondsBetweenBlackouts > 0) turn = CutLights(turn, time, round);

        if (turn.Alert is null && _alert is { } alert && time >= alert.At && time - alert.At < AlertSeconds) turn = turn with { Alert = new(alert.Cue, time - alert.At, AlertSeconds) };
        return _turn = turn;
    }

    private static IReadOnlyList<Round> RoundsOf(Gimmick gimmick, double end)
    {
        if (gimmick.Trick != Trick.Rounds) return new[] { new Round(gimmick, 0, end, gimmick.Trick == Trick.LightsOut ? 18 : 0) };

        var lastStand = end - Math.Min(LastStandSeconds, end / 4);
        return new[]
        {
            new Round(Story.GimmickOf(Trick.LightsOut), 0, lastStand / 3, 18),
            new Round(Story.GimmickOf(Trick.LastCall), lastStand / 3, lastStand * 2 / 3),
            new Round(Story.CrowdInTheDark, lastStand * 2 / 3, lastStand, 15),
            new Round(Story.LastStand, lastStand, end),
        };
    }

    /// <summary>Who the boss is and what they do. Later rounds are announced just before they start.</summary>
    private Announcement? AnnouncementAt(double time)
    {
        if (time < 0) return null;
        if (time < _introSeconds) return new(_boss.Gimmick.Name, _boss.Gimmick.Rule, time, _introSeconds);
        if (_rounds.Count == 1) return null;

        foreach (var round in _rounds)
        {
            var age = time - (round.Start > 0 ? round.Start - RoundCallSeconds : _introSeconds);
            if (age is >= 0 and < RoundCallSeconds) return RuleOf(round.Gimmick) with { Age = age, Seconds = RoundCallSeconds };
        }

        return null;
    }

    private static Announcement RuleOf(Gimmick gimmick) => new(gimmick.Name, gimmick.Rule);

    /// <summary>The lights only go out after a warning, and only if they are back on before the round is over.</summary>
    private BossTurn CutLights(BossTurn turn, double time, Round round)
    {
        var first = round.Start == 0 ? FirstBlackout : round.Start + FirstBlackoutOfRound;
        var number = Math.Floor((time - first + WarningSeconds) / round.SecondsBetweenBlackouts);
        var since = time - first - number * round.SecondsBetweenBlackouts;
        if (since > round.SecondsBetweenBlackouts - WarningSeconds - RoomForAttack) turn = turn with { LeavesRoom = false };
        if (number < 0 || since >= BlackoutSeconds || time - since + BlackoutSeconds > round.End) return turn;

        // What happens in the meantime waits for the light. What happened before is old by then.
        if (_alert is { } alert) _alert = alert.At >= time - since - WarningSeconds ? alert with { At = time - since + BlackoutSeconds } : null;
        if (since < 0) return turn with { Alert = new(Cue.LightsOut, since + WarningSeconds, WarningSeconds), LeavesRoom = false };

        // The light flickers once before it goes, and then comes back slowly.
        var darkness = since switch { < 0.1 => 0.8, < 0.25 => 0.25, _ => Math.Clamp((BlackoutSeconds - since) / 0.3, 0, 1) };
        return turn with { Darkness = darkness };
    }

    /// <summary>The bell waits until the player has something to lose, and can do something about it.</summary>
    private BossTurn RingBell(BossTurn turn, double time, Round round, Playing player)
    {
        if (_bell is null && time >= _nextBell && time + BellSeconds <= round.End && player is { PowerIsReady: true, PowerIsOn: false, IsUnderAttack: false })
        {
            _bell = time;
            _nextBell = time + SecondsBetweenBells;
        }

        if (_bell is not { } bell) return turn;
        var since = time - bell;
        if (player.PowerIsOn)
        {
            _bell = null;
            Raise(Cue.Safe);
            return turn;
        }

        if (since < BellSeconds) return turn with { Alert = new(Cue.Bell, since, BellSeconds, (int)Math.Ceiling(BellSeconds - since)) };

        _bell = null;
        Raise(Cue.PowerLost);
        return turn with { PowerLoss = 0.5 };
    }

    /// <summary>When the crowd is paid again it takes more to win it back. Nobody pays a crowd that is still booing.</summary>
    private BossTurn PayCrowd(BossTurn turn, double time, Round round, double elapsed, bool wins, Playing player)
    {
        if (wins) Raise(Cue.CrowdWon);

        var payDay = (int)((time - round.Start) / SecondsBetweenPayments);
        if (payDay != _payDay && _challenge!.IsWon && round.End - time > LastPaymentBefore)
        {
            _challenge = new Challenge((int)Gimmick.NotesForPaidAgain[_level], player.Streak);
            Raise(Cue.PaidAgain);
        }

        _payDay = payDay;

        if (_challenge!.IsWon) return turn with { Sign = JustWon(turn.Sign) };
        var loses = player is { Played: > 0, PowerIsOn: false };
        return turn with { Sign = Counting(turn.Sign), CrowdPerHit = 0.5, CrowdLoss = loses ? elapsed * CrowdLossPerSecond : 0 };
    }

    /// <summary>The dark comes back once, if there is enough of the song left.</summary>
    private BossTurn GoSilent(BossTurn turn, double time, Round round, double elapsed, bool wins, Playing player)
    {
        if (wins)
        {
            var isLast = _nextSilence is not null || round.End - time < LightBetweenSilences + ShortestSecondSilence;
            _isOnlySilence = isLast && _nextSilence is null;
            _nextSilence ??= isLast ? double.PositiveInfinity : time + LightBetweenSilences;
            Raise(isLast ? Cue.LightBackForGood : Cue.LightBack);
        }
        else if (_challenge!.IsWon && time >= _nextSilence)
        {
            _nextSilence = double.PositiveInfinity;
            _challenge = new Challenge(Gimmick.NotesForLight(player.Left / 2), player.Streak);
            Raise(Cue.Silence);
        }

        var target = _challenge!.IsWon ? 0 : Math.Min(1, (1 - _challenge.Done / (double)_challenge.Needed) / (1 - DarkUntil));
        _darkness += Math.Clamp(target - _darkness, -2 * elapsed, 2 * elapsed);
        var sign = double.IsPositiveInfinity(_nextSilence ?? 0) && !_isOnlySilence ? turn.Sign with { Name = "Silence again" } : turn.Sign;
        return turn with { Darkness = _darkness, Sign = _challenge.IsWon ? JustWon(sign) : Counting(sign) };
    }

    /// <summary>Overtime comes every so often, and then a good player gains as much as a bad one loses.</summary>
    private static BossTurn CallShift(BossTurn turn, double time, Round round)
    {
        var number = Math.Floor((time - FirstShift) / SecondsBetweenShifts);
        var since = time - FirstShift - number * SecondsBetweenShifts;
        if (number < 0 || since >= ShiftSeconds || time - since + ShiftSeconds > round.End) return turn;

        return turn with
        {
            CrowdPerHit = 2, CrowdPerSlip = 2,
            Sign = turn.Sign with { Status = $"{Math.Ceiling(ShiftSeconds - since)}", Part = 1 - since / ShiftSeconds, Kind = SignKind.Countdown },
            Alert = since < AlertSeconds ? new(Cue.Overtime, since, AlertSeconds) : null,
        };
    }

    private Sign Counting(Sign sign) => sign with { Status = $"{_challenge!.Done} / {_challenge.Needed}", Part = _challenge.Done / (double)_challenge.Needed };

    /// <summary>What was counted stays for a moment once it is done.</summary>
    private Sign JustWon(Sign sign) =>
        _alert is { Cue: Cue.CrowdWon or Cue.LightBack or Cue.LightBackForGood } alert && _time - alert.At < AlertSeconds
            ? sign with { Status = $"{_challenge!.Needed} / {_challenge.Needed}", Part = 1, Kind = SignKind.Done } : sign;

    private void Raise(Cue cue) => _alert = (cue, _time);

    private void Forget()
    {
        _turn = null;
        _round = null;
        _alert = null;
        _darkness = 0;
    }

    /// <param name="SecondsBetweenBlackouts">Or 0 if the lights stay on.</param>
    private sealed record Round(Gimmick Gimmick, double Start, double End, double SecondsBetweenBlackouts = 0);

    /// <summary>The player has to hit some notes in a row, starting now. Once that is done it stays done.</summary>
    private sealed class Challenge
    {
        private int _from;
        private int _streak;

        public Challenge(int needed, int streak)
        {
            Needed = needed;
            _from = _streak = streak;
        }

        public int Needed { get; }

        public int Done => _streak - _from;

        public bool IsWon { get; private set; }

        public void Follow(int streak)
        {
            if (streak < _streak) _from = 0;
            _streak = streak;
            IsWon |= Done >= Needed;
        }
    }
}
