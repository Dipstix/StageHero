using StageHero.Careers;
using StageHero.Songs;

namespace StageHero.Play;

/// <summary>What one guitarist can do to the other. A battle phrase gives one of these instead of Stage Power.</summary>
public enum Attack
{
    /// <summary>The notes flicker and the highway shakes.</summary>
    AmpOverload,

    /// <summary>The notes are those of the next difficulty.</summary>
    DifficultyUp,

    /// <summary>Single notes become chords of two, and those get a third note.</summary>
    DoubleNotes,

    /// <summary>The highway is turned around, left to right.</summary>
    LeftyFlip,

    /// <summary>One fret is dead until it is tapped often enough.</summary>
    BrokenString,

    /// <summary>All frets are dead until the whammy bar is pushed often enough.</summary>
    WhammyBar,

    /// <summary>Only the boss has this one, for when nobody has won by the end of the battle. It cannot be stopped.</summary>
    DeathDrain,
}

/// <summary>What one guitarist has done since the start of the song.</summary>
/// <param name="Stray">Strums without a note.</param>
/// <param name="Phrases">Battle phrases that were played without a mistake.</param>
public readonly record struct Tally(int Hit, int Missed, int Stray, int Phrases);

/// <summary>Everything the rules have to know about a moment.</summary>
/// <param name="Time">In the song, in seconds.</param>
/// <param name="Lead">How long a note can be seen before it has to be played.</param>
/// <param name="Fires">The player asks for their next attack, with the button or by tilting the guitar.</param>
/// <param name="Taps">The dead frets that the player has tapped since last time, where green is 0.</param>
/// <param name="Pushes">How often they have pushed the whammy bar.</param>
public readonly record struct DuelMoment(double Time, Tally Player, Tally Rival, double Lead, bool Fires, IReadOnlyCollection<int> Taps, int Pushes);

public enum DuelResult { None, Won, Lost }

/// <summary>An attack on its way to somebody, or doing its work.</summary>
/// <param name="Sent">When it was sent off.</param>
/// <param name="Start">When it hits. Until then it can be seen coming.</param>
/// <param name="End">When it is over by itself, if it ever is.</param>
/// <param name="Lane">The dead fret of a broken string, where green is 0.</param>
/// <param name="Left">How many taps or pushes it still takes, or 0 if only time helps.</param>
public sealed record Strike(Attack Attack, double Sent, double Start, double End, int Lane = 0, int Left = 0)
{
    /// <summary>When it hit, which is again if the same attack comes on top of it.</summary>
    public double HitAt { get; init; } = Sent + Duel.BoltSeconds;

    /// <summary>From when on the notes are other ones, if it changes them. The boss can be confused before that.</summary>
    public double NotesFrom { get; init; } = Start;

    public bool IsOn(double time) => time >= Start && time < End;
}

/// <summary>From when until when somebody's notes are not their usual ones.</summary>
public sealed record NoteChange(Attack Attack, double From, double Until);

/// <summary>One of the two guitarists.</summary>
public sealed class Duellist
{
    /// <summary>How many attacks can wait at the same time.</summary>
    public const int MostHeld = 3;

    private readonly List<Attack> _held = new();
    private readonly List<Strike> _strikes = new();

    /// <summary>The rock meter, from 0 to 1.</summary>
    public double Health { get; internal set; } = 0.5;

    /// <summary>The attacks that wait to be used. The last one is next.</summary>
    public IReadOnlyList<Attack> Held => _held;

    /// <summary>What this one has to deal with now or in a moment.</summary>
    public IReadOnlyList<Strike> Strikes => _strikes;

    /// <summary>Whoever changes the notes takes these out one by one.</summary>
    public Queue<NoteChange> NoteChanges { get; } = new();

    /// <summary>When the newest attack was won.</summary>
    public double WonAt { get; private set; } = double.NegativeInfinity;

