using StageHero.Looks;

namespace StageHero.Shop;

/// <summary>A note in the window of the shop.</summary>
/// <param name="Fret">0 is green.</param>
/// <param name="Kind">0 to strum, 1 without a strum, 2 to tap.</param>
/// <param name="Away">How far it is from the frets, in the measure of the highway.</param>
public readonly record struct ShopNote(int Fret, int Kind, double Away);

/// <summary>
/// The song that plays by itself in the window of the shop, without a sound. Every note is hit. It begins with a long streak and the best that
/// a look has: a lane is in Stage Power at once, for four seconds. After that somebody misses a note, and the streak grows again. Notes are looked at from
/// near, so for them it is slower, and every second hit is in slow motion.
/// </summary>
public sealed class ShopSong
{
    public const int Notes = 10;

    /// <summary>How far the notes come in a second. This is about as fast as in a real song.</summary>
    public const double Speed = 14;

    /// <summary>The same for notes that are seen from near.</summary>
    public const double NearSpeed = 4.8;

    /// <summary>How fast the song is while a hit is in slow motion.</summary>
    public const double Slow = 0.26;

    private const double BeatsASecond = 2, Quick = 1.25;

    /// <summary>What happens when, in seconds of the song: Stage Power begins and ends, somebody misses a note, and all of it begins again.</summary>
    /// <param name="Best">When it is at its best, for a player who has just bought it.</param>
    /// <param name="Grows">How many notes longer the streak gets in a second after the miss. That is quicker than in a real song.</param>
    private sealed record Plan(double On, double Off, double Miss, double End, double NotesASecond, double Speed, (int Fret, int Kind)[] Chart, double Best, double Grows = StageMood.LongStreak / 6.0);

    private static readonly (int Fret, int Kind)[] Usual =
    {
        (0, 0), (1, 1), (2, 0), (3, 0), (4, 0), (3, 1), (2, 2), (1, 2), (0, 0), (2, 0), (1, 0), (3, 1), (4, 1), (2, 0), (-1, 0), (1, 0), (0, 0), (3, 2), (4, 2), (3, 2), (2, 0), (0, 0), (-1, 0), (4, 0),
    };

    // From near only some are seen at once, so these are of as many colours and kinds as can be.
    private static readonly (int Fret, int Kind)[] Near = { (2, 0), (4, 1), (0, 0), (3, 2), (1, 0), (2, 1), (4, 0), (0, 2), (3, 0), (1, 1) };

    private static readonly Plan ForLane = new(2.5, 7.1, 11.5, 19, 3.5, Speed, Usual, 2.5), ForPower = new(1, 9, 13, 12, 3.5, Speed, Usual, 1);
    private static readonly Plan ForNotes = new(8, 11.5, 16, 15, 1.75, NearSpeed, Near, 8), ForGuitar = new(4, 9, 15, 14, 3.5, Speed, Usual, 4);
    private static readonly Plan ForFire = new(99, 99, 0, 12.5, 3.5, Speed, Usual, 8.4, 18); // from the first colour to the last, and then somebody misses a note

    private readonly ShopNote[] _notes = new ShopNote[Notes];
    private Plan _plan = ForLane;
    private double _seconds; // of the song
    private int _hit; // how many places of the chart are over

    /// <param name="pulses">False for a player who does not want pulses and flashes.</param>
    /// <param name="isSimple">See <see cref="StageMood"/>.</param>
    public ShopSong(bool pulses, bool? isSimple = null) => Mood = new StageMood(pulses, isSimple);

    /// <summary>What the effects know about it.</summary>
    public StageMood Mood { get; }

    /// <summary>All notes in Stage Power have the same colour.</summary>
    public bool IsPowerOn { get; private set; }

    /// <summary>The next ones that come. The fret of a place without a note is -1.</summary>
    public ReadOnlySpan<ShopNote> Coming => _notes;

    /// <param name="kind">What the player looks at, or null for a guitar.</param>
    /// <param name="isForPower">Stage Power is on at once, because they have just bought it. A lane always begins like that.</param>
    public void Begin(LookKind? kind, bool isForPower = false)
    {
        Mood.Reset();
        _plan = kind switch { LookKind.Lane => ForLane, LookKind.Power => ForPower, LookKind.Notes => ForNotes, LookKind.Fire => ForFire, _ => ForGuitar };
        (_seconds, _hit) = (0, 0);
        Step(0);
        if (kind == LookKind.Lane) Skip(_plan.On + 0.5); // what comes with Stage Power is on its way already
        else if (isForPower) Skip(_plan.Best);
    }

    /// <summary>Goes on to a time of the song at once, for a still picture.</summary>
    public void Skip(double to)
    {
        while (_seconds < to) Step(Math.Min(1 / 30.0, to - _seconds + 1e-6));
    }

    /// <summary>Call this once a frame.</summary>
    /// <param name="passed">In seconds, since last time.</param>
    public void Move(double passed) => Step(Math.Clamp(passed, 0, 0.1) * Rate());

    /// <summary>For notes, every second hit is slow, from just before it until its light is gone.</summary>
    private double Rate()
    {
        if (_plan != ForNotes) return 1;
        var since = (_seconds * _plan.NotesASecond - 1) % 2; // in notes, since the last one that is slow
        if (since < 0) since += 2;
        var fast = Smooth(0.55, 0.85, since) * Smooth(1.96, 1.80, since);
        return Slow + (Quick - Slow) * fast;
    }

    private void Step(double passed)
    {
        _seconds += passed;
        var inRound = _seconds % _plan.End;
        IsPowerOn = inRound >= _plan.On && inRound < _plan.Off;
        var streak = inRound > _plan.Miss ? (int)((inRound - _plan.Miss) * _plan.Grows) : StageMood.LongStreak;
        Mood.Update(IsPowerOn, _seconds * BeatsASecond, BeatsASecond, streak, _seconds * _plan.Speed, passed, held: Held());

        for (; _hit <= _seconds * _plan.NotesASecond - 1; _hit++) if (At(_hit).Fret is >= 0 and var fret) Mood.Hit(fret);
        for (var i = 0; i < Notes; i++)
        {
            var (fret, kind) = At(_hit + i);
            _notes[i] = new ShopNote(fret, kind, ((_hit + i + 1) / _plan.NotesASecond - _seconds) * _plan.Speed);
        }
    }

    /// <summary>The finger is on the next note a moment before it comes, and until then on the last one.</summary>
    private int Held()
    {
        var next = (int)Math.Ceiling((_seconds + 0.11) * _plan.NotesASecond - 1);
        return next > 0 && At(next - 1).Fret is >= 0 and var fret ? 2 << fret : 0;
    }

    private (int Fret, int Kind) At(int place) => _plan.Chart[place % _plan.Chart.Length];

    /// <summary>From 0 at the first place to 1 at the second one, also if that is smaller.</summary>
    private static double Smooth(double from, double to, double at)
    {
        var part = Math.Clamp((at - from) / (to - from), 0, 1);
        return part * part * (3 - 2 * part);
    }
}
