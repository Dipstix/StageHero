using StageHero.Play;

namespace StageHero.Setlists;

using StageHero.Songs; // in here because the game has a namespace called Song, which would win over ours

public enum SetKind { RandomSong, RandomSet, Own, New }

/// <summary>One line of the page.</summary>
/// <param name="Setlist">Only for one that the player made.</param>
public sealed record SetLine(SetKind Kind, Setlist? Setlist = null);

/// <summary>Songs to play in a row.</summary>
public sealed record SetToPlay(string Name, IReadOnlyList<Song> Songs, Level Level);

/// <summary>The setlists page: a random song, a random set, the player's own setlists, and a new one.</summary>
public sealed class SetlistMenu
{
    public const int RandomSetSize = 5;

    private readonly SetlistBook _book;
    private readonly RandomSongs _random;
    private int _place;
    private IReadOnlyList<Song> _set = Array.Empty<Song>();

    public SetlistMenu(SetlistBook book, RandomSongs random, Level level)
    {
        _book = book;
        _random = random;
        Level = level;
        Refresh();
        Shuffle();
    }

    public Level Level { get; private set; }

    public IReadOnlyList<SetLine> Lines { get; private set; } = Array.Empty<SetLine>();

    public int Selected => _place;

    public SetLine Line => Lines[_place];

    /// <summary>What the selected line has, in the order in which it is played. A random song stays a surprise.</summary>
    public IReadOnlyList<Song> Songs => SongsOf(Line);

    /// <summary>How many songs a random one is picked from.</summary>
    public int SongsToPickFrom => _random.CountOn(Level);

    /// <summary>How many songs of the selected setlist are not in the game now, or have no guitar part on this difficulty.</summary>
    public int Missing => Line.Setlist is { } own ? own.Songs.Count - PlayableIn(own).Count : 0;

    public bool CanPlay => Line.Kind switch
    {
        SetKind.New => false,
        SetKind.RandomSong => SongsToPickFrom > 0,
        _ => PlayableIn(Line).Count > 0,
    };

    /// <summary>Whether green or yellow starts to change a setlist here.</summary>
    public bool CanChange => Line.Kind == SetKind.Own || (Line.Kind == SetKind.New && !_book.IsFull);

    public IReadOnlyList<Song> SongsOf(SetLine line) => line switch
    {
        { Setlist: { } own } => _book.SongsIn(own),
        { Kind: SetKind.RandomSet } => _set,
        _ => Array.Empty<Song>(),
    };

    /// <summary>What to play if green is pressed now, or null for nothing. Asking for it picks the random songs, so ask once.</summary>
    public SetToPlay? TakeSet()
    {
        if (!CanPlay) return null;
        switch (Line.Kind)
        {
            case SetKind.RandomSong:
                return new SetToPlay("Random song", _random.Pick(1, Level), Level);
            case SetKind.RandomSet:
                var set = new SetToPlay("Random set", _set, Level);
                Shuffle(); // the next one is another
                return set;
            default:
                return new SetToPlay(Line.Setlist!.Name, PlayableIn(Line), Level);
        }
    }

    /// <summary>Gives the selected setlist to change, or a new one, or null if there is none here.</summary>
    public Setlist? TakeToChange()
    {
        if (!CanChange) return null;
        return Line.Setlist ?? _book.Add();
    }

    /// <summary>The player has changed the setlists.</summary>
    /// <param name="last">The one that they were changing, to go to that.</param>
    public void Refresh(Setlist? last = null)
    {
        _book.Tidy();
        Lines = new[] { new SetLine(SetKind.RandomSong), new SetLine(SetKind.RandomSet) }.Concat(_book.Setlists.Select(list => new SetLine(SetKind.Own, list))).Append(new SetLine(SetKind.New)).ToList();
        var at = last is null ? -1 : Lines.ToList().FindIndex(line => ReferenceEquals(line.Setlist, last));
        _place = at >= 0 ? at : Math.Min(_place, Lines.Count - 1);
    }

    public void Press(MenuButton button, MenuPhase phase)
    {
        if (phase is not (MenuPhase.Press or MenuPhase.Repeat)) return;
        var isPress = phase == MenuPhase.Press;
        switch (button)
        {
            case MenuButton.Up: _place = Steps.Move(_place, -1, Lines.Count, isPress); break;
            case MenuButton.Down: _place = Steps.Move(_place, 1, Lines.Count, isPress); break;
            case MenuButton.JumpStart or MenuButton.JumpUp: _place = 0; break;
            case MenuButton.JumpEnd or MenuButton.JumpDown: _place = Lines.Count - 1; break;
            case MenuButton.Yellow when isPress && Line.Kind == SetKind.RandomSet: Shuffle(); break;
            case MenuButton.Blue when isPress:
                Level = Level == Level.Expert ? Level.Easy : Level + 1;
                Shuffle(); // a set for one difficulty may not go from easy to hard on another
                break;
        }
    }

    private void Shuffle() => _set = _random.Pick(RandomSetSize, Level);

    private IReadOnlyList<Song> PlayableIn(SetLine line) => SongsOf(line).Where(song => song.Rating(Level) is not null).ToList();

    private IReadOnlyList<Song> PlayableIn(Setlist own) => PlayableIn(new SetLine(SetKind.Own, own));
}