    /// <summary>When an attack last hit, or will hit.</summary>
    public double HitAt { get; private set; } = double.NegativeInfinity;

    internal Attack? LastDealt { get; private set; }

    public bool Suffers(Attack attack, double time) => _strikes.Any(strike => strike.Attack == attack && strike.IsOn(time));

    /// <summary>With no room for it, it takes the place of the newest one.</summary>
    internal void Take(Attack attack, double time)
    {
        if (_held.Count == MostHeld) _held.RemoveAt(MostHeld - 1);
        _held.Add(attack);
        LastDealt = attack;
        WonAt = time;
    }

    internal Attack? Next()
    {
        if (_held.Count == 0) return null;
        var attack = _held[^1];
        _held.RemoveAt(_held.Count - 1);
        return attack;
    }

    /// <summary>The same attack again lasts longer, or takes more to repair.</summary>
    internal void Hit(Strike strike)
    {
        HitAt = strike.HitAt;
        var (from, seconds) = (strike.NotesFrom, strike.End - strike.NotesFrom);
        var same = _strikes.FindIndex(each => each.Attack == strike.Attack && each.Lane == strike.Lane);
        if (same < 0) _strikes.Add(strike);
        else
        {
            var old = _strikes[same];
            from = Math.Max(from, old.End);
            _strikes[same] = old with { HitAt = strike.HitAt, End = double.IsInfinity(old.End) ? old.End : from + seconds, Left = old.Left + strike.Left };
        }

        if (strike.Attack is Attack.DoubleNotes or Attack.DifficultyUp) NoteChanges.Enqueue(new(strike.Attack, from, from + seconds));
    }

    internal void Repair(Attack attack, int lane, int times, double time)
    {
        var place = _strikes.FindIndex(strike => strike.Attack == attack && strike.Lane == lane && strike.IsOn(time));
        if (place < 0 || times == 0) return;
        var left = _strikes[place].Left - times;
        if (left <= 0) _strikes.RemoveAt(place);
        else _strikes[place] = _strikes[place] with { Left = left };
    }

    internal void Clear() => _strikes.Clear();

    internal void Forget(double time) => _strikes.RemoveAll(strike => time >= strike.End);
}

/// <summary>What is heard with a call. The game or the attack itself makes enough noise with some.</summary>
public enum CallSound { None, News, Crowd, DeathDrain, Loaded, LastCall }

/// <summary>A few words about something that has just happened.</summary>
/// <param name="IsGood">It is good for the player.</param>
/// <param name="Detail">A second line, which takes longer to read.</param>
public sealed record Call(string Text, bool IsGood, double At, CallSound Sound = CallSound.News, string? Detail = null);

/// <summary>An attack was sent off. A bolt of lightning and the sign of the attack say so, and no words.</summary>
/// <param name="Attack">Or null for the trick of a boss, which has its own sound and light.</param>
public sealed record Shot(Attack? Attack, bool ByPlayer, double At);

/// <summary>
/// The rules of a boss battle in Guitar Hero III, with its numbers. Both play their half of the song. A battle phrase gives
/// an attack, up to three can wait, and tilting the guitar or the Stage Power button sends the newest one off. Whoever's
/// rock meter is empty has lost, but the player gets a <see cref="LastStand"/> first. If both are still standing near the end of the song, the boss wins with Death Drain.
/// </summary>
public sealed class Duel
{
    /// <summary>How long the bolt of an attack takes to get to the other side.</summary>
    public const double BoltSeconds = 8 / 60.0; // the original counts frames

    private const double LastCall = 30;
    private const double BossWaits = 100 / 60.0;
    private const double DrainPace = 0.1;
    private const double BackTo = 0.35; // just out of the red
    private const double LongestRewind = 3; // after a pause the game goes back 2.5 seconds
    private const double SecondsUntilSeen = 0.6; // so that nothing changes about a note that is just being played
    private const double MoreSlips = 1.2; // than the original's, so that an attack does more to the boss

