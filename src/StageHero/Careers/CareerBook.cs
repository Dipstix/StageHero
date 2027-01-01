namespace StageHero.Careers;

using StageHero.Songs; // in here because the game has a namespace called Song, which would win over ours

/// <summary>The player's careers, one for each difficulty. A career is saved from its first passed song or scene on.</summary>
public sealed class CareerBook
{
    /// <summary>After this many lost battles the player may skip the boss, as in the original.</summary>
    public const int LossesToSkip = 4;

    private readonly Campaign _written; // with bosses who may do everything
    private Campaign _campaign;
    private readonly IReadOnlyList<Song> _songs;
    private readonly CareerFile _file;
    private readonly Action<string> _logError;
    private readonly Dictionary<Level, SavedCareer> _saved = new();
    private readonly Dictionary<Level, Career> _careers = new();
    private readonly Dictionary<(string Song, Level Level), int> _losses = new();
    private readonly bool _canSave;
    private readonly Func<int, int> _pick;
    private CareerNews? _news;
    private readonly CareerNews? _loadNews;
    private readonly CareerNews? _storyNews;
    private bool _openingTold;
    private (string Song, Level Level, CareerNews News)? _untoldPass;

    /// <param name="pick">Chooses what the crowd asks for: a number from 0 up to, but not including, the one that it gets. Null for chance.</param>
    public CareerBook(Campaign campaign, IReadOnlyList<Song> songs, CareerFile file, Action<string> logError, Func<int, int>? pick = null)
    {
        _pick = pick ?? Random.Shared.Next;
        _written = _campaign = campaign;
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

    /// <summary>From now on the bosses keep to these. The progress stays as it is, but every <see cref="Career"/> has to be asked for again.</summary>
    public void Use(BossRules rules)
    {
        _campaign = rules.For(_written);
        _careers.Clear();
    }

    /// <summary>Whether what the player passed so far would be there after a restart.</summary>
    public bool IsSaved { get; private set; } = true;

    public Career this[Level level] => _careers.TryGetValue(level, out var career) ? career : _careers[level] = new Career(_campaign, _songs, level, _saved.GetValueOrDefault(level));

    /// <summary>The bosses that stand on stage in this campaign, in its order.</summary>
    public IEnumerable<StageBoss> Bosses => _campaign.Stages.Select((story, i) => (Story: story, IsBeaten: HasBeatenBoss(i)))
        .Where(stage => stage.Story.Figure is not null)
        .Select(stage => new StageBoss(stage.Story.Figure!, stage.Story.BossName!, (stage.IsBeaten ? stage.Story.AboutBeaten : null) ?? stage.Story.About, _campaign.Name, stage.IsBeaten));

    /// <summary>Each passed song on each difficulty with its most stars, also those that the game no longer has.</summary>
    public IEnumerable<PaidSong> PaidSongs => _saved.Values.SelectMany(career => career.Stars.Select(song => PaidSong.In(career.Stages, song.Key, song.Value)));

    /// <summary>Counted from 1.</summary>
    public IEnumerable<int> StagesOfBeatenBosses => Enumerable.Range(1, _campaign.Stages.Count).Where(stage => _campaign.Stages[stage - 1].Figure is not null && HasBeatenBoss(stage - 1));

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
            if (before is null) _news = new(end is { Failed: true, Practice: false, HadHelp: false, HadNoFail: false } ? career.WhenFailed(song, career.Slots.Any(slot => slot.Song.Id == song.Id && CanSkip(slot, level))) : problem, Tone: end is null ? Tone.Problem : Tone.Plain);
            return PassCheck.OnlyFailed(end) ? career.MomentAfter(song, passed: false) : null;
        }

        var wasCleared = career.IsCleared(song);
        var stillToBeat = Bosses.Where(boss => !boss.IsBeaten).ToList();
        var isFirstPass = career.Stars(song) is null;
        var asked = career.Requests.Current;
        var answer = career.Requests.Answer(song, end!.Value.Stars); // counts also if nobody pays, so that it is paid later
        if (!CrowdPays) answer = RequestAnswer.None;
        var pass = career.Pass(song, end.Value.Stars);
        if (end.Value.Numbers.IsFullCombo) career.TakeFullCombo(song);
        if (isFirstPass) pass = pass with { Note = TakeNote(career, song) };
        Ask(career, song);
        Save(level);

