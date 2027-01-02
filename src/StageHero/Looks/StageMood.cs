namespace StageHero.Looks;

/// <summary>What our effects know about the song: where it is, how it goes, and the last notes that were hit.</summary>
public sealed class StageMood
{
    /// <summary>A streak this long has everything that a lane can show.</summary>
    public const int LongStreak = 80;

    /// <summary>In Stage Power all notes have one colour. This is its number, after those of the five frets.</summary>
    public const int PowerColor = 5;

    /// <summary>For the player who wants it calm. The start of Stage Power is long over then, so there is no wave of light.</summary>
    private const double LongAgo = 60;

    private const double SlowFrame = 1 / 48.0, Patience = 3; // both in seconds

    private readonly PowerClock _clock;
    private readonly bool _isCalm;
    private readonly bool _decides;
    private double _slowFor;
    private int _next;

    /// <param name="pulses">False for effects that do not pulse or flash, and move slowly.</param>
    /// <param name="isSimple">Whether the effects do less work, or null to find out while the song plays.</param>
    public StageMood(bool pulses, bool? isSimple = null) => (_clock, Fire, _isCalm, _decides, IsSimple) = (new PowerClock(pulses), new StreakFire(!pulses), !pulses, isSimple is null, isSimple ?? false);

    public bool IsCalm => _isCalm;

    /// <summary>Seconds, for what moves by itself.</summary>
    public double Clock { get; private set; }

    /// <summary>How far the notes have come, in the measure of the highway.</summary>
    public double Scroll { get; private set; }

    /// <summary>1 on a beat, and then down to 0.</summary>
    public double Pulse { get; private set; }

    /// <summary>How many pulses are over, also parts of one.</summary>
    public double Pulses => _clock.Now.Pulses;

    /// <summary>From 0 to 1 for a long streak. It takes a moment to follow.</summary>
    public double Streak { get; private set; }

    /// <summary>What burns at the frets.</summary>
    public StreakFire Fire { get; }

    /// <summary>From 0 to 1 while Stage Power is on.</summary>
    public double Power => _clock.Now.Strength;

    /// <summary>For how many seconds it has been on.</summary>
    public double Since => _clock.Now.Since + (_isCalm ? LongAgo : 0);

    /// <summary>The computer needs less work. It stays like that until the game is closed, or it would go back and forth.</summary>
    public bool IsSimple { get; private set; }

    /// <summary>For each of the last notes that were hit: the place across, the seconds since then, the number of the colour, and 1 if there was one.</summary>
    public float[] Hits { get; } = new float[EffectShape.Hits * 4];

    /// <summary>For each of them, how far the notes had come when it was hit.</summary>
    public float[] HitScrolls { get; } = new float[EffectShape.Hits];

    /// <summary>Call this once a frame.</summary>
    /// <param name="isPowerOn">Stage Power is on.</param>
    /// <param name="beat">How many beats of the song are over, also parts of one.</param>
    /// <param name="beatsASecond">How fast the song is now.</param>
    /// <param name="streak">How many notes were hit without a miss.</param>
    /// <param name="scroll">How far the notes have come.</param>
    /// <param name="passed">In seconds, since last time.</param>
    /// <param name="isLoading">The song has not started, so it says nothing about the computer if this takes long.</param>
    /// <param name="held">The frets that are held, as the game counts them.</param>
    public void Update(bool isPowerOn, double beat, double beatsASecond, int streak, double scroll, double passed, bool isLoading = false, int held = 0)
    {
        passed = Math.Clamp(passed, 0, 0.1); // also when the song jumps back after a pause, or the computer was busy with something else once
        if (isLoading) _slowFor = 0;
        else _slowFor = passed > SlowFrame ? _slowFor + passed : Math.Max(0, _slowFor - passed);
        if (_decides && _slowFor > Patience) IsSimple = true;

        _clock.Update(isPowerOn, beat, beatsASecond, passed);
        Clock += _isCalm ? passed / 2 : passed;
        Scroll = scroll;
        Pulse = _isCalm ? 0 : Math.Exp(-3.2 * (Pulses - Math.Floor(Pulses)));
        var goal = Math.Clamp((double)streak / LongStreak, 0, 1);
        Streak += (goal - Streak) * (1 - Math.Exp(-passed * (goal < Streak ? 4 : 1.5)));
        for (var i = 1; i < Hits.Length; i += 4) Hits[i] += (float)passed;
        Fire.Update(streak, held, passed);
    }

    /// <summary>The frets of a note, from 0 for green. The game's first bit is an open note, which has no fret, and green is the second.</summary>
    public static IEnumerable<int> FretsOf(int lanes) => Enumerable.Range(0, 5).Where(fret => (lanes & 2 << fret) != 0);

    /// <summary>A note was hit.</summary>
    /// <param name="fret">0 is green.</param>
    public void Hit(int fret)
    {
        var at = _next * 4;
        HitScrolls[_next] = (float)Scroll;
        _next = (_next + 1) % EffectShape.Hits;
        (Hits[at], Hits[at + 1], Hits[at + 2], Hits[at + 3]) = (fret - 2, 0, Power > 0 ? PowerColor : fret, 1);
        Fire.Hit(fret);
    }

    /// <summary>For the next song.</summary>
    public void Reset()
    {
        _clock.Reset();
        Fire.Reset();
        (Clock, Scroll, Pulse, Streak, _slowFor, _next) = (0, 0, 0, 0, 0, 0);
        Array.Clear(Hits, 0, Hits.Length);
        Array.Clear(HitScrolls, 0, HitScrolls.Length);
    }
}