    private static readonly ByLevel PlayerGain = new(0.0145, 0.01, 0.00875, 0.0075);
    private static readonly ByLevel PlayerLoss = new(0.02, 0.01, 0.01335, 0.0187);
    // The player needs half as many as in the original. The boss still needs all of them, or the player's attacks would do less.
    private static readonly ByLevel PlayerTaps = new(3, 4, 5, 6);
    private static readonly ByLevel PlayerPushes = new(2, 2, 3, 3);
    private static readonly ByLevel BossTaps = new(6, 8, 10, 12);
    private static readonly ByLevel BossPushes = new(3, 4, 5, 6);

    private readonly Rival _boss;
    private readonly Level _level;
    private readonly Random _random;
    private DuelMoment? _last;
    private readonly List<int> _taps = new();
    private int _pushes;
    private readonly PowerRequest _request = new();
    private double _bossFiresAt = double.PositiveInfinity;
    private double _bossTapsAt;
    private double _bossPushesAt;
    private Call? _warning;
    private bool _mayStand = true;
    private double _calmUntil = double.NegativeInfinity;

    public Duel(Rival boss, Level level, int seed)
    {
        _boss = boss;
        _level = level;
        _random = new Random(seed);
    }

    public Duellist Player { get; } = new();

    public Duellist Rival { get; } = new();

    public DuelResult Result { get; private set; }

    public Call? Call { get; private set; }

    public Shot? LastShot { get; private set; }

    /// <summary>The player's rock meter is empty, and this is their way back.</summary>
    public LastStand? Stand { get; private set; }

    /// <summary>A battle can be over halfway through the song, so its stars are for how much of the rock meter is left.</summary>
    public int Stars => Player.Health switch { > 0.9 => 5, > 0.5 => 4, _ => 3 };

    /// <summary>The battle is over but the song is not, so the notes go on counting: the player goes on after a loss, or has the last part to themselves.</summary>
    public static bool PlaysOn(DuelResult result, bool inLastPart) => inLastPart || result == DuelResult.Lost;

    /// <summary>Death Drain has come, so the player can only watch.</summary>
    public bool IsDraining => Player.Strikes.Any(strike => strike.Attack == Attack.DeathDrain);

    /// <summary>Seconds until Death Drain.</summary>
    public double RemainingAt(double time) => Math.Max(0, _boss.DrainAt - time);

    public static string NameOf(Attack attack) => attack switch
    {
        Attack.AmpOverload => "Amp overload",
        Attack.DifficultyUp => "Difficulty up",
        Attack.DoubleNotes => "Double notes",
        Attack.LeftyFlip => "Lefty flip",
        Attack.BrokenString => "Broken string",
        Attack.WhammyBar => "Whammy bar",
        _ => "Death drain",
    };

    /// <summary>Whoever is hit by it has to play something else than the song has, or on other frets than they see.</summary>
    public static bool ChangesNotes(Attack attack) => attack is Attack.DifficultyUp or Attack.DoubleNotes or Attack.LeftyFlip;

    /// <summary>How many frets the notes of a difficulty use.</summary>
    public static int FretsOn(Level level) => level switch { Level.Easy => 3, Level.Medium => 4, _ => 5 };