        // The crowd only asks for songs that were passed before, so there is no other news about this one.
        if (answer != RequestAnswer.None) _news = new(answer == RequestAnswer.Played ? RequestWords.Thanks(asked!.Pay, career.Requests.Current, _campaign.Word) : RequestWords.Missed(asked!.Stars));
        else _news = before ?? pass with { NewBoss = stillToBeat.FirstOrDefault(boss => Bosses.Any(now => now.Id == boss.Id && now.IsBeaten))?.Name };
        _untoldPass = (song.Id, level, _news);
        var moment = career.MomentAfter(song, passed: true, wasCleared);
        return answer == RequestAnswer.Played ? moment with { RequestPay = asked!.Pay } : moment;
    }

    /// <summary>There is a tip jar. Without one the page does not show what the crowd asks for, so there is nothing to say about it.</summary>
    public bool CrowdPays { get; set; } = true;

    /// <summary>How many requests the player has played, on all difficulties.</summary>
    public int RequestsPlayed => All.Sum(career => career.Requests.Played);

    /// <summary>The player looks at this difficulty. If they have passed enough songs before there were requests, the first one comes now.</summary>
    public void AskForSong(Level level)
    {
        if (!Ask(this[level], last: null)) return;
        if (_news is not null && _news == _storyNews) return; // saving now would lose that news. The request is saved with it
        Save(level);
    }

    /// <summary>Lets the crowd ask for a song if it does not already. Without a file it would forget what it wanted, and nobody would be paid.</summary>
    private bool Ask(Career career, Song? last) =>
        _canSave && career.Requests.Ask(_pick, last, All.Where(each => each != career).Select(each => each.Requests.Line).OfType<int>());

    /// <summary>The note that the boss sends after this song, or null. Each comes once, on the first difficulty where the player gets that far.</summary>
    private BossNote? TakeNote(Career career, Song song)
    {
        var number = career.NoteAfter(song);
        var stage = career.Stages.First(each => each.Slots.Any(slot => slot.Song.Id == song.Id));
        if (number == 0 || All.Append(career).Any(each => each.NotesOf(each.Stages[stage.Number - 1]) >= number)) return null;
        career.TakeNote(stage, number);
        return new BossNote(career.Level, stage.Number, stage.Story.Lines!.NoteFrom!, stage.Story.Lines.Notes[number - 1]);
    }

    /// <summary>What the boss of this stage says before the next battle, or null for their first dare. It is another line each time, whatever the difficulty.</summary>
    public string? Rematch(Stage stage) => stage.Story.Lines?.Rematch(TimesMet(stage.Number));

    /// <summary>The boss has been introduced to the player. Whoever tries again after that has no introduction, so that does not count.</summary>
    public void BossMet(Song song, Level level)
    {
        if (this[level].Stages.FirstOrDefault(each => each.Slots.Any(slot => slot.Song.Id == song.Id && slot.Kind == SlotKind.Boss)) is not { } stage) return;
        this[level].Meet(stage);
        Save(level);
    }

    /// <summary>The careers on the difficulties that the player has played.</summary>
    public IEnumerable<Career> Played => All;

    private IEnumerable<Career> All => _saved.Keys.Select(level => this[level]);

    /// <summary>The player has lost a guitar battle, whether they try again or not. This is forgotten when the game closes.</summary>
    public void BattleLost(Song song, Level level) => _losses[(song.Id, level)] = _losses.GetValueOrDefault((song.Id, level)) + 1;

    /// <summary>Since the game was started. A boss who is tried again from the stage is not met again.</summary>
    public bool HasLostTo(Song song) => _losses.Keys.Any(lost => lost.Item1 == song.Id);

    /// <summary>How many times the player has met the boss of a stage, on all difficulties.</summary>
    /// <param name="stage">Counted from 1.</param>
    public int TimesMet(int stage) => All.Sum(career => career.TimesMet(career.Stages[stage - 1]));

    public bool CanSkip(Slot slot, Level level) =>
        this[level] is var career && career.RivalOf(slot) is { CanBeSkipped: true } && !career.IsDone(slot) && _losses.GetValueOrDefault((slot.Song.Id, level)) >= LossesToSkip;

    public void Skip(Slot slot, Level level)
    {
        if (!CanSkip(slot, level)) return;
        _news = this[level].Skip(slot);
        Save(level);
    }

    /// <summary>What the player's last song has opened, as long as they have not heard about it.</summary>
    public Slot? Opened => _news?.Next;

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
