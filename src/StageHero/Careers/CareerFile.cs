using System.Text.Json.Serialization;
using StageHero.Songs;

namespace StageHero.Careers;

/// <summary>The progress on one difficulty: which songs are in which stage, and the most stars of each song that was passed.</summary>
/// <param name="Skipped">The songs of bosses that the player went past without beating them. Older files do not have this.</param>
/// <param name="Told">How many scenes of the story the player has seen, counted from the start. Older files do not have this either.</param>
/// <param name="Met">How often each boss has come on stage, by the name of their figure. Older files do not have this, and it is left out while there is none.</param>
/// <param name="Notes">How many notes of each boss the player has got. The same goes for this.</param>
/// <param name="Requests">What the crowd wants to hear again. And for this.</param>
/// <param name="FullCombos">The songs that were played without a miss. And for this.</param>
public sealed record SavedCareer(
    IReadOnlyList<StageSongs> Stages, Dictionary<string, int> Stars, IReadOnlyList<string>? Skipped = null, int? Told = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] Dictionary<string, int>? Met = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] Dictionary<string, int>? Notes = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] SavedRequests? Requests = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] IReadOnlyList<string>? FullCombos = null);

/// <summary>Keeps the player's progress in a campaign, in a <see cref="SaveFile{T}"/>.</summary>
public sealed class CareerFile
{
    private const int CurrentVersion = 1;

    private readonly int? _stages;
    private readonly bool _everyStageEnds;
    private readonly SaveFile<Contents> _file;

    /// <param name="stages">How many stages the career has. A file with another number of them is damaged. Null if its songs are always the same: then the file only counts for what was passed, and a career that got longer or shorter keeps that.</param>
    /// <param name="everyStageEnds">Each stage with songs has a boss or an encore, so without one the file is damaged.</param>
    public CareerFile(string path, int? stages, bool everyStageEnds = true)
    {
        _stages = stages;
        _everyStageEnds = everyStageEnds;
        _file = new SaveFile<Contents>(path, CurrentVersion, contents => contents.Standard is { } careers && careers.Values.All(IsComplete));
    }

    // Each campaign has a file of its own, and in all of them the careers are called Standard.
    private sealed record Contents(int Version, Dictionary<Level, SavedCareer> Standard);

    /// <summary>Gives nothing if there is no career yet, and throws if there is one that it cannot make sense of.</summary>
    /// <param name="problem">Why the backup was used, or null if it was not. The last pass may be missing from it.</param>
    public Dictionary<Level, SavedCareer> Load(out Exception? problem) => _file.Load(out problem)?.Standard ?? new();

    public void Save(Dictionary<Level, SavedCareer> careers) => _file.Save(new Contents(CurrentVersion, careers));

    private bool IsComplete(SavedCareer? career) =>
        career is { Stars: not null, Stages: not null } && (_stages is null || career.Stages.Count == _stages) && career.Stages.All(IsComplete);

    private bool IsComplete(StageSongs? stage) =>
        stage is { Songs: not null, Secrets: not null } && (!_everyStageEnds || stage.Last is not null || stage.Songs.Count == 0) && !stage.Songs.Concat(stage.Secrets).Contains(null!);
}
