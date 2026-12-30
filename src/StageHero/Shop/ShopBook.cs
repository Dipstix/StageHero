namespace StageHero.Shop;

/// <summary>What is in the player's file.</summary>
/// <param name="Earned">The most that each campaign was ever worth, by the name of its own file.</param>
/// <param name="Owned">What the player has, and what they paid for it. Trophies are free.</param>
/// <param name="Worn">What they wear, by the kind of thing.</param>
public sealed record SavedShop(int Version, Dictionary<string, int> Earned, Dictionary<string, int> Owned, Dictionary<string, string> Worn);

/// <summary>
/// The player's tips, and what they have bought with them. Each change is saved at once.
/// </summary>
/// <remarks>
/// What is in the tip jar is never saved. It follows from what the careers are worth and what was paid, so nothing can be paid
/// twice and progress from before there was a shop counts. The file also keeps the most that each career was ever worth. So the
/// money stays if a career is damaged, begun again or not in this version of the mod, and one that is begun again only pays for
/// what goes beyond that. The file has the price that was paid, so another price in an update changes nothing for who has the thing.
/// </remarks>
public sealed class ShopBook
{
    public const string FileName = "shop.json";

    private const int CurrentVersion = 1;

    private readonly SaveFile<SavedShop> _file;
    private readonly Action<string> _logError;
    private readonly Dictionary<string, int> _earned = new();
    private readonly Dictionary<string, int> _owned = new(); // also what this version of the mod does not know, which stays in the file
    private readonly Dictionary<string, string> _worn = new();

    /// <param name="folder">Where the file is.</param>
    public ShopBook(string folder, Action<string> logError)
    {
        _file = new SaveFile<SavedShop>(Path.Combine(folder, FileName), CurrentVersion, IsComplete);
        _logError = logError;
        try
        {
            if (_file.Load(out var problem) is { } saved) (_earned, _owned, _worn) = (saved.Earned, saved.Owned, saved.Worn);
            else IsNew = true;
            if (problem is null) return;
            logError($"The saved shop could not be read, so its backup is used. {problem.Message}");
            LoadProblem = "What you have from the shop could not be read, so its backup is used. Your last change may be missing.";
        }
        catch (Exception error)
        {
            // Saving now would replace a file that someone may still be able to repair.
            IsOpen = false;
            logError($"The saved shop could not be read, so it is closed until this is solved and the game is restarted. {error.Message}");
            LoadProblem = "What you have from the shop could not be read, so it is closed. Restart to try again, or see BepInEx\\LogOutput.log.";
        }
    }

    /// <summary>What the player should know about how their file was read, or null.</summary>
    public string? LoadProblem { get; }

    /// <summary>Why the last change is not saved, or null if it is.</summary>
    public string? SaveProblem { get; private set; }

    /// <summary>There was no file yet.</summary>
    public bool IsNew { get; }

    /// <summary>If not, nothing can be bought or worn, because nobody knows what the player has.</summary>
    public bool IsOpen { get; } = true;

    /// <summary>What is in the tip jar.</summary>
    public int Money => (int)Math.Clamp(_earned.Values.Sum(each => (long)each) - _owned.Values.Sum(each => (long)each), 0, int.MaxValue);

    /// <summary>Puts what is new in the tip jar, and gives the player what they have won. That stays theirs, also if the career is not there any more.</summary>
    /// <param name="careers">Each with the name of its file, and what all of it is worth now, as <see cref="Tips.For"/> says.</param>
    /// <param name="trophies">All that they have won so far.</param>
    /// <returns>How much went in, and which trophies are new.</returns>
    public (int Added, IReadOnlyList<string> Won) Earn(IEnumerable<(string Career, int Worth)> careers, IEnumerable<string> trophies)
    {
        if (!IsOpen) return (0, Array.Empty<string>());
        var added = 0;
        foreach (var (career, worth) in careers)
        {
            var more = worth - _earned.GetValueOrDefault(career);
            if (more <= 0) continue;
            _earned[career] = worth;
            added += more;
        }

        var won = trophies.Where(id => _owned.TryAdd(id, 0)).ToList();
        if (added > 0 || won.Count > 0) Save();
        return (added, won);
    }

    public bool Owns(string id) => _owned.ContainsKey(id);

    /// <summary>Pays for something and puts it on.</summary>
    /// <returns>False if the player has it already or cannot pay for it.</returns>
    public bool Buy(string kind, string id, int price)
    {
        if (!IsOpen || Owns(id) || price < 0 || price > Money) return false;
        (_owned[id], _worn[kind]) = (price, id);
        Save();
        return true;
    }

    /// <summary>The Id of what the player wears of this kind, or null for what the game itself has. It can be something that this version does not know.</summary>
    public string? Worn(string kind) => IsOpen && _worn.TryGetValue(kind, out var id) && Owns(id) ? id : null;

    /// <param name="id">Something that the player owns, or null to take off what they wear.</param>
    public void Wear(string kind, string? id)
    {
        if (!IsOpen || id is not null && !Owns(id) || Worn(kind) == id) return;
        if (id is null) _worn.Remove(kind);
        else _worn[kind] = id;
        Save();
    }

    private void Save()
    {
        try
        {
            _file.Save(new SavedShop(CurrentVersion, _earned, _owned, _worn));
            SaveProblem = null;
        }
        catch (Exception error)
        {
            _logError($"The shop could not be saved. {error}");
            SaveProblem = "What you have from the shop is not being saved! See BepInEx\\LogOutput.log.";
        }
    }

    private static bool IsComplete(SavedShop saved) =>
        saved is { Earned: not null, Owned: not null, Worn: not null } && saved.Earned.Values.Concat(saved.Owned.Values).All(dollars => dollars >= 0) && !saved.Worn.Values.Contains(null!);
}
