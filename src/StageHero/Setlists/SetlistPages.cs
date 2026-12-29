using StageHero.Careers;
using StageHero.Play;
using StageHero.Songs;

namespace StageHero.Setlists;

/// <summary>The two pages for setlists, and what each button does there.</summary>
internal sealed class SetlistPages
{
    private readonly Notice _notice;
    private readonly SetlistBook _book;
    private readonly SetlistMenu _menu;
    private readonly IReadOnlyList<Songs.Song> _songs;
    private readonly SetlistView _view = new();
    private readonly SetlistEditorView _editorView = new();
    private SetlistEditor? _editor;

    /// <param name="saves">The folder for the player's setlists.</param>
    public SetlistPages(string saves, Notice notice)
    {
        _notice = notice;
        _songs = SongReader.ReadAll();
        _book = new SetlistBook(_songs, saves, Plugin.Logger.LogError);
        _menu = new SetlistMenu(_book, new RandomSongs(_songs, new Random()), SongPlayer.PlayersLevel());
        if (_book.Problem is { } problem) _notice.Show(problem, Tone.Problem, 20);
    }

    public ModPage Page => _editor is null ? ModPage.Setlists : ModPage.AllSongs;

    /// <summary>The song that is selected to put in a setlist.</summary>
    public string? SongToHear => _editor?.Song.Id;

    public void Show(bool greenWorks, double now)
    {
        if (_editor is null)
        {
            _editorView.Hide();
            _view.Show(_menu, _notice, greenWorks, now);
        }
        else
        {
            _view.Hide();
            _editorView.Show(_editor, _notice, now);
        }
    }

    public void Hide()
    {
        _view.Hide();
        _editorView.Hide();
    }

    /// <summary>What to play now that green was pressed, or null. On the line for a new setlist, green makes one.</summary>
    public SetToPlay? TakeSet()
    {
        if (_menu.Line.Kind != SetKind.New) return _menu.TakeSet();
        Change();
        return null;
    }

    /// <summary>On the page with the setlists.</summary>
    /// <returns>Whether something changed.</returns>
    public bool Press(MenuButton button, MenuPhase phase)
    {
        if (button == MenuButton.Yellow && phase == MenuPhase.Press && _menu.Line.Kind != SetKind.RandomSet) return Change();
        var before = (_menu.Selected, _menu.Level, _menu.Songs);
        _menu.Press(button, phase);
        if (before == (_menu.Selected, _menu.Level, _menu.Songs)) return false;
        _notice.Clear();
        return true;
    }

    /// <summary>On the page with all songs.</summary>
    /// <returns>Whether something changed.</returns>
    public bool PressInAllSongs(MenuButton button, MenuPhase phase)
    {
        var before = (_editor!.Selected, _editor.Sorting);
        _editor.Press(button, phase);
        return before != (_editor.Selected, _editor.Sorting);
    }

    /// <summary>Puts the selected song in the setlist, or takes it out.</summary>
    /// <returns>False if it is full.</returns>
    public bool ToggleSong()
    {
        var works = _editor!.Toggle();
        if (!works) _notice.Show($"{SetlistBook.MostSongs} songs is the most for one setlist.", Tone.Plain);
        else if (_book.Problem is { } problem) _notice.Show(problem, Tone.Problem);
        else _notice.Clear();
        return works;
    }

    public void BackToSetlists()
    {
        _menu.Refresh(_editor!.Setlist);
        _editor = null;
        _notice.Clear();
    }

    public void ForgetHeldButtons() => _editor?.ForgetHeldButtons();

    private bool Change()
    {
        if (_songs.Count == 0) return false;
        if (_menu.TakeToChange() is { } setlist)
        {
            _notice.Clear();
            _editor = new SetlistEditor(_book, _songs, setlist, _menu.Level);
            return true;
        }

        if (_menu.Line.Kind == SetKind.New) _notice.Show($"{SetlistBook.MostSetlists} setlists is the most. Take all songs out of one to make room.", Tone.Plain);
        return false;
    }
}
