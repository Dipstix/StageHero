namespace StageHero.Careers;

using StageHero.Shop;
using StageHero.Songs; // in here because the game has a namespace called Song, which would win over ours

/// <summary>The player's careers, one for each difficulty. A career is saved from its first passed song or scene on.</summary>
public sealed class CareerBook
{
    /// <summary>After this many lost battles the player may skip the boss, as in the original.</summary>
    public const int LossesToSkip = 4;

    private readonly Campaign _campaign;
    private readonly IReadOnlyList<Song> _songs;
    private readonly CareerFile _file;
    private readonly Action<string> _logError;
    private readonly Dictionary<Level, SavedCareer> _saved = new();
    private readonly Dictionary<Level, Career> _careers = new();
    private readonly Dictionary<(string Song, Level Level), int> _losses = new();
    private readonly bool _canSave;
    private CareerNews? _news;
    private readonly CareerNews? _loadNews;
    private readonly CareerNews? _storyNews;
    private bool _openingTold;
    private (string Song, Level Level, CareerNews News)? _untoldPass;

    public CareerBook(Campaign campaign, IReadOnlyList<Song> songs, CareerFile file, Action<string> logError)
    {
        _campaign = campaign;
        _songs = songs;
        _file = file;
        _logError = logError;
        try
        {
            _saved = file.Load(out var problem);
            _canSave = true;
            if (problem is null)
            {
                if (_saved.Values.Any(IsFromBeforeStory)) _news = _storyNews = new("New: this career has a story now! Hold orange and press yellow to read how you got to a stage.");
                return;
            }

            logError($"The saved Stage Hero career could not be read, so its backup is used. {problem.Message}");
            _news = _loadNews = new("Your saved career could not be read, so its backup is used. Your last pass may be missing.", Tone: Tone.Problem);
        }
        catch (Exception error)
        {
            // Saving now would replace a career that someone may still be able to repair.
            IsSaved = false;
            logError($"The saved Stage Hero career could not be read, so nothing is saved until this is solved and the game is restarted. {error.Message}");
            _news = _loadNews = new("Your career could not be read, so nothing is saved now. Restart to try again, or see BepInEx\\LogOutput.log.", Tone: Tone.Problem);
        }
    }

    public Campaign Campaign => _campaign;

    /// <summary>Whether what the player passed so far would be there after a restart.</summary>
    public bool IsSaved { get; private set; } = true;

    public Career this[Level level] => _careers.TryGetValue(level, out var career) ? career : _careers[level] = new Career(_campaign, _songs, level, _saved.GetValueOrDefault(level));

    /// <summary>The bosses that stand on stage in this campaign, in its order.</summary>
    public IEnumerable<StageBoss> Bosses => _campaign.Stages.Select((story, i) => (Story: story, IsBeaten: HasBeatenBoss(i)))
        .Where(stage => stage.Story.Figure is not null)
        .Select(stage => new StageBoss(stage.Story.Figure!, stage.Story.BossName!, (stage.IsBeaten ? stage.Story.AboutBeaten : null) ?? stage.Story.About, _campaign.Name, stage.IsBeaten));

    /// <summary>What the crowd has paid for all of it in total, also for songs that the game no longer has.</summary>
    public int Worth => Tips.For(_saved.Values.SelectMany(career => career.Stars.Values), Bosses.Count(boss => boss.IsBeaten));

