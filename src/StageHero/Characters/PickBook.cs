using StageHero.Careers;

namespace StageHero.Characters;

/// <summary>What is in the player's file.</summary>
/// <param name="Picks">By the name of the campaign's own file, because what a campaign is called can change.</param>
public sealed record SavedPicks(int Version, Dictionary<string, Pick> Picks);

/// <summary>Who the player picked for each campaign. Each change is saved at once.</summary>
public sealed class PickBook
{
    public const string FileName = "band.json";

    private const int CurrentVersion = 1;

    private readonly SaveFile<SavedPicks> _file;
    private readonly Action<string> _logError;
    private readonly Dictionary<string, Pick> _picks = new();
    private readonly bool _canSave = true;

    /// <param name="folder">Where the file is.</param>
    public PickBook(string folder, Action<string> logError)
    {
        _file = new SaveFile<SavedPicks>(Path.Combine(folder, FileName), CurrentVersion, saved => saved.Picks is { } picks && !picks.Values.Contains(null!));
        _logError = logError;
        try
        {
            if (_file.Load(out var problem) is { } saved) _picks = saved.Picks;
            if (problem is null) return;
            logError($"The saved characters could not be read, so their backup is used. {problem.Message}");
            Problem = "Your saved characters could not be read, so their backup is used. Your last change may be missing.";
        }
        catch (Exception error)
        {
            // Saving now would replace a file that someone may still be able to repair.
            _canSave = false;
            logError($"The saved characters could not be read, so nothing is saved until this is solved and the game is restarted. {error.Message}");
            Problem = "Your saved characters could not be read, so changes are not saved now. Restart to try again, or see BepInEx\\LogOutput.log.";
        }
    }

    /// <summary>What the player should know about their file, or null.</summary>
    public string? Problem { get; private set; }

    /// <summary>Null if the player was never asked. They can also have picked to leave everything as it is in Stage Tour.</summary>
    public Pick? this[Campaign campaign] => _picks.GetValueOrDefault(KeyOf(campaign));

    public void Set(Campaign campaign, Pick pick)
    {
        _picks[KeyOf(campaign)] = pick;
        if (!_canSave) return;
        try
        {
            _file.Save(new SavedPicks(CurrentVersion, _picks));
            Problem = null;
        }
        catch (Exception error)
        {
            _logError($"The characters could not be saved. {error}");
            Problem = "Your character is not being saved! See BepInEx\\LogOutput.log.";
        }
    }

    private static string KeyOf(Campaign campaign) => Path.GetFileNameWithoutExtension(campaign.FileName);
}
