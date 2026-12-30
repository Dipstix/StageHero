namespace StageHero.Shop;

/// <summary>
/// The moment after the player has bought something: a stamp comes down on its picture, what it cost rises from its row, and the number of
/// the tip jar gets larger and counts down to what is left.
/// </summary>
public sealed class SaleMoment
{
    /// <summary>How long it takes, in seconds: until the stamp is down, until what it cost has risen, until the money is counted, and all of it.</summary>
    public const double Falls = 0.16, Rises = 0.5, Counts = 1.2, Lasts = 2.5;

    private const double Grows = 0.1, Shrinks = 0.3; // the number of the jar, before and after it counts

    private readonly bool _moves;
    private string? _id;
    private int _before;
    private double _at;

    /// <param name="moves">False for a player who does not want pulses and flashes. The stamp is just there then, and so is what is left.</param>
    public SaleMoment(bool moves) => _moves = moves;

    /// <param name="before">What was in the tip jar.</param>
    public void Begin(string id, int before, double now) => (_id, _before, _at) = (id, before, now);

    public void End() => _id = null;

    /// <summary>It has the stamp.</summary>
    public bool Has(string id, double now) => _id == id && now - _at < Lasts;

    /// <summary>How large the stamp is, from far above the page to 1 when it is on it.</summary>
    public float Size(double now) => _moves ? (float)(1 + 1.4 * Math.Pow(1 - Math.Clamp((now - _at) / Falls, 0, 1), 2)) : 1;

    /// <summary>How much of the stamp there is, from 0 to 1. It fades at the end.</summary>
    public float Strength(double now)
    {
        var fades = (float)Math.Clamp((Lasts - (now - _at)) / 0.5, 0, 1);
        return _moves ? fades * (float)Math.Clamp((now - _at) / Falls + 0.2, 0, 1) : fades;
    }

    /// <summary>How far what it cost has risen from its row, from 0 to 1, or null when it is not there.</summary>
    public float? Risen(double now) => _id is not null && _moves && now - _at < Rises ? (float)Math.Max(0, (now - _at) / Rises) : null;

    /// <summary>What the player paid.</summary>
    /// <param name="money">What is left in the tip jar.</param>
    public int Paid(int money) => Math.Max(0, _before - money);

    public bool IsCounting(double now) => _id is not null && _moves && now - _at < Counts;

    /// <summary>How large the number of the tip jar is. It is 1 when nothing is counted.</summary>
    public float JarSize(double now)
    {
        if (_id is null || !_moves) return 1;
        var passed = now - _at;
        return (float)(1 + 0.5 * Math.Clamp(Math.Min(passed / Grows, (Counts + Shrinks - passed) / Shrinks), 0, 1));
    }

    /// <summary>The number to show for the tip jar, quick at first and slower at the end.</summary>
    /// <param name="money">What is really in it.</param>
    public int Jar(int money, double now)
    {
        if (_id is null || !_moves || now - _at >= Counts || _before <= money) return money;
        var left = 1 - Math.Clamp((now - _at) / Counts, 0, 1);
        return money + (int)Math.Round((_before - money) * left * left * left);
    }
}
