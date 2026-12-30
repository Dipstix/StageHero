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
            Problem = "What you have from the shop could not be read, so its backup is used. The last thing you bought may be missing, and then its price is back.";
        }
        catch (Exception error)
        {
            // Saving now would replace a file that someone may still be able to repair.
            IsOpen = false;
            logError($"The saved shop could not be read, so it is closed until this is solved and the game is restarted. {error.Message}");
            Problem = "What you have from the shop could not be read, so it is closed. Restart to try again, or see BepInEx\\LogOutput.log.";
        }
    }

    /// <summary>What the player should know about their file, or null.</summary>
    public string? Problem { get; private set; }

    /// <summary>There was no file yet.</summary>
    public bool IsNew { get; }

    /// <summary>If not, nothing can be bought or worn, because nobody knows what the player has.</summary>
    public bool IsOpen { get; } = true;

    /// <summary>What is in the tip jar.</summary>
    public int Money => (int)Math.Clamp(_earned.Values.Sum(each => (long)each) - _owned.Values.Sum(each => (long)each), 0, int.MaxValue);

    /// <summary>Puts what is new in the tip jar.</summary>
    /// <param name="career">The name of its file.</param>
    /// <param name="worth">What all of it is worth now, as <see cref="Tips.For"/> says.</param>
    /// <returns>How much went in.</returns>
    public int Earn(string career, int worth)
    {
        if (!IsOpen) return 0;
        var added = worth - _earned.GetValueOrDefault(career);
        if (added <= 0) return 0;
        _earned[career] = worth;
        Save();
        return added;
    }

    public bool Owns(string id) => _owned.ContainsKey(id);

    /// <returns>False if the player has it already or cannot pay for it.</returns>
    public bool Buy(string id, int price)
    {
        if (!IsOpen || Owns(id) || price < 0 || price > Money) return false;
        _owned[id] = price;
        Save();
        return true;
    }

    /// <summary>Gives the player what they have won. It stays theirs, also if the career is not there any more.</summary>
    /// <returns>The new ones.</returns>
    public IReadOnlyList<string> Win(IEnumerable<string> trophies)
    {
        var won = IsOpen ? trophies.Where(id => _owned.TryAdd(id, 0)).ToList() : new List<string>();
        if (won.Count > 0) Save();
        return won;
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
            Problem = null;
        }
        catch (Exception error)
        {
            _logError($"The shop could not be saved. {error}");
            Problem = "What you have from the shop is not being saved! See BepInEx\\LogOutput.log.";
        }
    }

    private static bool IsComplete(SavedShop saved) =>
        saved is { Earned: not null, Owned: not null, Worn: not null } && saved.Earned.Values.Concat(saved.Owned.Values).All(dollars => dollars >= 0) && !saved.Worn.Values.Contains(null!);
}
