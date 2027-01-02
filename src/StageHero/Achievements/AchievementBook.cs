using System.Text.Json.Serialization;

namespace StageHero.Achievements;

/// <summary>What is in the player's file.</summary>
/// <param name="Done">The achievements that they have, in the order in which they got them.</param>
/// <param name="Counts">What <see cref="Counters"/> counts, or null if there is nothing yet.</param>
public sealed record SavedAchievements(int Version, List<string> Done, [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] Dictionary<string, int>? Counts = null);

/// <summary>
/// The achievements that the player has. Whoever has one keeps it, also if their career is begun again. Those that this version of
/// the mod does not know stay in the file.
/// </summary>
public sealed class AchievementBook
{
    public const string FileName = "achievements.json";

    private const int CurrentVersion = 1;

    private readonly SaveFile<SavedAchievements> _file;
    private readonly Action<string> _logError;
    private readonly List<string> _done = new();
    private readonly Dictionary<string, int> _counts = new();
    private readonly bool _canSave;
    private bool _hasCounted;

    /// <param name="folder">Where the file is.</param>
    public AchievementBook(string folder, Action<string> logError)
    {
        _file = new SaveFile<SavedAchievements>(Path.Combine(folder, FileName), CurrentVersion, saved => saved.Done is not null && !saved.Done.Contains(null!));
        _logError = logError;
        try
        {
            if (_file.Load(out var problem) is { } saved) (_done, _counts) = (saved.Done, saved.Counts ?? _counts);
            else IsNew = true;
            if (problem is not null) logError($"The saved achievements could not be read, so their backup is used. {problem.Message}");
            _canSave = true;
        }
        catch (Exception error)
        {
            // Saving now would replace a file that someone may still be able to repair.
            logError($"The saved achievements could not be read, so new ones are not saved until this is solved and the game is restarted. {error.Message}");
        }
    }

    /// <summary>There was no file yet, so everything that the player has already done is new here, but not to them.</summary>
    public bool IsNew { get; private set; }

    /// <summary>What the player gets now stays.</summary>
    public bool IsSaved { get; private set; } = true;

    public bool Has(string id) => _done.Contains(id);

    public IReadOnlyDictionary<string, int> Counts => _counts;

    /// <summary>It is in the file after the next <see cref="Add"/>.</summary>
    public void Count(string name, int more)
    {
        if (more <= 0) return;
        _counts[name] = (int)Math.Min(int.MaxValue, Math.Max(0L, _counts.GetValueOrDefault(name)) + more);
        _hasCounted = true;
    }

    /// <summary>Also writes a file if there is none, or if something was counted.</summary>
    /// <returns>Those that the player did not have.</returns>
    public IReadOnlyList<Achievement> Add(IEnumerable<Achievement> reached)
    {
        var fresh = reached.Where(each => !Has(each.Id)).ToList();
        if (fresh.Count == 0 && !IsNew && !_hasCounted) return fresh;
        _done.AddRange(fresh.Select(each => each.Id));
        IsNew = _hasCounted = false;
        IsSaved = _canSave;
        if (!_canSave) return fresh;
        try { _file.Save(new SavedAchievements(CurrentVersion, _done, _counts.Count > 0 ? _counts : null)); }
        catch (Exception error)
        {
            IsSaved = false;
            _logError($"The achievements could not be saved. {error.Message}");
        }

        return fresh;
    }
}
