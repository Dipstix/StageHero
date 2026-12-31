namespace StageHero.Guitar;

/// <summary>A device that somebody can play with, as Windows reports it.</summary>
/// <param name="Id">Another one for each connection.</param>
/// <param name="Kind">The same for each connection of the same device, and for others of the same make.</param>
/// <param name="Route">Which part of Windows reports it. One guitar can come in through two of them, and is then two devices.</param>
public sealed record Gear(int Id, string Kind, string Route);

/// <summary>One of the game's places for players.</summary>
/// <param name="Player">Who has it, or 0 if it is empty.</param>
/// <param name="Gear">What they play with, or null if that is gone.</param>
public readonly record struct Seat(long Player, Gear? Gear);

/// <summary>The buttons that both halves of one guitar have.</summary>
[Flags]
public enum JoinButtons
{
    None = 0,
    Start = 1,
    Select = 2,
    Green = 4,
    Red = 8,
    Yellow = 16,
    Blue = 32,
    Orange = 64,
}

public enum JoinAnswer
{
    /// <summary>The game can deal with it.</summary>
    Yes,

    /// <summary>It is the other half of something that a player has already.</summary>
    No,

    /// <summary><see cref="SeatKeeper.Settle"/> says it soon.</summary>
    Wait,
}

/// <summary>
/// Remembers what each player plays with. If it drops out and comes back, they get it back at once. The game itself waits until
/// somebody presses Start. And when one guitar is two devices, both halves send that press: the first gets the place of the player,
/// and the game would make a new player for the second.
/// </summary>
public sealed class SeatKeeper
{
    /// <summary>How long the two halves of a guitar can be apart with the same press.</summary>
    public const double TwinSeconds = 0.15;

    /// <summary>When the wrong half came back first, this is how long the right one can still take its place. After that the player has most likely chosen something else.</summary>
    public const double SwapSeconds = 10;

    private readonly Place[] _places;
    private readonly HashSet<(int, int)> _twins = new();
    private HashSet<int> _idle = new(); // what nobody played with at the last look
    private (Gear Gear, JoinButtons Held, double Since)? _asks;

    public SeatKeeper(int places) => _places = Enumerable.Range(0, places).Select(_ => new Place()).ToArray();

    /// <summary>Somebody has asked to join, and it is not decided yet.</summary>
    public bool IsAsked => _asks is not null;

    /// <param name="free">Everything that is connected and that no player has.</param>
    /// <returns>Which places get which of those.</returns>
    public IReadOnlyList<(int Place, Gear Gear)> Look(IReadOnlyList<Seat> seats, IReadOnlyList<Gear> free, double now)
    {
        var gives = new List<(int, Gear)>();
        for (var i = 0; i < _places.Length; i++)
        {
            var place = _places[i];
            var seat = i < seats.Count ? seats[i] : default;
            if (seat.Player != place.Player) place.Sit(seat.Player);
            if (seat.Player == 0) continue;
            if (seat.Gear is { } gear && !place.IsWrong(gear, now))
            {
                place.Has(gear);
                continue;
            }

            if (place.Wants is not { } kind) continue; // they never had anything, such as a boss
            place.Lose(_idle);
            if (free.FirstOrDefault(each => each.Kind == kind && !place.Passes.Contains(each.Id) && gives.All(give => give.Item2.Id != each.Id)) is not { } back) continue;
            gives.Add((i, back));
            place.Has(back);
        }

        _idle = free.Select(each => each.Id).Except(gives.Select(give => give.Item2.Id)).ToHashSet();
        return gives;
    }

    /// <summary>Somebody presses Start on a device that no player has, and no player waits for one. So the game would let in someone new.</summary>
    /// <param name="held">What is held down on it, or none if it has no buttons like that.</param>
    /// <param name="seated">What the players have, and what they hold down.</param>
    public JoinAnswer Ask(Gear gear, JoinButtons held, IReadOnlyList<(Gear Gear, JoinButtons Held)> seated, double now)
    {
        var others = seated.Where(each => each.Gear.Route != gear.Route).ToList();
        if (held == JoinButtons.None || others.Count == 0) return JoinAnswer.Yes;
        if (IsTwin(gear, held, others)) return JoinAnswer.No;
        _asks ??= (gear, held, now);
        return JoinAnswer.Wait;
    }

    /// <summary>Call this every frame while <see cref="IsAsked"/>.</summary>
    /// <returns>Who can join now, or null.</returns>
    public Gear? Settle(IReadOnlyList<(Gear Gear, JoinButtons Held)> seated, double now)
    {
        if (_asks is not var (gear, held, since)) return null;
        var isTwin = IsTwin(gear, held, seated.Where(each => each.Gear.Route != gear.Route));
        if (!isTwin && now - since < TwinSeconds) return null;
        _asks = null;
        return isTwin ? null : gear;
    }

    private bool IsTwin(Gear gear, JoinButtons held, IEnumerable<(Gear Gear, JoinButtons Held)> others)
    {
        foreach (var (other, itsHeld) in others)
        {
            if (_twins.Contains((gear.Id, other.Id))) return true;
            if ((itsHeld & held) != held) continue;
            _twins.Add((gear.Id, other.Id));
            return true;
        }

        return false;
    }

    private sealed class Place
    {
        private double? _wrongSince;
        private bool _isLost;

        public long Player { get; private set; }

        /// <summary>The kind of thing that they play with.</summary>
        public string? Wants { get; private set; }

        /// <summary>What was lying there unused already when they lost theirs, so that is not it.</summary>
        public HashSet<int> Passes { get; private set; } = new();

        public void Sit(long player)
        {
            (Player, Wants, _wrongSince, _isLost) = (player, null, null, false);
            Passes = new();
        }

        public void Has(Gear gear)
        {
            (Wants, _wrongSince, _isLost) = (gear.Kind, null, false);
            Passes = new();
        }

        public void Lose(HashSet<int> idle)
        {
            if (_isLost) return;
            _isLost = true;
            Passes = idle;
        }

        /// <summary>They have lost theirs, and the game has just given them something else.</summary>
        public bool IsWrong(Gear gear, double now)
        {
            if (!_isLost || gear.Kind == Wants) return false;
            return now - (_wrongSince ??= now) < SwapSeconds;
        }
    }
}
