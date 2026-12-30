namespace StageHero.Careers;

using StageHero.Songs; // in here because the game has a namespace called Song, which would win over ours

/// <summary>A career's story and rules. Each campaign has its own songs and its own saved progress.</summary>
/// <param name="FileName">Where its progress is saved.</param>
/// <param name="About">What it is, in one line.</param>
/// <param name="StageWord">What it calls a stage, with a capital.</param>
/// <param name="PassLine">The big words on stage after a song that is passed.</param>
/// <param name="FailLine">The same after a fail.</param>
/// <param name="SongsBeforeBoss">How many songs of a stage open what comes after them.</param>
/// <param name="Songs">The songs of each stage, or null to divide them over the stages by how hard they are.</param>
/// <param name="Scenes">The story between the stages, or null for none: one scene for the start, and one for after each stage.</param>
public sealed record Campaign(
    string Name, string FileName, string About, string StageWord, string PassLine, string FailLine,
    IReadOnlyList<StageStory> Stages, Func<Level, int> SongsBeforeBoss, IReadOnlyList<StageSongs>? Songs = null, IReadOnlyList<Scene>? Scenes = null)
{
    public static readonly Campaign TheLastSignal = new(
        "The Last Signal", "career.json", "Something heard the first rock broadcast. Now it wants to play.", "Stage",
        Story.PassLine, Story.FailLine, Story.TheLastSignal, _ => 9, Scenes: LastSignalScenes.All);

    /// <summary>What other files call it. This never changes, and the name that the player sees can.</summary>
    public string Key => Path.GetFileNameWithoutExtension(FileName);

    /// <summary>What it calls a stage, inside a sentence.</summary>
    public string Word => StageWord.ToLowerInvariant();

    /// <summary>The same, but with every note of the player as it was written. The bosses leave that out, or do something else.</summary>
    public Campaign KeepingNotes() => this with { Stages = Stages.Select(stage => stage.KeepingNotes()).ToList() };

    /// <param name="folder">The one for the progress of all campaigns.</param>
    public CareerFile FileIn(string folder) => new(Path.Combine(folder, FileName), Stages.Count, everyStageEnds: Songs is null);
}