    /// <summary>Follows the song. Call this every frame, and not while it is paused.</summary>
    public void Update(DuelMoment now)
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
            Say($"Knock out {_boss.Name}!", true, now.Time, CallSound.None, "Finish a Stage Power phrase to win an attack. Tilt or press Stage Power to send it!");
            return;
        }

        // What the player does during the way back below counts once the song is where it was.
        if (now.Fires) _request.Ask(Math.Max(now.Time, last.Time));
        _taps.AddRange(now.Taps);
        _pushes += now.Pushes;

        // After a pause nothing happens until the song is back where it was. What is counted then was counted before.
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
        var isDraining = now.Time >= _boss.DrainAt;
        if (Stand is null) Play(Player, last.Player, now.Player, PlayerGain[_level], PlayerLoss[_level], now.Time);
        Play(Rival, last.Rival, now.Rival, _boss.Gain[_level], _boss.Loss[_level], now.Time);

        for (var i = last.Player.Phrases; i < now.Player.Phrases; i++) Win(Player, now.Time);
        for (var i = last.Rival.Phrases; i < now.Rival.Phrases; i++) Win(Rival, now.Time);

        foreach (var lane in _taps) Player.Repair(Attack.BrokenString, lane, 1, now.Time);
        Player.Repair(Attack.WhammyBar, 0, _pushes, now.Time);
        _taps.Clear();
        _pushes = 0;
        LetBossRepair(now.Time);
        Player.Forget(now.Time);
        Rival.Forget(now.Time);

        if (_request.Take(now.Time, canSend: Player.Held.Count > 0 && !isDraining)) Fire(Player, Rival, now);
        while (!isDraining && Stand is null && now.Time >= _calmUntil && (Rival.Held.Count > 1 || (Rival.Held.Count == 1 && now.Time >= _bossFiresAt))) Fire(Rival, Player, now);

        if (_warning is null && !isDraining && RemainingAt(now.Time) <= LastCall)
        {
            Say($"{LastCall:0} seconds left!", false, now.Time, CallSound.LastCall, "Win now, or Death Drain ends it.");
            _warning = Call;
        }

        if (isDraining) DrainAll(now.Time, now.Time - last.Time);
        if (Stand is { } stand && !isDraining)
        {
            if (Rival.Health <= 0) End(DuelResult.Won, now.Time);
            else if (stand.Follow(now.Player.Hit - last.Player.Hit, SlipsBetween(last.Player, now.Player), now.Time) is { } isUp) EndStand(isUp, now.Time);
        }
        else if (Player.Health <= 0 && _mayStand && !isDraining && Rival.Health > 0) BeginStand(now.Time);
        else if (Player.Health <= 0) End(DuelResult.Lost, now.Time);
        else if (Rival.Health <= 0) End(DuelResult.Won, now.Time);
        else _mayStand |= Player.Health >= LastStand.EarnedAt;
    }

    /// <summary>Whether the boss gets the next note wrong. They only do that under attack. Ask once for each note.</summary>
    /// <param name="lanes">The frets of the note, where green is 1 and orange is 16.</param>
    public bool BossMisses(double time, int lanes)
    {
        var frets = Math.Max(1, System.Numerics.BitOperations.PopCount((uint)lanes));
        foreach (var strike in Rival.Strikes.Where(strike => strike.IsOn(time)))
        {
            var chance = strike.Attack switch
            {
                Attack.WhammyBar => 1,
                Attack.BrokenString when (lanes & 1 << strike.Lane) != 0 => 1,
                Attack.BrokenString => strike.Left >= 3 ? _boss.SlipsOnBrokenString[_level] * MoreSlips : 0,
                _ => _boss.Slips[_level] * MoreSlips,
            };
            for (var i = 0; i < frets; i++) if (_random.NextDouble() < chance) return true; // any fret can go wrong, and chords have more of them
        }

        return false;
    }

    /// <summary>The note that double notes makes out of this one. A chord of three or more is hard enough and stays as it is.</summary>
    /// <param name="lanes">The frets of the note, where green is 1 and orange is 16. An open note is 0 and stays as it is.</param>
    /// <param name="count">How many frets this difficulty uses. A note can still have others, and those have rules of their own.</param>
    public static int Double(int lanes, int count)
    {
        const int g = 1, r = 2, y = 4, b = 8, o = 16;
        return lanes switch
        {
            g => g | r,
            r => r | y,
            y => count == 3 ? r | y : y | b,
            b => count switch { 3 => b, 4 => y | b, _ => b | o },
            o => count == 5 ? y | o : o,
            g | r => g | r | y,
            g | y => count == 3 ? g | r | y : g | y | b,
            r | y => count == 3 ? g | r | y : r | y | b,
            g | b => g | r | b,
            r | b => count == 4 ? r | y | b : r | b | o,
            y | b => count == 4 ? r | y | b : y | b | o,
            r | o => r | b | o,
            y | o => r | y | o,
            b | o => y | b | o,
            _ => lanes,
        };
    }

    /// <summary>They get their frets back at once. Notes that an attack has already changed stay as they are.</summary>
    private void BeginStand(double time)
    {
        _mayStand = false;
        Player.Health = 0;
        Player.Clear();
        Stand = new LastStand(_level, time);
        Say("Last stand!", false, time, CallSound.Crowd, Stand.Rule);
    }

    private void EndStand(bool isUp, double time)
    {
        if (!isUp)
        {
            End(DuelResult.Lost, time);
            return;
        }

        Stand = null;
        Player.Health = BackTo;
        _calmUntil = time + LastStand.CalmSeconds;
        Say("You're back!", true, time, CallSound.Crowd);
    }

    private static int SlipsBetween(Tally before, Tally after) => Math.Max(0, after.Missed - before.Missed) + Math.Max(0, after.Stray - before.Stray);

    private void Play(Duellist who, Tally before, Tally after, double gain, double loss, double time)
    {
        var slips = SlipsBetween(before, after);
        who.Health = Math.Min(1, who.Health + Math.Max(0, after.Hit - before.Hit) * gain * Weight(who));
        for (var i = 0; i < slips && !IsSpared(who, time); i++) who.Health -= loss * Weight(who);
    }

    /// <summary>For the player everything counts more in the red and less in the green.</summary>
    private double Weight(Duellist who) => who == Rival ? 1 : who.Health switch { <= 1 / 3.0 => 1.35, >= 2 / 3.0 => 0.85, _ => 1 };

    /// <summary>On the lower difficulties nobody can lose at the start of the song.</summary>
    private bool IsSpared(Duellist who, double time) =>
        who.Health <= 0.25 && time < _boss.DrainAt * _level switch { Level.Easy => 0.2, Level.Medium => 0.1, _ => 0 };

    private void Win(Duellist winner, double time)
    {
        // Never the same twice in a row, nor the same as the one it will wait next to. On Expert there is no difficulty to go up to.
        Attack? neighbour = winner.Held.Count == 0 ? null : winner.Held[Math.Min(winner.Held.Count, Duellist.MostHeld - 1) - 1];
        var all = _boss.Attacks.Where(prize => (prize != Attack.DifficultyUp || _level != Level.Expert) && (winner == Player || _boss.Sends(prize))).ToList();
        var prizes = all.Where(prize => prize != winner.LastDealt && prize != neighbour).ToList();
        if (prizes.Count == 0) prizes = all.Where(prize => prize != winner.LastDealt).ToList(); // a boss who keeps the notes can have only two
        if (prizes.Count == 0) prizes = all; // or the player has left them only one
        if (prizes.Count == 0) return; // or none
        var prize = prizes[_random.Next(prizes.Count)];
        winner.Take(prize, time);
        if (winner == Player) Say($"Tilt for {NameOf(prize).ToLowerInvariant()}!", true, time);
        else _bossFiresAt = time + BossWaits;
    }

    private void Fire(Duellist from, Duellist at, DuelMoment now)
    {
        if (from.Next() is not { } attack) return;
        var byPlayer = from == Player;

        // For the player new notes come in at the far end, and the ones that can be seen already stay as they are. The boss does not
        // have to read them, so there it is a moment after the bolt. Only the notes of another difficulty cannot come sooner.
        var changesNotes = attack is Attack.DoubleNotes or Attack.DifficultyUp;
        var newNotes = now.Time + (byPlayer && attack == Attack.DoubleNotes ? SecondsUntilSeen : Math.Max(BoltSeconds, now.Lead));
        var start = !changesNotes ? now.Time + BoltSeconds : byPlayer ? Math.Min(newNotes, now.Time + SecondsUntilSeen) : newNotes;
        at.Hit(attack switch
        {
            Attack.BrokenString => new Strike(attack, now.Time, start, double.PositiveInfinity, LaneToBreak(at), (int)(byPlayer ? BossTaps : PlayerTaps)[_level]),
            Attack.WhammyBar => new Strike(attack, now.Time, start, double.PositiveInfinity, Left: (int)(byPlayer ? BossPushes : PlayerPushes)[_level]),
            Attack.AmpOverload => new Strike(attack, now.Time, start, start + 7.5),
            Attack.DoubleNotes or Attack.DifficultyUp => new Strike(attack, now.Time, start, newNotes + 5) { NotesFrom = newNotes },
            _ => new Strike(attack, now.Time, start, start + 5),
        });
        if (at == Rival && attack == Attack.BrokenString) _bossTapsAt = Math.Max(_bossTapsAt, start);
        if (at == Rival && attack == Attack.WhammyBar) _bossPushesAt = Math.Max(_bossPushesAt, start);
        LastShot = new Shot(attack, byPlayer, now.Time);
        if (byPlayer && Call != _warning) Call = null; // the player has done what it said
    }

    /// <summary>Any string that is still whole. If all are broken, one of them gets worse.</summary>
    private int LaneToBreak(Duellist at)
    {
        var all = Enumerable.Range(0, FretsOn(_level)).ToList();
        var whole = all.Except(at.Strikes.Where(strike => strike.Attack == Attack.BrokenString).Select(strike => strike.Lane)).ToList();
        var lanes = whole.Count > 0 ? whole : all;
        return lanes[_random.Next(lanes.Count)];
    }

    /// <summary>The boss taps and pushes at a steady pace, one string after the other.</summary>
    private void LetBossRepair(double time)
    {
        if (time >= _bossPushesAt && Rival.Suffers(Attack.WhammyBar, time))
        {
            Rival.Repair(Attack.WhammyBar, 0, 1, time);
            _bossPushesAt = time + _boss.PushSeconds[_level];
        }

        if (time >= _bossTapsAt && Rival.Strikes.FirstOrDefault(strike => strike.Attack == Attack.BrokenString && strike.IsOn(time)) is { } broken)
        {
            Rival.Repair(Attack.BrokenString, broken.Lane, 1, time);
            _bossTapsAt = time + _boss.TapSeconds[_level];
        }
    }

    /// <summary>As if the player missed ten notes a second.</summary>
    private void DrainAll(double time, double elapsed)
    {
        if (!Player.Suffers(Attack.DeathDrain, time))
        {
            Player.Hit(new Strike(Attack.DeathDrain, time, time, double.PositiveInfinity) { HitAt = time });
            Say("Death drain!", false, time, CallSound.DeathDrain);
        }

        Player.Health -= elapsed / DrainPace * PlayerLoss[_level] * Weight(Player);
    }

    /// <summary>The song is over before anybody has won, so the boss has.</summary>
    public void RunOut()
    {
        if (Result == DuelResult.None) End(DuelResult.Lost, _last?.Time ?? 0);
    }

    private void End(DuelResult result, double time)
    {
        Result = result;
        Stand = null;
        Player.Health = Math.Max(0, Player.Health);
        Rival.Health = Math.Max(0, Rival.Health);
        Say(result == DuelResult.Won ? "You rock!" : $"{_boss.Name} rocks!", result == DuelResult.Won, time);
    }

    private void Say(string text, bool isGood, double time, CallSound sound = CallSound.News, string? detail = null) => Call = new Call(text, isGood, time, sound, detail);
}
