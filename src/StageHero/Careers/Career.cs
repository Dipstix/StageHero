namespace StageHero.Careers;

using StageHero.Songs; // in here because the game has a namespace called Song, which would win over ours

public enum SlotKind { Song, Boss, Encore, Secret }

/// <summary>A song's place in a stage. Only normal songs are numbered.</summary>
public sealed record Slot(int Stage, SlotKind Kind, int Number, Song Song);

/// <summary>One stage, numbered from 1, with the songs that the game has now.</summary>
public sealed record Stage(int Number, StageStory Story, IReadOnlyList<Slot> Slots)
{
    public string Title => Story.Title;

    public string? BossName => Story.BossName;
}

/// <summary>What kind of message it is, which decides how it looks.</summary>
public enum Tone { Good, Plain, Problem }

/// <summary>Where the player reads short messages.</summary>
public interface INotice
{
    void Show(string text, Tone tone, double seconds = 6);

    void Clear();
}

/// <summary>What a song led to: a message, and the song to go to next, or null to stay at this one.</summary>
/// <param name="NewBoss">The name of a boss who is beaten for the first time on any difficulty, or null.</param>
/// <param name="Note">What the boss of the stage has sent, or null.</param>
public sealed record CareerNews(string Text, Slot? Next = null, Tone Tone = Tone.Good, string? NewBoss = null, BossNote? Note = null);

/// <summary>
/// The career on one difficulty. Passing enough songs opens the stage's boss, beating the boss opens the next stage, and
/// passing every song opens the stage's secret ones. In some campaigns a stage has an encore, which comes after the
/// boss or takes its place, and then the encore opens the next stage. A stage can also have neither, and then enough songs do that.
/// </summary>
public sealed class Career
{
    private const string EncoreCall = "The crowd wants an encore!";

    private readonly List<StageSongs> _layout;
    /// <summary>The game counts a sixth star for a very high score, and shows five golden ones for it.</summary>
    public const int GoldStars = 6;

    private readonly Dictionary<string, int> _stars;
    private readonly HashSet<string> _skipped, _fullCombos;
    private readonly Dictionary<string, int> _met, _notes; // by the name of the boss's figure
    private int _told;

    /// <param name="saved">The player's progress, or null to start a new career.</param>
    public Career(Campaign campaign, IReadOnlyList<Song> songs, Level level, SavedCareer? saved = null)
    {
        Campaign = campaign;
        Level = level;
        _stars = new Dictionary<string, int>(saved?.Stars ?? new());
        _skipped = new HashSet<string>(saved?.Skipped ?? Array.Empty<string>());
        _fullCombos = new HashSet<string>(saved?.FullCombos ?? Array.Empty<string>());
        (_met, _notes) = (new(saved?.Met ?? new()), new(saved?.Notes ?? new()));

        var playable = SongOrder.EasiestFirst(songs, level);
        var byId = playable.ToDictionary(song => song.Id);
        var onlyBegun = saved is { Told: > 0, Stars.Count: 0 }; // nothing depends on its order yet, so songs that the game has now can still take their place in it
        _layout = (campaign.Songs ?? (onlyBegun ? null : saved?.Stages) ?? StageSongs.Divide(playable, campaign.Stages.Count)).ToList();
        foreach (var song in playable.Where(song => !_layout.Any(stage => stage.Has(song.Id)))) AddSecret(song, byId);

        Stages = campaign.Stages.Select((story, i) => new Stage(i + 1, story, SlotsOf(i + 1, _layout[i], byId))).ToList();
        Requests = new Requests(Slots, _stars, saved?.Requests, Stages.Count);

        // A career from before there were scenes goes on with the next one, not with all that it has missed.
        _told = saved?.Told ?? (_stars.Count > 0 ? ClearedStages + 1 : 0);
    }

    public Campaign Campaign { get; }

    public Level Level { get; }

    public IReadOnlyList<Stage> Stages { get; }

    public IEnumerable<Slot> Slots => Stages.SelectMany(stage => stage.Slots);

    /// <summary>The scene that the player has come to and has not seen yet, or null. Of more than one it is the last, because the others are old news. The opening is only for who has not passed a song yet.</summary>
    public ScenePage? DueScene => Campaign.Scenes is not null && _told <= ClearedStages && (ClearedStages > 0 || _stars.Count == 0) ? PageOf(ClearedStages) : null;

