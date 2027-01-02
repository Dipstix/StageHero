namespace StageHero.Careers;

using StageHero.Songs; // in here because the game has a namespace called Song, which would win over ours

/// <summary>What the crowd wants to hear again.</summary>
/// <param name="Slot">A song that the player has passed.</param>
/// <param name="Stars">How many stars they ask for, or 0 if any pass will do.</param>
/// <param name="Wish">Their words, in one line.</param>
/// <param name="Pay">What they pay for it.</param>
public sealed record Request(Slot Slot, int Stars, string Wish, int Pay);

/// <summary>What a song did for the request.</summary>
public enum RequestAnswer { None, Missed, Played }

/// <summary>The requests of one career, as its file has them.</summary>
/// <param name="Played">How many the player has played so far. Each has paid once.</param>
/// <param name="Song">The one that they ask for now, or null.</param>
/// <param name="Lines">The numbers of the last few wishes, in their order. The last one is that of the song.</param>
public sealed record SavedRequests(int Played, string? Song = null, int Stars = 0, IReadOnlyList<int>? Lines = null);

/// <summary>
/// The crowd asks for one song that the player has passed on this difficulty, and pays for it. There is always just one, and it waits
/// until it is played, however long that takes. It never asks for more than one star above the player's best. If the player passes the
/// song with fewer stars than that, the crowd settles for one star less, so nobody is stuck with a wish that is too hard.
/// </summary>
public sealed class Requests
{
    /// <summary>How many songs the crowd must know before it asks for one.</summary>
    public const int SongsToBegin = 3;

    /// <summary>A wish does not come again within this many.</summary>
    public const int LinesApart = 10;

    private const int MostStars = 5;

    private readonly IReadOnlyList<Slot> _songs;
    private readonly IReadOnlyDictionary<string, int> _best;
    private readonly List<int> _lines;
    private readonly int _stages;
    private string? _song;
    private int _stars;

    /// <param name="slots">All songs of the career. Bosses, encores and secret songs are never asked for.</param>
    /// <param name="best">The most stars of each passed song. This changes while the player goes on.</param>
    /// <param name="stages">How many stages the career has.</param>
    public Requests(IEnumerable<Slot> slots, IReadOnlyDictionary<string, int> best, SavedRequests? saved, int stages)
    {
        _stages = stages;
        _songs = slots.Where(slot => slot.Kind == SlotKind.Song).ToList();
        _best = best;
        _lines = (saved?.Lines ?? Array.Empty<int>()).TakeLast(LinesApart).ToList();
        Played = Math.Clamp(saved?.Played ?? 0, 0, 1_000_000); // nobody plays more than that, so a higher number is from a file that somebody has changed
        (_song, _stars) = (saved?.Song, Math.Clamp(saved?.Stars ?? 0, 0, MostStars));
    }

    public int Played { get; private set; }

    /// <summary>The number of the wish that is up now, or null.</summary>
    public int? Line => Current is null ? null : _lines[^1];

    /// <summary>What the crowd wants now, or null for nothing. A wish that is not fair, for example because somebody has changed the file, does not count.</summary>
    public Request? Current => _song is { } id && _lines.Count > 0 && _songs.FirstOrDefault(slot => slot.Song.Id == id) is { } slot && _best.TryGetValue(id, out var best) && _stars <= best + 1
        ? new Request(slot, _stars, RequestWords.Wish(_lines[^1], _stars, best), Shop.Tips.ForRequest(slot.Stage, _stages, _stars)) : null;

    /// <summary>The player has passed a song. This comes before their best stars change.</summary>
    public RequestAnswer Answer(Song song, int stars)
    {
        if (Current is not { } request || request.Slot.Song.Id != song.Id) return RequestAnswer.None;
        if (stars < request.Stars)
        {
            _stars--;
            return RequestAnswer.Missed;
        }

        Played++;
        _song = null;
        return RequestAnswer.Played;
    }

    /// <summary>Thinks of a new wish if there is none.</summary>
    /// <param name="pick">Gives a number from 0 up to, but not including, the one that it gets.</param>
    /// <param name="last">The song that the player has just played, which nobody wants again at once.</param>
    /// <param name="taken">Wishes that are up somewhere else.</param>
    /// <returns>Whether there is a new one.</returns>
    public bool Ask(Func<int, int> pick, Song? last, IEnumerable<int> taken)
    {
        if (Current is not null) return false;
        var known = _songs.Where(slot => _best.ContainsKey(slot.Song.Id)).ToList();
        if (known.Count < SongsToBegin) return false;

        var songs = known.Where(slot => slot.Song.Id != last?.Id).ToList();
        _song = songs[pick(songs.Count)].Song.Id;
        var best = Math.Clamp(_best[_song], 0, MostStars);
        var isOther = pick(3) == 0; // one more star, or for who has them all any pass
        _stars = !isOther ? best : best == MostStars ? 0 : best + 1;

        var used = _lines.TakeLast(LinesApart - 1).Concat(taken).ToHashSet();
        var lines = Enumerable.Range(0, RequestWords.Count).Where(line => !used.Contains(line)).ToList();
        _lines.Add(lines[pick(lines.Count)]);
        if (_lines.Count > LinesApart) _lines.RemoveAt(0);
        return true;
    }

    /// <summary>Null as long as nobody has asked for anything.</summary>
    public SavedRequests? Save() => Played == 0 && _song is null ? null : new(Played, _song, _stars, _lines.ToList());
}
