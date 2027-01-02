namespace StageHero.Options;

/// <summary>One line of the options page.</summary>
/// <param name="Section">The tab that it is on.</param>
/// <param name="About">What it does, in one line.</param>
/// <param name="More">The same with everything there is to know.</param>
/// <param name="Value">What it is set to, in a word or two.</param>
/// <param name="Step">Sets it to the next one (1) or the one before (-1). Null for a line that opens a page.</param>
public sealed record Option(string Section, string Title, string About, string More, Func<string> Value, Action<int>? Step)
{
    private string? _atStart;

    /// <summary>It can only be on or off.</summary>
    public bool IsSwitch { get; private init; }

    public bool IsOff => Shown == Off;

    /// <summary>What it comes down to now.</summary>
    public string Shown => Overruled?.Invoke() is null ? Value() : Off;

    /// <summary>The page shows what it does, in a small window.</summary>
    public bool HasPicture { get; init; }

    /// <summary>Why it is off now whatever it is set to, or null. Until that is over it cannot be changed.</summary>
    public Func<string?>? Overruled { get; init; }

    /// <summary>It only counts when the game starts.</summary>
    public bool NeedsRestart
    {
        get => _atStart is not null;
        init => _atStart = value ? Value() : null;
    }

    /// <summary>It was changed, but the game has to be started again for that.</summary>
    public bool IsWaiting => _atStart is not null && _atStart != Value();

    public static Option Switch(string section, string title, string about, string more, Func<bool> get, Action<bool> set) =>
        new(section, title, about, more, () => get() ? On : Off, _ => set(!get())) { IsSwitch = true };

    /// <summary>One that has more than two values, which come round.</summary>
    public static Option Choice<T>(string section, string title, string about, string more, IReadOnlyList<T> all, Func<T> get, Action<T> set, Func<T, string> name) =>
        new(section, title, about, more, () => name(get()), step => set(all[(Math.Max(0, IndexOf(all, get())) + step + all.Count) % all.Count]));

    public const string On = "On", Off = "Off";

    private static int IndexOf<T>(IReadOnlyList<T> all, T value)
    {
        for (var i = 0; i < all.Count; i++) if (EqualityComparer<T>.Default.Equals(all[i], value)) return i;
        return -1;
    }
}
