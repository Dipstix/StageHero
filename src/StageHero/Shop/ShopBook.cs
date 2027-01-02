using System.Text.Json.Serialization;

namespace StageHero.Shop;

/// <summary>What is in the player's file.</summary>
/// <param name="Earned">The most that each campaign was ever worth, by the name of its own file. The requests in it are counted apart.</param>
/// <param name="Owned">What the player has, and what they paid for it. Trophies are free.</param>
/// <param name="Worn">What they wear, by the kind of thing.</param>
/// <param name="Told">What they know that they can pay for. Files from before this was in them have none.</param>
/// <param name="BossPay">Which <see cref="Tips.Rates"/> there were when each campaign was last counted. The first files do not have this.</param>
/// <param name="Kept">How much more an older version paid for what there was in each campaign then. The player keeps that. Null if it never did.</param>
public sealed record SavedShop(int Version, Dictionary<string, int> Earned, Dictionary<string, int> Owned, Dictionary<string, string> Worn, List<string>? Told = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] Dictionary<string, int>? BossPay = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] Dictionary<string, int>? Kept = null);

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
    private readonly List<string> _told = new();
    private readonly Dictionary<string, int> _bossPay = new();
    private readonly Dictionary<string, int> _kept = new();

    /// <param name="folder">Where the file is.</param>
    public ShopBook(string folder, Action<string> logError)
    {
        _file = new SaveFile<SavedShop>(Path.Combine(folder, FileName), CurrentVersion, IsComplete);
        _logError = logError;
        try
        {
            if (_file.Load(out var problem) is { } saved) (_earned, _owned, _worn, _told, _bossPay, _kept) = (saved.Earned, saved.Owned, saved.Worn, saved.Told ?? new(), saved.BossPay ?? new(), saved.Kept ?? new());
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

    /// <summary>Everything that was ever in the tip jar, also what is spent.</summary>
    public int EverEarned => (int)Math.Clamp(_earned.Values.Sum(each => (long)each), 0, int.MaxValue);

    /// <summary>How much this source has paid so far.</summary>
    public int EarnedFrom(string source) => _earned.GetValueOrDefault(source);

    /// <summary>What this campaign was last counted with, or 0.</summary>
    public int RatesOf(string career) => _bossPay.GetValueOrDefault(career);

    /// <summary>Whether this campaign has already paid something, and has never been counted with these.</summary>
    public bool WasPaidLess(string career, int rates) => _earned.ContainsKey(career) && RatesOf(career) < rates;

    /// <summary>Puts what is new in the tip jar, and gives the player what they have won. That stays theirs, also if the career is not there any more.</summary>
    /// <param name="sources">Each with its name, and what all of it is worth now, as <see cref="Tips"/> says.</param>
    /// <param name="trophies">All that they have won so far.</param>
    /// <param name="counted">The campaigns among them, each with what its songs and bosses were worth when it was last counted, and the rates that they are counted with now.</param>
    /// <returns>How much went in, and which trophies are new.</returns>
    public (int Added, IReadOnlyList<string> Won) Earn(IEnumerable<(string Name, int Worth)> sources, IEnumerable<string> trophies, (IEnumerable<(string Career, int Before)> Careers, int Rates)? counted = null)
    {
        if (!IsOpen) return (0, Array.Empty<string>());
        var added = 0;
        var raised = counted is var (careers, rates) ? careers.Where(career => WasPaidLess(career.Career, rates)).ToDictionary(career => career.Career, career => career.Before) : new();
        if (counted is var (all, now)) foreach (var (career, _) in all) if (!_earned.ContainsKey(career)) _bossPay[career] = now; // it never had another pay
        foreach (var (name, worth) in sources)
        {
            if (raised.TryGetValue(name, out var before)) // the pay has changed since. What it was more than now stays on top of everything that comes
            {
                if (before > worth) _kept[name] = before - worth;
                else _kept.Remove(name);
            }

            var total = worth + _kept.GetValueOrDefault(name);
            var more = total - EarnedFrom(name);
            if (more <= 0) continue;
            _earned[name] = total;
            added += more;
        }

        var won = trophies.Where(id => _owned.TryAdd(id, 0)).ToList();
        foreach (var career in raised.Keys) _bossPay[career] = counted!.Value.Rates;
        if (added > 0 || won.Count > 0 || raised.Count > 0) Save();
        return (added, won);
    }

    /// <summary>The player has heard that they can pay for this, or has seen it.</summary>
    public bool HasTold(string id) => _told.Contains(id);

    /// <summary>From now on the player knows that they can pay for these.</summary>
    public void Tell(IEnumerable<string> ids)
    {
        var fresh = ids.Where(id => !HasTold(id)).ToList();
        if (!IsOpen || fresh.Count == 0) return;
        _told.AddRange(fresh);
        Save();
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
    public string? Worn(string kind) => IsOpen && _worn.TryGetValue(kind, out var id) && CanWear(kind, id) ? id : null;

    /// <param name="id">Something that the player owns, Random, or null to take off what they wear.</param>
    public void Wear(string kind, string? id)
    {
        if (!IsOpen || id is not null && !CanWear(kind, id) || Worn(kind) == id) return;
        if (id is null) _worn.Remove(kind);
        else _worn[kind] = id;
        Save();
    }

    private bool CanWear(string kind, string id) => Owns(id) || id == ShopItem.RandomOf(kind);

    private void Save()
    {
        try
        {
            _file.Save(new SavedShop(CurrentVersion, _earned, _owned, _worn, _told, _bossPay.Count == 0 ? null : _bossPay, _kept.Count == 0 ? null : _kept));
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
