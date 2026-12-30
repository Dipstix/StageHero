namespace StageHero.Updates;

/// <summary>The number of a release, such as 0.11.0.</summary>
public readonly record struct ReleaseVersion(int Major, int Minor, int Patch)
{
    private const int MostDigits = 5;

    /// <summary>Gives null for everything that is not just three numbers, with or without a v before them.</summary>
    public static ReleaseVersion? Read(string? text)
    {
        if (text is null || text.Length > 1 + 3 * MostDigits + 2) return null;
        var parts = (text.StartsWith('v') ? text[1..] : text).Split('.');
        return parts.Length == 3 && parts.All(IsNumber) ? new ReleaseVersion(int.Parse(parts[0]), int.Parse(parts[1]), int.Parse(parts[2])) : null;
    }

    public bool IsNewerThan(ReleaseVersion other) => (Major, Minor, Patch).CompareTo((other.Major, other.Minor, other.Patch)) > 0;

    public override string ToString() => $"{Major}.{Minor}.{Patch}";

    private static bool IsNumber(string part) => part.Length is > 0 and <= MostDigits && part.All(letter => letter is >= '0' and <= '9') && (part == "0" || part[0] != '0');
}
