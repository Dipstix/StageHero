namespace StageHero.Play;

using StageHero.Careers;
using StageHero.Songs; // in here because the game has a namespace called Song, which would win over ours

/// <summary>A place to play, with the game's number for it.</summary>
public sealed record Venue(byte Id, string Name);

/// <param name="Boss">Who the player is up against, if this is a boss's song.</param>
/// <param name="Rival">Who plays against the player, if it is a guitar battle.</param>
/// <param name="Figure">The name of the model that stands on stage as the boss or rival.</param>
/// <param name="Intro">How the boss is introduced before the song.</param>
/// <param name="LastWord">What the boss says if the player loses, or null.</param>
public sealed record SongChoice(Song Song, Level Level, Venue Venue, Boss? Boss = null, Rival? Rival = null, string? Figure = null, IntroCard? Intro = null, string? LastWord = null);

/// <summary>One line of the list: a stage's title, or one of its songs.</summary>
public sealed record Line(Stage Stage, Slot? Slot);

/// <summary>The song list: what is selected, and what each button does to it. Locked songs can be looked at but not played.</summary>
public sealed class SongPicker
{
    private readonly CareerBook _book;
    private readonly IReadOnlyList<Venue> _venues;
    private readonly Dictionary<Level, Slot?> _places = new();

    private IReadOnlyList<int> _songLines = Array.Empty<int>();
    private int _place;
    private int _venue;
    private bool _orangeIsDown;

    /// <param name="venues">All of them, in the order in which the stages number them.</param>
    public SongPicker(CareerBook book, IReadOnlyList<Venue> venues, Level level)
    {
        _book = book;
        _venues = venues;
        Use(level);
    }

    public Career Career { get; private set; } = null!;

    public IReadOnlyList<Line> Lines { get; private set; } = Array.Empty<Line>();

    /// <summary>The selected line, which is always a song, or -1 if there are none.</summary>
    public int Selected => _songLines.Count == 0 ? -1 : _songLines[_place];

    public Slot? Slot => _songLines.Count == 0 ? null : Lines[Selected].Slot;

    public Venue Venue => _venues[_venue];

    /// <summary>Which of the venues that is, from 1.</summary>
    public int VenueNumber => _venue + 1;

    public int VenueCount => _venues.Count;

    /// <summary>The venue is the stage's own, not another that the player picked.</summary>
    public bool IsStageVenue => Slot is { } slot && _venue == VenueOf(slot);

    /// <summary>How many songs the player has passed on a difficulty, whether it is the chosen one or not.</summary>
    public int PassedOn(Level level) => _book[level].Stages.Sum(_book[level].Passed);

    /// <summary>What to play if green is pressed now, or null if that song is locked or the list is empty.</summary>
    public SongChoice? Choice => Slot is { } slot && Career.WhyLocked(slot) is null ? new SongChoice(slot.Song, Career.Level, Venue, BossOf(slot), Career.RivalOf(slot), FigureOf(slot), IntroOf(slot), slot.Kind == SlotKind.Boss ? StageOf(slot).Story.Lines?.Wins : null) : null;

    /// <summary>The selected song, for a part of it to be played in the list, or null. A song that is still a secret stays one.</summary>
    public Song? SongToHear => Slot is { } slot && !Career.IsHidden(slot) ? slot.Song : null;

    /// <summary>The player has lost against the selected boss often enough.</summary>
    public bool CanSkip => Slot is { } slot && _book.CanSkip(slot, Career.Level);

    /// <summary>Goes on without beating the selected boss, if the player asks for it: with green while orange is held.</summary>
    /// <returns>Whether they did.</returns>
    public bool TrySkip()
    {
        if (!_orangeIsDown || !CanSkip) return false;
        _book.Skip(Slot!, Career.Level);
        return true;
    }

    /// <summary>The player asks how they came to this stage: with yellow while orange is held. A campaign without a story only has the numbers of the tour, once it is done.</summary>
    public bool AsksForStory(MenuButton button, MenuPhase phase) => (Career.Campaign.Scenes is not null || TourNumbers.IsComplete(Career)) && _orangeIsDown && button == MenuButton.Yellow && phase == MenuPhase.Press;

    /// <summary>The player wants someone else on stage: with blue while orange is held.</summary>
    public bool AsksForCharacter(MenuButton button, MenuPhase phase) => _orangeIsDown && button == MenuButton.Blue && phase == MenuPhase.Press;

