using System.Text.Json;
using StageHero.Songs;

namespace StageHero.Careers;

/// <summary>The progress on one difficulty: which songs are in which stage, and the most stars of each song that was passed.</summary>
/// <param name="Skipped">The songs of bosses that the player went past without beating them. Older files do not have this.</param>
/// <param name="Told">How many scenes of the story the player has seen, counted from the start. Older files do not have this either.</param>
public sealed record SavedCareer(IReadOnlyList<StageSongs> Stages, Dictionary<string, int> Stars, IReadOnlyList<string>? Skipped = null, int? Told = null);

/// <summary>
/// Keeps the player's progress in a file of the mod's own, away from Stage Tour's saves. The save before the last one is
/// kept next to it as a backup.
/// </summary>
public sealed class CareerFile
{
    private const int CurrentVersion = 1;

    private static readonly JsonSerializerOptions Options = new() { WriteIndented = true };

    private readonly int _stages;
    private readonly bool _everyStageEnds;
    private readonly string _path;
    private readonly string _backup;
    private readonly string _unfinished;

    /// <param name="stages">How many stages the career has. A file with another number of them is damaged.</param>
    /// <param name="everyStageEnds">Each stage with songs has a boss or an encore, so without one the file is damaged.</param>
    public CareerFile(string path, int stages, bool everyStageEnds = true)
    {
        _stages = stages;
        _everyStageEnds = everyStageEnds;
        _path = path;
        _backup = path + ".bak";
        _unfinished = path + ".tmp";
    }

    // Changing a name or a meaning in here, or in the records it holds, needs a new version and a way to read the old one.
    private sealed record Header(int Version);

    // Each campaign has a file of its own, and in all of them the careers are called Standard.
    private sealed record Contents(int Version, Dictionary<Level, SavedCareer> Standard);

    /// <summary>Gives nothing if there is no career yet, and throws if there is one that it cannot make sense of.</summary>
    /// <param name="problem">Why the backup was used, or null if it was not. The last pass may be missing from it.</param>
    public Dictionary<Level, SavedCareer> Load(out Exception? problem)
    {
        problem = null;
        if (!File.Exists(_path) && !File.Exists(_backup)) return new();

        try { return Read(_path); }
        catch (Exception damage) when (damage is InvalidDataException or FileNotFoundException && File.Exists(_backup))
        {
            Dictionary<Level, SavedCareer> careers;
            try { careers = Read(_backup); }
            catch (Exception error) { throw new InvalidDataException($"{damage.Message} {error.Message}", error); }

            if (File.Exists(_path)) File.Move(_path, _path + ".damaged", overwrite: true);
            problem = damage;
            try
            {
                Copy(_backup, _unfinished);
                File.Move(_unfinished, _path);
            }
            catch (Exception error) when (error is IOException or UnauthorizedAccessException) { } // the next save puts a file there too
            return careers;
        }
    }

    /// <summary>A crash or power cut during this leaves the old file or the new one, never half a file or none.</summary>
    public void Save(Dictionary<Level, SavedCareer> careers)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(_path)!);
        using (var stream = new FileStream(_unfinished, FileMode.Create))
        {
            JsonSerializer.Serialize(stream, new Contents(CurrentVersion, careers), Options);
            stream.Flush(flushToDisk: true);
        }

        // Not File.Replace, which takes the old file away before it puts the new one there.
        if (File.Exists(_path)) Patiently(() => Copy(_path, _backup));
        Patiently(() => File.Move(_unfinished, _path, overwrite: true));
    }

    /// <summary>The copy is never read-only, because then it could not be replaced the next time.</summary>
    private static void Copy(string from, string to)
    {
        if (File.Exists(to)) File.SetAttributes(to, FileAttributes.Normal);
        File.Copy(from, to, overwrite: true);
        File.SetAttributes(to, FileAttributes.Normal);
    }

    /// <summary>Tries for half a second, because another program, such as a virus scanner, can hold a file for a moment. The game stands still
    /// meanwhile, which is better than losing a pass.</summary>
    private static void Patiently(Action action)
    {
        for (var tries = 1; ; tries++)
        {
            try
            {
                action();
                return;
            }
            catch (Exception error) when (error is IOException and not FileNotFoundException or UnauthorizedAccessException && tries < 10) { Thread.Sleep(50); }
        }
    }

    /// <summary>Throws an InvalidDataException if what is in the file is damaged, and something else if it cannot tell.</summary>
    private Dictionary<Level, SavedCareer> Read(string path)
    {
        var text = "";
        Patiently(() => text = File.ReadAllText(path));
        try
        {
            if (JsonSerializer.Deserialize<Header>(text)?.Version > CurrentVersion) throw new NotSupportedException($"'{path}' was made by a newer version of Stage Hero.");
            if (JsonSerializer.Deserialize<Contents>(text) is { Version: CurrentVersion, Standard: { } careers } && careers.Values.All(IsComplete)) return careers;
        }
        catch (JsonException error)
        {
            throw new InvalidDataException($"'{path}' is damaged. {error.Message}", error);
        }

        throw new InvalidDataException($"'{path}' is damaged. Something in it is missing or wrong.");
    }

    private bool IsComplete(SavedCareer? career) =>
        career is { Stars: not null, Stages: not null } && career.Stages.Count == _stages && career.Stages.All(IsComplete);

    private bool IsComplete(StageSongs? stage) =>
        stage is { Songs: not null, Secrets: not null } && (!_everyStageEnds || stage.Last is not null || stage.Songs.Count == 0) && !stage.Songs.Concat(stage.Secrets).Contains(null!);
}
