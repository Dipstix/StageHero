using StageHero.Careers;
using StageHero.Songs;

namespace StageHero.Achievements;

/// <summary>What the player has bought, which only the shop knows.</summary>
/// <param name="Earned">Everything that was ever in the tip jar.</param>
/// <param name="Bought">How many of the things for sale they have.</param>
public readonly record struct ShopRecord(int Earned, int Bought);

/// <summary>
/// What the player has done, worked out from what is saved anyway. So everything from before there were achievements counts.
/// A song counts once, with its most stars on any difficulty.
/// </summary>
public sealed class PlayerRecord
{
    private readonly Dictionary<string, (SlotKind Kind, int Stars)> _songs = new();
    private readonly HashSet<(string Career, Level Level)> _complete = new();
    private readonly HashSet<string> _withEverySong = new(), _bosses = new();
    private readonly Dictionary<string, int> _encores = new();

    public PlayerRecord(IEnumerable<CareerBook> careers, ShopRecord shop)
    {
        Shop = shop;
        foreach (var book in careers.Where(book => book.IsSaved))
        {
            var key = book.Campaign.Key;
            foreach (var song in book.PaidSongs) _songs[song.Id] = (song.Kind, Math.Max(song.Stars, _songs.TryGetValue(song.Id, out var known) ? known.Stars : 0));
            _bosses.UnionWith(book.Bosses.Where(boss => boss.IsBeaten).Select(boss => boss.Id));
            Requests += book.RequestsPlayed;
            _encores[key] = book.PaidSongs.Where(song => song.Kind == SlotKind.Encore).Select(song => song.Id).Distinct().Count();
            foreach (var career in book.Played)
            {
                if (TourNumbers.IsComplete(career)) _complete.Add((key, career.Level));
                if (career.Slots.Any() && career.Slots.All(slot => career.Stars(slot.Song) is not null)) _withEverySong.Add(key);
                HasCleanStage |= career.Stages.Any(stage => stage.Slots.Count > 0 && stage.Slots.All(slot => career.Stars(slot.Song) >= 5));
            }
        }
    }

    public ShopRecord Shop { get; }

    public int Songs => _songs.Count;

    public int Stars => _songs.Values.Sum(song => Math.Clamp(song.Stars, 0, 5));

    public int Requests { get; }

    /// <summary>Five stars for every song of one stage, on one difficulty.</summary>
    public bool HasCleanStage { get; }

    public int WithFiveStars(SlotKind? kind = null) => _songs.Values.Count(song => song.Stars >= 5 && (kind is null || song.Kind == kind));

    public int Of(SlotKind kind) => _songs.Values.Count(song => song.Kind == kind);

    /// <summary>How many of these bosses are beaten, on any difficulty.</summary>
    public int Beaten(IEnumerable<string?> bosses) => bosses.OfType<string>().Count(_bosses.Contains);

    public int BossesBeaten => _bosses.Count;

    /// <summary>On how many of the difficulties from this one on a career is complete.</summary>
    public int Complete(string career, Level from = Level.Easy) => _complete.Count(each => each.Career == career && each.Level >= from);

    /// <summary>Every song of this career is passed on one difficulty, also the secret ones.</summary>
    public bool HasEverySong(string career) => _withEverySong.Contains(career);

    public int EncoresOf(string career) => _encores.GetValueOrDefault(career);
}