    public void Press(MenuButton button, MenuPhase phase)
    {
        if (button == MenuButton.Orange) _orangeIsDown = phase != MenuPhase.Release;
        if (phase is not (MenuPhase.Press or MenuPhase.Repeat)) return;

        // Gamepads and keyboards have jump buttons. On a guitar, orange turns a strum into one.
        if (_orangeIsDown && button == MenuButton.Up) button = MenuButton.JumpUp;
        if (_orangeIsDown && button == MenuButton.Down) button = MenuButton.JumpDown;

        switch (button)
        {
            case MenuButton.Up: Move(-1, phase); break;
            case MenuButton.Down: Move(1, phase); break;
            case MenuButton.JumpUp: Select(StartOfStage(before: _place)); break;
            case MenuButton.JumpDown: Select(StartOfNextStage()); break;
            case MenuButton.JumpStart: Select(0); break;
            case MenuButton.JumpEnd: Select(_songLines.Count - 1); break;
            case MenuButton.Yellow when phase == MenuPhase.Press: _venue = (_venue + 1) % _venues.Count; break;
            case MenuButton.Blue when phase == MenuPhase.Press: Use(Career.Level == Level.Expert ? Level.Easy : Career.Level + 1); break;
        }
    }

    /// <summary>The careers in the book are new ones. The place in the list stays the same.</summary>
    public void Refresh()
    {
        var venue = _venue;
        Use(Career.Level);
        _venue = venue;
    }

    /// <summary>The list was closed for a while, so a button may have been let go since.</summary>
    public void ForgetHeldButtons() => _orangeIsDown = false;

    /// <summary>Selects a song, for example one that has just been unlocked.</summary>
    public void Select(Slot slot) => Select(Places().FirstOrDefault(place => SlotAt(place) == slot));

    /// <summary>Each difficulty is a career of its own. It starts at the first song to pass in the furthest stage, and then keeps its place.</summary>
    private void Use(Level level)
    {
        if (Career is not null) _places[Career.Level] = Slot;

        _book.AskForSong(level);
        Career = _book[level];
        Lines = Career.Stages.SelectMany(stage => stage.Slots.Select(slot => new Line(stage, slot)).Prepend(new Line(stage, null))).ToList();
        _songLines = Enumerable.Range(0, Lines.Count).Where(line => Lines[line].Slot is not null).ToList();

        var here = Career.Current.Slots;
        var start = _places.GetValueOrDefault(level) ?? here.FirstOrDefault(slot => !Career.IsDone(slot)) ?? here.FirstOrDefault();
        _place = -1;
        if (start is null) Select(0);
        else Select(start);
    }

    private int VenueOf(Slot slot) => ((Career.Stages[slot.Stage - 1].Story.Venue ?? slot.Stage) - 1) % _venues.Count;

    /// <summary>Only a boss with a trick does something during the song.</summary>
    private Boss? BossOf(Slot slot) => slot.Kind == SlotKind.Boss && Career.Stages[slot.Stage - 1].Story is { BossName: { } name, Gimmick: { } gimmick } story
        ? new Boss(name, gimmick, story.Contender) : null;

    private IntroCard? IntroOf(Slot slot) => slot.Kind == SlotKind.Boss ? IntroCard.For(slot.Stage, Career.Campaign.StageWord, StageOf(slot).Story, _book.Rematch(StageOf(slot))) : null;

    private Stage StageOf(Slot slot) => Career.Stages[slot.Stage - 1];

    private string? FigureOf(Slot slot) => slot.Kind == SlotKind.Boss ? Career.Stages[slot.Stage - 1].Story.Figure : null;

    private void Move(int step, MenuPhase phase)
    {
        // A fresh strum goes round from one end to the other. Holding the strum bar stops at the end.
        var target = _place + step;
        if (phase == MenuPhase.Press && target < 0) target = _songLines.Count - 1;
        else if (phase == MenuPhase.Press && target >= _songLines.Count) target = 0;
        Select(target);
    }

    private void Select(int place)
    {
        var before = SlotAt(_place)?.Stage;
        _place = Math.Clamp(place, 0, Math.Max(0, _songLines.Count - 1));

        // Songs are played at their stage's own venue unless the player picks another while they are in that stage.
        if (Slot is { } slot && slot.Stage != before) _venue = VenueOf(slot);
    }

    /// <summary>The first song of the stage, or of the stage before if that is already selected.</summary>
    private int StartOfStage(int before) => Places().LastOrDefault(place => place < before && SlotAt(place)!.Stage != SlotAt(place - 1)?.Stage);

    private int StartOfNextStage() => Places().Append(_songLines.Count - 1).First(place => place >= _songLines.Count - 1 || SlotAt(place)!.Stage > Slot!.Stage);

    private IEnumerable<int> Places() => Enumerable.Range(0, _songLines.Count);

    private Slot? SlotAt(int place) => place >= 0 && place < _songLines.Count ? Lines[_songLines[place]].Slot : null;
}