    /// <summary>The scene that led to this stage, and for the last one also how it ended. Nothing if the player is not that far.</summary>
    public IReadOnlyList<ScenePage> ScenesOf(Stage stage)
    {
        if (Campaign.Scenes is null || !IsOpen(stage)) return Array.Empty<ScenePage>();
        var isTheEnd = stage.Number == Stages.Count && IsCleared(stage);
        return isTheEnd ? new[] { PageOf(stage.Number - 1), PageOf(stage.Number) } : new[] { PageOf(stage.Number - 1) };
    }

    /// <summary>The player has seen the scene that was due.</summary>
    public void SceneTold() => _told = Math.Max(_told, ClearedStages + 1);

    /// <summary>The number of the last one that is cleared, or 0.</summary>
    private int ClearedStages => Stages.LastOrDefault(IsCleared)?.Number ?? 0;

    private ScenePage PageOf(int cleared) => new(Campaign.Scenes![cleared], cleared == 0 ? null : Campaign.Scenes[cleared - 1].Band, cleared < Stages.Count ? Stages[cleared] : null, cleared, Stages.Count);

    public int Passed(Stage stage) => stage.Slots.Count(IsPassed);

    /// <summary>The furthest stage the player can play.</summary>
    public Stage Current => Stages.Last(IsOpen);

    /// <summary>The most stars the player passed this song with, or null if they have not passed it.</summary>
    public int? Stars(Song song) => _stars.TryGetValue(song.Id, out var stars) ? stars : null;

    /// <summary>All five stars of this song are gold, by the same rule as in the game's own lists: only the score counts, and a full combo has a sign of its own.</summary>
    public bool IsGold(Song song) => Stars(song) >= GoldStars;

    /// <summary>The player has once passed this song with every note hit and no strum too many.</summary>
    public bool IsFullCombo(Song song) => _fullCombos.Contains(song.Id);

    /// <summary>They have done that now. It stays, however they play the song after this.</summary>
    public void TakeFullCombo(Song song) => _fullCombos.Add(song.Id);

    /// <summary>The player went on without beating this boss, and has not beaten them since.</summary>
    public bool IsSkipped(Slot slot) => _skipped.Contains(slot.Song.Id);

    /// <summary>It is no longer in the way of what comes next.</summary>
    public bool IsDone(Slot slot) => IsPassed(slot) || IsSkipped(slot);

    /// <summary>The player has passed the song of this stage's boss, whether the game still has it or not.</summary>
    public bool HasBeatenBoss(Stage stage) => _layout[stage.Number - 1].Boss is { } boss && _stars.ContainsKey(boss);

    public bool IsSkipped(Stage stage) => stage.Slots.Any(IsSkipped);

    /// <summary>How often the boss of this stage has come on stage on this difficulty. One who was beaten before this was counted has at least been there once.</summary>
    public int TimesMet(Stage stage) => Math.Max(Read(_met, stage), HasBeatenBoss(stage) ? 1 : 0);

    /// <summary>The boss of this stage has come on stage and has said something.</summary>
    public void Meet(Stage stage) => Write(_met, stage, TimesMet(stage) + 1);

    /// <summary>How many notes of this stage's boss the player has got on this difficulty.</summary>
    public int NotesOf(Stage stage) => Read(_notes, stage);

    /// <summary>The player gets this note, and none before it any more.</summary>
    public void TakeNote(Stage stage, int number) => Write(_notes, stage, number);

    /// <summary>Which note the boss sends now that this song is passed for the first time, from 1, or 0 for none.</summary>
    public int NoteAfter(Song song)
    {
        var slot = Find(song);
        var stage = Stages[slot.Stage - 1];
        if (slot.Kind != SlotKind.Song || stage.Story.Lines is not { } lines || IsCleared(stage) || SongsToGo(stage) == 0) return 0;
        var (number, rest) = Math.DivRem(SongsNeeded(stage) - SongsToGo(stage), BossLines.SongsForNote);
        return rest == 0 && number <= lines.Notes.Length ? number : 0;
    }

    // Nobody meets a boss that often, so a higher number is from a file that somebody has changed.
    private static int Read(IReadOnlyDictionary<string, int> of, Stage stage) => stage.Story.Figure is { } figure ? Math.Clamp(of.GetValueOrDefault(figure), 0, 1_000_000) : 0;

    private static void Write(Dictionary<string, int> of, Stage stage, int number)
    {
        if (stage.Story.Figure is { } figure) of[figure] = number;
    }

    /// <summary>What the crowd wants to hear again on this difficulty.</summary>
    public Requests Requests { get; }

