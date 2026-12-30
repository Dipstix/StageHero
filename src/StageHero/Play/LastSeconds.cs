namespace StageHero.Play;

/// <summary>
/// The heart that beats at the end of a boss battle: in the picture when it is close, and in the last seconds always, then also to hear.
/// It gets faster all the time, so it never has the beat of the song, and nobody can take it for something to play to.
/// </summary>
public static class LastSeconds
{
    /// <summary>From here on mistakes count triple.</summary>
    public const double Shown = 30;

    public const double Heard = 10;

    private const double Slowest = 0.8, Faster = 0.02; // beats a second, and how much more after each second. It never comes to two.
    private const double Close = 0.15;
    private const double Rise = 0.12; // the part of a beat in which it gets brighter, so that it never flashes

    /// <summary>Both can still win it.</summary>
    /// <param name="crowd">The player's part of it, from 0 to 1.</param>
    public static bool IsClose(double crowd) => Math.Abs(crowd - 0.5) <= Close;

    /// <summary>How many beats there have been, with the part of the one that is on.</summary>
    /// <param name="left">What is left of the battle, in seconds.</param>
    public static double Beats(double left)
    {
        var passed = Math.Clamp(Shown - left, 0, Shown);
        return Slowest * passed + Faster / 2 * passed * passed;
    }

    /// <summary>How strong the beat is to see, from 0 to 1.</summary>
    /// <param name="isClose">If not, it only beats while it is heard too.</param>
    public static float Pulse(double left, bool isClose)
    {
        if (left <= 0 || left > (isClose ? Shown : Heard)) return 0f;
        var part = Beats(left) % 1;
        return (float)(part < Rise ? part / Rise : Math.Pow(1 - (part - Rise) / (1 - Rise), 2));
    }
}

/// <summary>Says when the next beat has to be heard. Each comes once, also if the song goes back a little after a pause.</summary>
public sealed class Heartbeat
{
    private object? _battle;
    private int _last;

    /// <summary>Ask this every frame.</summary>
    /// <param name="battle">The one that is on, or null.</param>
    /// <param name="left">What is left of it, in seconds.</param>
    public bool IsDue(object? battle, double left)
    {
        if (!ReferenceEquals(battle, _battle)) (_battle, _last) = (battle, (int)LastSeconds.Beats(LastSeconds.Heard));
        if (battle is null || left is <= 0 or > LastSeconds.Heard) return false;
        var now = (int)LastSeconds.Beats(left);
        if (now <= _last) return false;
        _last = now;
        return true;
    }
}
