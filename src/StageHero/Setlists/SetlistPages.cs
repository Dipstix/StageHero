using StageHero.Careers;
using StageHero.Play;

namespace StageHero.Setlists;

using StageHero.Songs; // in here because the game has a namespace called Song, which would win over ours

/// <summary>The two pages for setlists, and what each button does there.</summary>
public sealed class SetlistPages
{
    private readonly INotice _notice;
    private readonly SetlistBook _book;
    private readonly IReadOnlyList<Song> _songs;

    /// <param name="songs">Every song that can be in a setlist.</param>
    public SetlistPages(IReadOnlyList<Song> songs, SetlistBook book, RandomSongs random, Level level, INotice notice)
    {
        _notice = notice;
        _songs = songs;
        _book = book;
        Menu = new SetlistMenu(book, random, level);
        if (book.Problem is { } problem) notice.Show(problem, Tone.Problem, 20);
    }

    public SetlistMenu Menu { get; }

    /// <summary>The page with all songs, or null while the other one is open.</summary>
    public SetlistEditor? Editor { get; private set; }

    public ModPage Page => Editor is null ? ModPage.Setlists : ModPage.AllSongs;

    /// <summary>The song that is selected to put in a setlist.</summary>
    public string? SongToHear => Editor?.Song.Id;

    /// <summary>What the player changes is still there after a restart.</summary>
    public bool IsSaved => _book.IsSaved;

    /// <summary>The player comes from the first page. That always leads to the setlists, also if they closed everything while they were picking songs.</summary>
    /// <param name="level">The difficulty in the game's own menus, which the player may have changed there.</param>
    public void Enter(Level level)
    {
        if (Editor is not null) BackToSetlists();
        Menu.Choose(level);
    }

    /// <summary>What to play now that green was pressed, or null. On the line for a new setlist, green makes one.</summary>
    public SetToPlay? TakeSet()
    {
        if (Menu.Line.Kind != SetKind.New) return Menu.TakeSet();
        Change();
        return null;
    }

    /// <summary>On the page with the setlists.</summary>
    /// <returns>Whether something changed.</returns>
    public bool Press(MenuButton button, MenuPhase phase)
    {
        if (button == MenuButton.Yellow && phase == MenuPhase.Press && Menu.Line.Kind != SetKind.RandomSet) return Change();
        var before = (Menu.Selected, Menu.Level, Menu.Songs);
        Menu.Press(button, phase);
        if (before == (Menu.Selected, Menu.Level, Menu.Songs)) return false;
        _notice.Clear();
        return true;
    }

    /// <summary>On the page with all songs.</summary>
    /// <returns>Whether something changed.</returns>
    public bool PressInAllSongs(MenuButton button, MenuPhase phase)
    {
        var before = (Editor!.Selected, Editor.Sorting);
        Editor.Press(button, phase);
        return before != (Editor.Selected, Editor.Sorting);
    }

    /// <summary>Puts the selected song in the setlist, or takes it out.</summary>
    /// <returns>False if it is full.</returns>
    public bool ToggleSong()
    {
        var works = Editor!.Toggle();
        if (!works) _notice.Show($"{SetlistBook.MostSongs} songs is the most for one setlist.", Tone.Plain);
        else if (_book.Problem is { } problem) _notice.Show(problem, Tone.Problem);
        else _notice.Clear();
        return works;
    }

    public void BackToSetlists()
    {
        if (Editor!.IsEmptied) _book.Remove(Editor.Setlist); // also the songs in it that are not in the game now
        Menu.Refresh(Editor.Setlist);
        Editor = null;
        _notice.Clear();
    }

    /// <summary>The pages do not hear about buttons that are let go while something else has the screen.</summary>
    public void ForgetHeldButtons() => Editor?.ForgetHeldButtons();

    private bool Change()
    {
        if (_songs.Count == 0) return false;
        if (Menu.TakeToChange() is { } setlist)
        {
            _notice.Clear();
            Editor = new SetlistEditor(_book, _songs, setlist, Menu.Level);
            return true;
        }

        if (Menu.Line.Kind == SetKind.New) _notice.Show($"{SetlistBook.MostSetlists} setlists is the most. Take all songs out of one to make room.", Tone.Plain);
        return false;
    }
}
