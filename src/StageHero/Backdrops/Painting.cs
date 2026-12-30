namespace StageHero.Backdrops;

/// <summary>One of our own paintings, and how it lives. tools/pictures/README.md says how to make one.</summary>
/// <param name="Name">Of its files.</param>
/// <param name="From">Where the camera begins on a page. It goes to <paramref name="To"/> and back, very slowly.</param>
public sealed record Painting(string Name, View From, View To)
{
    /// <summary>Width divided by height.</summary>
    public const double Aspect = 16 / 9d;

    /// <summary>How long the camera takes there and back again on a page, in seconds.</summary>
    public double Seconds { get; init; } = 56;

    /// <summary>How much more near things move than far ones.</summary>
    public double Parallax { get; init; } = 1;

    /// <summary>How much the lamps flicker, from 0 to 1.</summary>
    public float Flicker { get; init; } = 0.6f;

    /// <summary>How much the haze drifts.</summary>
    public float Haze { get; init; } = 0.7f;

    public float Dust { get; init; } = 0.5f;

    /// <summary>How far the light of the signal reaches around it.</summary>
    public float Glow { get; init; } = 0.35f;

    /// <summary>It has the signal in it, so the page does not need one of its own next to its title.</summary>
    public bool HasSignal { get; init; }

    /// <summary>1 is as it was painted.</summary>
    public float Light { get; init; } = 1f;

    /// <summary>Where the camera is on a page.</summary>
    public View OnPage(double age)
    {
        var turn = age / Seconds * 2 * Math.PI;
        var view = View.Between(From, To, 0.5 - 0.5 * Math.Cos(turn));
        return (view with { Y = view.Y + 0.004 * Math.Sin(turn * 1.7) }).Inside(); // not on a straight line
    }
}