    /// <summary>Who plays against the player in this song, if it is a guitar battle.</summary>
    public Rival? RivalOf(Slot slot) => slot.Kind == SlotKind.Boss ? Stages[slot.Stage - 1].Story.Rival : null;

    /// <summary>A stage that the player has passed songs in stays open, whatever a game update does to the one before it.</summary>
    public bool IsOpen(Stage stage) => stage.Number == 1 || IsCleared(Stages[stage.Number - 2]) || _stars.Keys.Any(_layout[stage.Number - 1].Has);

    /// <summary>The boss is out of the way. Without a boss, enough other songs will do. An encore is extra, except the one that ends a career.</summary>
    public bool IsCleared(Stage stage) => IsOpen(stage) &&
        (HasBeatenBoss(stage) || stage.Slots.Any(slot => IsLast(slot) && IsDone(slot))
            || _layout[stage.Number - 1].Last is { } last && _stars.ContainsKey(last) || HasNoEnd(stage) && SongsToGo(stage) == 0);

    /// <summary>Who the player has to beat next in this stage, or null if an encore comes next.</summary>
    public string? NextBoss(Stage stage) => HasEncore(stage) && Of(stage, SlotKind.Boss).All(IsDone) ? null : stage.BossName;

    public bool HasEncore(Stage stage) => stage.Slots.Any(slot => slot.Kind == SlotKind.Encore);

    /// <summary>The player can play the encore, and has not passed it yet.</summary>
    public bool EncoreIsWaiting(Stage stage) => Of(stage, SlotKind.Encore).Any(slot => !IsPassed(slot) && WhyLocked(slot) is null);

    /// <summary>No single song ends this stage, because it has no boss or the game no longer has their song. So enough other songs open the next one.</summary>
    public bool HasNoEnd(Stage stage) => !stage.Slots.Any(IsLast);

    /// <summary>What the end of this stage leads to, such as "open stage 3".</summary>
    public string WhatOpens(Stage stage) => stage.Number < Stages.Count ? $"open {Campaign.Word} {stage.Number + 1}" : "complete the career";

    /// <summary>The player only finds out which song it is when it opens.</summary>
    public bool IsHidden(Slot slot) => slot.Kind is SlotKind.Encore or SlotKind.Secret && WhyLocked(slot) is not null;

    /// <summary>How many songs open the boss, of which the player has still to pass <see cref="SongsToGo"/>.</summary>
    public int SongsNeeded(Stage stage) => _layout[stage.Number - 1].Songs.Count is var songs ? Math.Min(Campaign.SongsBeforeBoss(Level, songs), songs) : 0;

    /// <summary>How many more songs the player has to pass before the boss opens.</summary>
    public int SongsToGo(Stage stage)
    {
        // Passed songs that the game no longer has still count.
        var ids = _layout[stage.Number - 1].Songs;
        var left = Of(stage, SlotKind.Song).Count(slot => !IsPassed(slot));
        return Math.Clamp(SongsNeeded(stage) - ids.Count(_stars.ContainsKey), 0, left);
    }

    /// <summary>The same in words, such as "9 songs" or "3 more songs".</summary>
    public string ToGo(Stage stage)
    {
        var left = SongsToGo(stage);
        return $"{left} {(left < SongsNeeded(stage) ? "more " : "")}{(left == 1 ? "song" : "songs")}";
    }

    /// <summary>What the player has to do before they can play this, or null if they can play it now.</summary>
    public string? WhyLocked(Slot slot)
    {
        if (IsDone(slot)) return null;

        var stage = Stages[slot.Stage - 1];
        if (!IsOpen(stage))
        {
            var before = Stages[slot.Stage - 2];
            var how = HasNoEnd(before) ? $"Pass {ToGo(before)} in {Campaign.Word} {before.Number}" : $"Beat {before.BossName}";
            return $"{how} to {WhatOpens(before)}.";
        }

        return slot.Kind switch
        {
            SlotKind.Boss when SongsToGo(stage) > 0 => $"Pass {ToGo(stage)} in this {Campaign.Word} to face {stage.BossName}.",
            SlotKind.Encore when NextBoss(stage) is { } boss => $"Beat {boss} to open the encore.",
            SlotKind.Encore when SongsToGo(stage) > 0 => $"Pass {ToGo(stage)} in this {Campaign.Word} to open the encore.",
            SlotKind.Secret when !Of(stage, SlotKind.Song).All(IsPassed) => "Pass every numbered song in this stage to open its secret song.",
            _ => null,
        };
    }

