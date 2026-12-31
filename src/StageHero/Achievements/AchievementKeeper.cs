using StageHero.Careers;

namespace StageHero.Achievements;

/// <summary>Finds out what the player has reached, and tells them once. Nobody needs it to play, so if it fails it is off until the game is restarted.</summary>
public sealed class AchievementKeeper
{
    private const int MostLetters = 90; // of the line on stage

    private readonly AchievementBook _book;
    private readonly Func<IReadOnlyList<CareerBook>> _careers;
    private readonly Func<ShopRecord> _shop;
    private readonly Action<string> _logError;
    private readonly HashSet<Feat> _feats = new();
    private readonly HashSet<string> _byOneSong = new(); // the ids of what a song has brought
    private readonly List<Achievement> _untold = new();
    private string? _welcome;
    private bool _hasFailed;

    /// <param name="folder">Where the file is.</param>
    /// <param name="all">Every achievement that there is with these careers.</param>
    public AchievementKeeper(string folder, IReadOnlyList<Achievement> all, Func<IReadOnlyList<CareerBook>> careers, Func<ShopRecord> shop, Action<string> logError)
    {
        (All, _careers, _shop, _logError) = (all, careers, shop, logError);
        _book = new AchievementBook(folder, logError);
    }

    public IReadOnlyList<Achievement> All { get; }

    /// <summary>The page, or null while it is not open.</summary>
    public AchievementPage? Page { get; private set; }

    public bool Works => !_hasFailed;

    /// <summary>For the first page, or null if this is off.</summary>
    public string? Summary => _hasFailed ? null : $"{All.Count(each => _book.Has(each.Id))} of {All.Count}";

    /// <summary>Counts what was done before, such as in an older version.</summary>
    public void Open() => Try(() =>
    {
        var wasNew = _book.IsNew;
        var fresh = _book.Add(Reached());
        if (!wasNew) _untold.AddRange(fresh);
        else _welcome = fresh.Count > 0 ? $"New: achievements! What you have done so far gives you {fresh.Count} of {All.Count}." : null;
    });

    /// <summary>Looks at the careers and the shop again, and adds to the moment on stage what the player has reached.</summary>
    /// <param name="song">The song, or null if that could not be read.</param>
    public EndMoment? SongEnded(EndMoment? moment, IEnumerable<Feat> feats, SongPlayed? song = null)
    {
        if (moment is not { Passed: true }) return moment;
        Try(() =>
        {
            _feats.UnionWith(feats);
            Count(song);
            if (_book.Add(Reached()) is { Count: > 0 } fresh) moment = moment with { Extra = WithNames(moment.Extra, fresh) };
        });
        return moment;
    }

    /// <summary>The crowd gave up. Whatever this brings is said in the menu, because on stage there is a bigger problem.</summary>
    public void SongFailed(SongPlayed? song) => Try(() =>
    {
        Count(song);
        _untold.AddRange(_book.Add(Reached()));
    });

    private void Count(SongPlayed? song)
    {
        if (song is null) return;
        foreach (var (name, more) in Counters.Of(song)) _book.Count(name, more);
        _byOneSong.UnionWith(All.Where(each => each.When?.Invoke(song) == true).Select(each => each.Id));
    }

    /// <summary>Something happened away from a career song.</summary>
    public void Happened(Feat? feat = null) => Try(() =>
    {
        if (feat is { } done) _feats.Add(done);
        _untold.AddRange(_book.Add(Reached()));
    });

    /// <summary>What the player does not know yet, once, or null.</summary>
    public string? TakeNews()
    {
        var text = _welcome ?? (_untold.Count == 0 ? null : _untold.Count == 1 ? $"Achievement: {_untold[0].Name}! {_untold[0].About}" : $"{_untold.Count} new achievements: {_untold[0].Name}, {_untold[1].Name}{(_untold.Count > 2 ? " and more" : "")}");
        _welcome = null;
        _untold.Clear();
        return text;
    }

    /// <summary>The player opens the page.</summary>
    /// <returns>False if they cannot.</returns>
    public bool Enter() => Try(() =>
    {
        _untold.AddRange(_book.Add(Reached()));
        var record = Record();
        Page = new AchievementPage(All.Select(each => new AchievementLine(each, _book.Has(each.Id), _book.Has(each.Id) ? each.Goal : each.Progress(record))).ToList(), _book.IsSaved);
    });

    public void Leave() => Page = null;

    private PlayerRecord Record() => new(_careers(), _shop(), _book.Counts);

    private IEnumerable<Achievement> Reached()
    {
        var record = Record();
        return All.Where(each => each.IsReached(record) || each.Feat is { } feat && _feats.Contains(feat) || _byOneSong.Contains(each.Id));
    }

    /// <summary>With as many names as there is room for.</summary>
    private static string WithNames(string? extra, IReadOnlyList<Achievement> fresh)
    {
        var start = extra is null ? "" : $"{extra}  |  ";
        var many = fresh.Count == 1 ? "New achievement" : $"{fresh.Count} new achievements";
        var full = $"{start}{(fresh.Count == 1 ? "Achievement" : "Achievements")}: {string.Join(", ", fresh.Select(each => each.Name))}";
        return full.Length <= MostLetters ? full : start + many;
    }

    /// <returns>False if it failed, now or before.</returns>
    private bool Try(Action action)
    {
        if (_hasFailed) return false;
        try
        {
            action();
            return true;
        }
        catch (Exception error)
        {
            _hasFailed = true;
            Page = null;
            _logError($"The achievements are off until the game is restarted. The careers can still be played, and what they lead to is counted later. {error}");
            return false;
        }
    }
}
