namespace StageHero.Shop;

/// <summary>Which of the player's things is next for a kind that they have on Random. All of them come before one comes again, and none comes twice in a row.</summary>
public sealed class RandomPicks
{
    private readonly Func<int, int> _pick;
    private readonly Dictionary<string, List<string>> _left = new();
    private readonly Dictionary<string, string> _last = new();

    /// <param name="pick">Gives a number from 0 up to, but not including, the one that it gets. Null for chance.</param>
    public RandomPicks(Func<int, int>? pick = null) => _pick = pick ?? Random.Shared.Next;

    /// <summary>What is on stage now, or null if nothing was picked yet.</summary>
    public string? Now(string kind) => _last.GetValueOrDefault(kind);

    /// <param name="yours">What the player has of this kind.</param>
    /// <returns>The next one, or null if they have none.</returns>
    public string? Next(string kind, IReadOnlyList<string> yours)
    {
        var last = Now(kind);
        var left = _left.GetValueOrDefault(kind)?.Where(yours.Contains).ToList() ?? new();
        if (left.Count == 0) left = yours.ToList();
        var fresh = left.Where(id => id != last).ToList();
        if (fresh.Count == 0) fresh = left;
        if (fresh.Count == 0)
        {
            _last.Remove(kind);
            return null;
        }

        var next = fresh[_pick(fresh.Count)];
        left.Remove(next);
        (_left[kind], _last[kind]) = (left, next);
        return next;
    }
}