    /// <summary>Goes on without beating this boss. The player can still do that later.</summary>
    public CareerNews Skip(Slot slot)
    {
        _skipped.Add(slot.Song.Id);
        var stage = Stages[slot.Stage - 1];
        return new($"{stage.BossName} is skipped. {WhatIsOpen(stage)}", Of(stage, SlotKind.Encore).Concat(Stages[stage.Number].Slots).FirstOrDefault(each => !IsDone(each) && WhyLocked(each) is null), Tone.Plain);
    }

    public CareerNews Pass(Song song, int stars)
    {
        var slot = Find(song);
        var stage = Stages[slot.Stage - 1];
        var wasCleared = IsCleared(stage);
        var isFirstPass = Stars(song) is null;
        var locked = Slots.Where(each => WhyLocked(each) is not null).ToList();
        var wasSkipped = _skipped.Remove(song.Id);
        _stars[song.Id] = Math.Max(stars, Stars(song) ?? 0);
        var opened = locked.Where(each => WhyLocked(each) is null).ToList();

        if (!wasCleared && IsCleared(stage))
        {
            return stage.Number == Stages.Count
                ? new($"Career complete on {Level}! {(Level < Level.Expert ? $"Ready for {Level + 1}?" : "There is nothing harder. We looked.")}")
                : new($"{(slot.Kind == SlotKind.Boss ? $"You beat {stage.BossName}!" : "Passed!")} {WhatIsOpen(stage)}", opened.FirstOrDefault(each => each.Kind == SlotKind.Encore || each.Stage > stage.Number));
        }

        return opened.FirstOrDefault() switch
        {
            _ when wasSkipped => new($"You beat {stage.BossName} after all!"),
            { Kind: SlotKind.Boss } boss => new($"Passed! {stage.BossName} is waiting for you.", boss),
            { Kind: SlotKind.Encore } encore => new($"Passed! {EncoreCall}", encore),
            { Kind: SlotKind.Secret } secret => new($"All {Of(stage, SlotKind.Song).Count()} songs passed! The secret song is open: {secret.Song.Title}", IsCleared(stage) ? secret : Of(stage, SlotKind.Boss).FirstOrDefault() ?? secret),
            _ when slot.Kind == SlotKind.Encore && isFirstPass => new("What an encore!", Slots.FirstOrDefault(each => each.Stage > stage.Number && !IsDone(each) && WhyLocked(each) is null)),
            _ when SongsToGo(stage) > 0 => new($"Passed! {ToGo(stage)} {ToWhat(stage)}.", isFirstPass ? NextToPass(song) : null),
            _ => new("Passed!", isFirstPass ? NextToPass(song) : null),
        };
    }

    /// <summary>The next song in the same stage that the player can play and has not passed, starting again at the top after the last one.</summary>
    private Slot? NextToPass(Song song)
    {
        var slots = Stages[Find(song).Stage - 1].Slots;
        var here = slots.ToList().FindIndex(slot => slot.Song.Id == song.Id);
        return slots.Skip(here + 1).Concat(slots.Take(here)).FirstOrDefault(slot => !IsDone(slot) && WhyLocked(slot) is null);
    }

    /// <summary>What to tell a player who failed this song.</summary>
    public string WhenFailed(Song song, bool canSkip = false) => Find(song) switch
    {
        { Kind: SlotKind.Boss } boss when canSkip => $"{Stages[boss.Stage - 1].BossName} wins again. Try once more, or skip the battle: hold orange and press green.",
        var slot when IsPassed(slot) => "Forget that one. Your earlier pass still counts.",
        { Kind: SlotKind.Boss } boss => $"{Stages[boss.Stage - 1].BossName} wins this time. Try again!",
        _ => "Not this time. Call it a sound check, and go again!",
    };