    /// <summary>Counts a song that was played to its end.</summary>
    /// <param name="end">How it went, or null if that could not be read.</param>
    /// <returns>What to show on stage, or null if the song could not have counted, such as one in practice.</returns>
    public EndMoment? SongEnded(Song song, Level level, SongEnd? end)
    {
        // After a pass the player can still restart the song from the stage. What the pass opened is then the news, not the second go.
        var career = this[level];
        var before = _untoldPass is { } untold && untold.Song == song.Id && untold.Level == level ? untold.News : null;
        if (PassCheck.FindProblem(end) is { } problem)
        {
            if (before is null) _news = new(end is { Failed: true, Practice: false } ? career.WhenFailed(song, career.Slots.Any(slot => slot.Song.Id == song.Id && CanSkip(slot, level))) : problem, Tone: end is null ? Tone.Problem : Tone.Plain);
            return PassCheck.OnlyFailed(end) ? career.MomentAfter(song, passed: false) : null;
        }

        var wasCleared = career.IsCleared(song);
        var stillToBeat = Bosses.Where(boss => !boss.IsBeaten).ToList();
        var pass = career.Pass(song, end!.Value.Stars);
        Save(level);
        _news = before ?? pass with { NewBoss = stillToBeat.FirstOrDefault(boss => Bosses.Any(now => now.Id == boss.Id && now.IsBeaten))?.Name };
        _untoldPass = (song.Id, level, _news);
        return career.MomentAfter(song, passed: true, wasCleared);
    }

    /// <summary>The player has lost a guitar battle, whether they try again or not. This is forgotten when the game closes.</summary>
    public void BattleLost(Song song, Level level) => _losses[(song.Id, level)] = _losses.GetValueOrDefault((song.Id, level)) + 1;

    public bool CanSkip(Slot slot, Level level) =>
        this[level] is var career && career.RivalOf(slot) is { CanBeSkipped: true } && !career.IsDone(slot) && _losses.GetValueOrDefault((slot.Song.Id, level)) >= LossesToSkip;

    public void Skip(Slot slot, Level level)
    {
        if (!CanSkip(slot, level)) return;
        _news = this[level].Skip(slot);
        Save(level);
    }

    /// <summary>What the player should hear about, once.</summary>
    public CareerNews? TakeNews()
    {
        var news = _news;
        _news = null;
        _untoldPass = null;
        if (news is not null && news == _storyNews)
        {
            SaveHowFarTheStoryIs();
            return news;
        }

        // What went wrong with the file says enough by itself.
        return news is null || IsSaved || news == _loadNews ? news : news with { Text = $"Your progress is not being saved! {news.Text}", Tone = Tone.Problem };
    }

    /// <summary>For careers from before there was a story. After this they do not hear again that there is one.</summary>
    private void SaveHowFarTheStoryIs()
    {
        foreach (var level in _saved.Keys.ToList()) _saved[level] = this[level].Save();
        IsSaved = TrySave();
    }

    /// <summary>
    /// The scene that the player has come to on this difficulty, or null. There is none if their career could not be read, because
    /// it would begin the story again for someone who is half-way, and a warning goes first. The opening comes only once until
    /// the game is closed, and not again for each difficulty that the player tries.
    /// </summary>
    public ScenePage? DueScene(Level level) =>
        _canSave && _news?.Tone != Tone.Problem && this[level].DueScene is { } scene && !(scene.Cleared == 0 && _openingTold) ? scene : null;

    /// <summary>The player has seen the scene that was due on this difficulty, so it does not come again.</summary>
    public void SceneTold(Level level)
    {
        _openingTold |= this[level].DueScene is { Cleared: 0 };
        this[level].SceneTold();
        Save(level);
    }

    /// <param name="stage">Its place among the stages, from 0.</param>
    private bool HasBeatenBoss(int stage) => _saved.Keys.Any(level => this[level].HasBeatenBoss(this[level].Stages[stage]));

    private bool IsFromBeforeStory(SavedCareer career) => _campaign.Scenes is not null && career is { Told: null, Stars.Count: > 0 };

    private void Save(Level level)
    {
        _saved[level] = this[level].Save();
        IsSaved = TrySave();
    }

    private bool TrySave()
    {
        if (!_canSave) return false;
        try
        {
            _file.Save(_saved);
            return true;
        }
        catch (Exception error)
        {
            _logError($"The Stage Hero career could not be saved. {error}");
            return false;
        }
    }
}
