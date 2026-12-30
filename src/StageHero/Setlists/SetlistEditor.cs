using StageHero.Play;

namespace StageHero.Setlists;

using StageHero.Songs; // in here because the game has a namespace called Song, which would win over ours

public enum SongSorting { Title, Artist, Intensity, Length }

/// <summary>The page where the player puts songs in a setlist: all songs, sorted, and which of them are in it.</summary>
public sealed class SetlistEditor
{
    private readonly SetlistBook _book;
    private readonly IReadOnlyList<Song> _all;
    private readonly Level _level;
    private readonly Setlist _before;
    private int _place;
    private bool _orangeIsDown;

    public SetlistEditor(SetlistBook book, IReadOnlyList<Song> songs, Setlist setlist, Level level)
    {
        _book = book;
        _all = songs;
        _level = level;
        Setlist = _before = setlist;
        Songs = Sorted();
    }

    /// <summary>How it is now.</summary>
    public Setlist Setlist { get; private set; }

    public SongSorting Sorting { get; private set; }

    public IReadOnlyList<Song> Songs { get; private set; }

    public int Selected => _place;

    public Song Song => Songs[_place];

    public Level Level => _level;

    /// <summary>The songs of the setlist, in the order in which they are played.</summary>
    public IReadOnlyList<Song> Chosen => _book.SongsIn(Setlist);

    public bool IsFull => Chosen.Count >= SetlistBook.MostSongs;

    /// <summary>How many songs of the setlist are not in the game now.</summary>
    public int Gone => Setlist.Songs.Count - Chosen.Count;

    /// <summary>The player took out every song that they can see, and so wants to be rid of the setlist.</summary>
    public bool IsEmptied => Chosen.Count == 0 && !ReferenceEquals(Setlist, _before);

    /// <summary>The place of a song in the setlist from 1, or null if it is not in it.</summary>
    public int? PlaceOf(Song song) => Chosen.TakeWhile(chosen => chosen != song).Count() is var before && before < Chosen.Count ? before + 1 : null;

    /// <summary>Puts the selected song in, or takes it out.</summary>
    /// <returns>False if the setlist is full.</returns>
    public bool Toggle()
    {
        var before = Setlist;
        Setlist = _book.Toggle(Setlist, Song);
        return !ReferenceEquals(before, Setlist);
    }

    public void ForgetHeldButtons() => _orangeIsDown = false;

    public void Press(MenuButton button, MenuPhase phase)
    {
        if (button == MenuButton.Orange) _orangeIsDown = phase != MenuPhase.Release;
        if (phase is not (MenuPhase.Press or MenuPhase.Repeat)) return;
        var isPress = phase == MenuPhase.Press;

        // Gamepads and keyboards have jump buttons. On a guitar, orange turns a strum into one.
        if (_orangeIsDown && button == MenuButton.Up) button = MenuButton.JumpUp;
        if (_orangeIsDown && button == MenuButton.Down) button = MenuButton.JumpDown;
        switch (button)
        {
            case MenuButton.Up: _place = Steps.Move(_place, -1, Songs.Count, isPress); break;
            case MenuButton.Down: _place = Steps.Move(_place, 1, Songs.Count, isPress); break;
            case MenuButton.JumpUp: _place = Steps.StartOfGroup(_place - 1, i => GroupOf(Songs[i])); break;
            case MenuButton.JumpDown: _place = Steps.StartOfNextGroup(_place, Songs.Count, i => GroupOf(Songs[i])); break;
            case MenuButton.JumpStart: _place = 0; break;
            case MenuButton.JumpEnd: _place = Songs.Count - 1; break;
            case MenuButton.Blue when isPress:
                var song = Song;
                Sorting = (SongSorting)(((int)Sorting + 1) % Enum.GetValues<SongSorting>().Length);
                Songs = Sorted();
                _place = Songs.ToList().IndexOf(song);
                break;
        }
    }

    /// <summary>What songs that belong together in this sorting have in common, such as their first letter.</summary>
    public string GroupOf(Song song) => Sorting switch
    {
        SongSorting.Title => Letter(song.Title),
        SongSorting.Artist => Letter(song.Artist),
        SongSorting.Length => $"{(int)(song.Seconds / 60)} min",
        _ => song.Rating(_level) is { } rating ? $"{(int)rating}" : "-",
    };

    private IReadOnlyList<Song> Sorted()
    {
        var byTitle = InOrder(_all, song => song.Title);
        return (Sorting switch
        {
            SongSorting.Artist => InOrder(byTitle, song => song.Artist),
            SongSorting.Intensity => byTitle.OrderBy(song => song.Rating(_level) ?? float.MaxValue),
            SongSorting.Length => byTitle.OrderBy(song => song.Seconds),
            _ => byTitle.AsEnumerable(),
        }).ToList();

        // First by letter, so that all songs with the same one are together.
        static IOrderedEnumerable<Song> InOrder(IEnumerable<Song> songs, Func<Song, string> text) => songs
            .OrderBy(song => Letter(text(song)) != "#").ThenBy(song => Letter(text(song)), StringComparer.InvariantCulture)
            .ThenBy(song => Bare(text(song)), StringComparer.InvariantCultureIgnoreCase);
    }

    private static string Letter(string text) => Steps.Letter(Bare(text));

    /// <summary>"The" does not count, as in a record shop.</summary>
    private static string Bare(string text) => text.StartsWith("The ", StringComparison.OrdinalIgnoreCase) ? text[4..] : text;
}