    /// <summary>What the player sees on stage after a song that counted, whether they passed or failed.</summary>
    /// <param name="wasCleared">The stage was already behind them before this song.</param>
    public EndMoment MomentAfter(Song song, bool passed, bool wasCleared = false)
    {
        var slot = Find(song);
        var stage = Stages[slot.Stage - 1];
        var isBoss = slot.Kind == SlotKind.Boss;
        if (!passed) return new(false, Campaign.FailLine, isBoss ? $"{stage.BossName} wins this time" : "The crowd has tuned out");
        if (HasNoEnd(stage) && IsCleared(stage) && !wasCleared) return Opening(Campaign.PassLine);
        if (slot.Kind is SlotKind.Boss or SlotKind.Encore)
        {
            var title = isBoss ? stage.Story.WinLine : "What an encore!";
            var isTheEnd = IsLast(slot) && stage.Number == Stages.Count;
            if (isBoss && stage.Story.Lines is { } lines && (wasCleared || !isTheEnd)) return new(true, title, BossLines.Quote(lines.Loses), isTheEnd ? MomentSize.Career : MomentSize.Boss); // the page says what has opened
            if (wasCleared) return new(true, title, song.Title, MomentSize.Boss); // nothing opens a second time
            return IsLast(slot) ? Opening(title) : new(true, title, EncoreCall, MomentSize.Boss);
        }

        return new(true, Campaign.PassLine,
            IsCleared(stage) ? song.Title
            : SongsToGo(stage) > 0 ? $"{ToGo(stage)} {ToWhat(stage)}"
            : NextBoss(stage) is { } boss ? $"{boss} is waiting for you" : EncoreCall);

        EndMoment Opening(string title) => stage.Number == Stages.Count
            ? new(true, title, $"Career complete on {Level}", MomentSize.Career) { EndsCareer = true }
            : new(true, title, WhatIsOpen(stage), MomentSize.Boss);
    }

    public bool IsCleared(Song song) => IsCleared(Stages[Find(song).Stage - 1]);

    private string WhatIsOpen(Stage stage) => $"{Campaign.StageWord} {stage.Number + 1} is open{(EncoreIsWaiting(stage) ? ", and the crowd wants an encore!" : $": {Stages[stage.Number].Title}")}";

    /// <summary>What a stage's normal songs lead to.</summary>
    private string ToWhat(Stage stage) => HasNoEnd(stage) ? $"to {WhatOpens(stage)}" : NextBoss(stage) is { } boss ? $"to face {boss}" : "until the encore";

    /// <summary>This song opens the next stage, or ends the career.</summary>
    private bool IsLast(Slot slot) => slot.Kind == SlotKind.Boss || slot.Kind == SlotKind.Encore && slot.Stage == Stages.Count && !Of(Stages[^1], SlotKind.Boss).Any();

    public SavedCareer Save() => new(_layout, new Dictionary<string, int>(_stars), _skipped.Count == 0 ? null : _skipped.ToList(), Campaign.Scenes is null ? null : _told, Copy(_met), Copy(_notes), Requests.Save(), _fullCombos.Count == 0 ? null : _fullCombos.ToList());

    private static Dictionary<string, int>? Copy(Dictionary<string, int> of) => of.Count == 0 ? null : new(of);

    private Slot Find(Song song) => Slots.First(slot => slot.Song.Id == song.Id);

    private bool IsPassed(Slot slot) => _stars.ContainsKey(slot.Song.Id);

    private static IEnumerable<Slot> Of(Stage stage, SlotKind kind) => stage.Slots.Where(slot => slot.Kind == kind);

    /// <summary>A song the game added after this career began joins the first stage that is hard enough for it.</summary>
    private void AddSecret(Song song, IReadOnlyDictionary<string, Song> byId)
    {
        var stage = _layout.FindIndex(each => byId.Values.Any(other => each.Has(other.Id) && other.Rating(Level) >= song.Rating(Level)));
        if (stage < 0) stage = _layout.Count - 1;
        _layout[stage] = _layout[stage] with { Secrets = _layout[stage].Secrets.Append(song.Id).ToList() };
    }

    /// <summary>Leaves out songs that the game no longer has. They stay in the saved career in case they come back.</summary>
    private static IReadOnlyList<Slot> SlotsOf(int stage, StageSongs songs, IReadOnlyDictionary<string, Song> byId)
    {
        return Known(songs.Songs.ToArray()).Select((song, i) => new Slot(stage, SlotKind.Song, i + 1, song))
            .Concat(Known(songs.Boss).Select(song => new Slot(stage, SlotKind.Boss, 0, song)))
            .Concat(Known(songs.Encore).Select(song => new Slot(stage, SlotKind.Encore, 0, song)))
            .Concat(Known(songs.Secrets.ToArray()).Select(song => new Slot(stage, SlotKind.Secret, 0, song)))
            .ToList();

        IEnumerable<Song> Known(params string?[] ids) => ids.OfType<string>().Where(byId.ContainsKey).Select(each => byId[each]);
    }
}
