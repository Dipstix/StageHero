using StageHero.Achievements;
using StageHero.Careers;
using StageHero.Play;

namespace StageHero.Shop;

using StageHero.Looks; // in here because there is a namespace called Look, which would win over the type

/// <summary>
/// Counts the tips after each song and hands out the trophies, and runs the shop. <see cref="ShopPage"/> decides what each button
/// does there. Everything can be played without it, so if it fails it is off until the game is restarted.
/// </summary>
public sealed class ShopKeeper
{
    private readonly IReadOnlyList<ShopKind> _kinds;
    private readonly IReadOnlyList<ShopItem> _items;
    private readonly INotice _notice;
    private readonly Action<string> _log;
    private readonly Action<string> _logError;
    private readonly ShopBook _book;
    private readonly RandomPicks _picks;
    private const double SecondsEach = 5; // in the window, for Random

    private bool _hasFailed;
    private readonly List<Trophy> _newTrophies = new(); // that the player has not been shown
    private int _newTips; // from the last song

    /// <param name="saves">The folder for what the player has.</param>
    /// <param name="picks">What comes for a kind that is on Random. Null for chance.</param>
    public ShopKeeper(IReadOnlyList<ShopKind> kinds, IReadOnlyList<ShopItem> items, string saves, INotice notice, Action<string> log, Action<string> logError, RandomPicks? picks = null)
    {
        _picks = picks ?? new RandomPicks();
        _kinds = kinds;
        _items = items;
        _notice = notice;
        _log = log;
        _logError = logError;
        _book = new ShopBook(saves, logError);
    }

    /// <summary>The page, or null while it is not open.</summary>
    public ShopPage? Page { get; private set; }

    public int Money => _book.Money;

    /// <summary>What is in the tip jar, for the top of a page, or null if nobody knows.</summary>
    public string? TipJar => _hasFailed || !_book.IsOpen ? null : Tips.InJar(Money, _newTips);

    /// <summary>Counts what was done in these careers before, such as in an older version. Tells the player what is wrong with their file, or that this is new.</summary>
    public void Open(IReadOnlyList<CareerBook> careers) => Try(() =>
    {
        var gift = Count(careers).Gift;
        if ((_book.LoadProblem ?? _book.SaveProblem) is { } problem) _notice.Show(problem, Tone.Problem, 20);
        else if (_book.IsNew && Money > 0 && _items.Count > 0) _notice.Show(ShopTexts.Welcome(Money), Tone.Good, 20);
        else if (gift > 0) _notice.Show(ShopTexts.PaidUp(gift), Tone.Good, 20);
    });

    /// <summary>Everything that the crowd ever paid, or null if nobody knows.</summary>
    public int? EverEarned => _hasFailed || !_book.IsOpen ? null : _book.EverEarned;

    /// <summary>For the achievements.</summary>
    public ShopRecord Record => new(EverEarned ?? 0, _hasFailed ? 0 : _items.Count(item => item.Boss is null && _book.Owns(item.Id)));

    /// <summary>The trophies that the player has not been shown yet, or null.</summary>
    public NewTrophies? NewTrophies => _hasFailed || _newTrophies.Count == 0 ? null : new(_newTrophies.ToList(), _newTips);

    /// <summary>The player has seen those.</summary>
    /// <param name="wears">The one that they want to have on stage, or null.</param>
    public void TrophiesSeen(ShopItem? wears) => Try(() =>
    {
        _newTrophies.Clear();
        if (wears is null) return;
        _book.Wear(wears.Kind, wears.Id);
        if (_book.SaveProblem is { } problem) _notice.Show(problem, Tone.Problem, 20);
    });

    /// <summary>What the player wears of a kind, or null for what the game itself has. For Random it is the one of this song.</summary>
    private string? Worn(string kind) => IsRandom(kind) ? _picks.Now(kind) ?? PickNext(kind) : _hasFailed ? null : _book.Worn(kind);

    private bool IsRandom(string kind) => !_hasFailed && _book.Worn(kind) == ShopItem.RandomOf(kind);

    private string? PickNext(string kind) => _picks.Next(kind, _items.Where(item => item.Kind == kind && _book.Owns(item.Id)).Select(item => item.Id).ToList());

    /// <summary>A song starts, so what the last one brought is not news any more, and what is on Random changes. It stays the same when the song is played again from the stage.</summary>
    public void SongStarts()
    {
        _newTips = 0;
        foreach (var kind in _kinds.Where(kind => IsRandom(kind.Id))) PickNext(kind.Id);
    }

    /// <summary>Adds to the moment on stage what the song brought.</summary>
    /// <param name="career">The one that the song is in, which has counted it already.</param>
    public EndMoment? SongEnded(EndMoment? moment, CareerBook career)
    {
        if (moment is not { Passed: true }) return moment;
        Try(() =>
        {
            var (added, trophies, _) = Count(new[] { career }, moment.RequestPay);
            _newTips += added; // a song can be played again from the stage
            moment = moment with { Extra = Tips.Added(added, trophies.Select(item => item.Name), moment.IsRequest), Tips = added };
        });
        return moment;
    }

    /// <summary>What the player wears of the looks, for a career song.</summary>
    public Worn Looks => new(Worn(ShopCatalogue.IdOf(LookKind.Lane)), Worn(ShopCatalogue.IdOf(LookKind.Notes)), Worn(ShopCatalogue.IdOf(LookKind.Power)), Worn(ShopCatalogue.IdOf(LookKind.Fire)));

    /// <summary>The guitar that the player has in career songs, or null for the one of their character. One that this version of the mod does not have counts as none.</summary>
    public ShopItem? Guitar => Worn(ShopCatalogue.Guitar) is { } id ? _items.FirstOrDefault(item => item.Id == id && item.Kind == ShopCatalogue.Guitar) : null;

    /// <summary>What a page calls that guitar, or null without one.</summary>
    public string? GuitarName => IsRandom(ShopCatalogue.Guitar) ? "Random" : Guitar?.Name;

    /// <summary>The lane that the options can show: what the player wears, or else one that they have, or the first one in the shop.</summary>
    public LookScene LaneToShow
    {
        get
        {
            var lane = Worn(ShopCatalogue.IdOf(LookKind.Lane)) ?? _items.FirstOrDefault(item => item.Kind == ShopCatalogue.IdOf(LookKind.Lane) && !_hasFailed && _book.Owns(item.Id))?.Id;
            var look = LookCatalogue.All.FirstOrDefault(look => look.Id == lane) ?? LookCatalogue.All.First(look => look.Kind == LookKind.Lane);
            return LookScene.For(look, Looks);
        }
    }

    /// <summary>What the window in the shop shows, or null while the shop is closed.</summary>
    public LookScene? Scene => SceneAt(Environment.TickCount64 / 1000.0);

    /// <summary>The same at this time. For Random the player's own things take turns.</summary>
    public LookScene? SceneAt(double seconds)
    {
        if (Page is not { } page) return null;
        var id = page.Item.IsRandom && page.Yours is { Count: > 0 } yours ? yours[(int)(seconds / SecondsEach % yours.Count)].Id : page.Item.Id;
        return LookCatalogue.All.FirstOrDefault(look => look.Id == id) is { } look ? LookScene.For(look, Looks) : new LookScene(id, null, null, null);
    }

    /// <summary>The player goes into the shop.</summary>
    /// <returns>False if they cannot, and then they hear why.</returns>
    public bool Enter(IReadOnlyList<CareerBook> careers)
    {
        if (!Try(() => Page = _book.IsOpen ? new ShopPage(_book, _kinds, _items, careers.SelectMany(career => career.Bosses)) : null))
        {
            _notice.Show(ShopTexts.Closed, Tone.Problem);
            return false;
        }

        if (Page is { Kinds.Count: > 0 })
        {
            _newTips = 0; // they are here to spend it
            Try(() => _book.Tell(Payable().Select(item => item.Id))); // and can see what they can pay for
            if (_book.SaveProblem is { } problem) _notice.Show(problem, Tone.Problem, 20);
            return true;
        }

        Page = null;
        _notice.Show(_book.IsOpen ? ShopTexts.Empty : _book.LoadProblem!, _book.IsOpen ? Tone.Plain : Tone.Problem);
        return false;
    }

    public void Leave() => Page = null;

    /// <summary>What the player can pay for since the last song, or null. Each thing is only said once. If there is more than one, it is the dearest, because then they know about the others too.</summary>
    public string? TakeWithinReach()
    {
        string? text = null;
        Try(() =>
        {
            var fresh = Payable().Where(item => !_book.HasTold(item.Id)).ToList();
            if (fresh.MaxBy(item => item.Price) is not { } dearest) return;
            _book.Tell(fresh.Select(item => item.Id));
            text = ShopTexts.WithinReach(dearest);
        });
        return text;
    }

    private IEnumerable<ShopItem> Payable() => !_book.IsOpen ? Array.Empty<ShopItem>() : _items.Where(item => item.Boss is null && !_book.Owns(item.Id) && item.Price <= Money);

    /// <returns>Whether something changed.</returns>
    public bool Press(MenuButton button, MenuPhase phase)
    {
        var hasChanged = false;
        Try(() => hasChanged = Page?.Press(button, phase) ?? false);
        if (hasChanged) _notice.Clear();
        return hasChanged;
    }

    /// <summary>The player pressed green.</summary>
    public ShopStep Take()
    {
        var step = ShopStep.Nothing;
        Try(() =>
        {
            if (Page is not { } page) return;
            var (item, kind) = (page.Item, page.Kind);
            step = page.Take();
            if (step == ShopStep.Bought) _log($"Bought '{item.Id}' for {Tips.Money(item.Price)}. {Tips.Money(Money)} is left.");
            if (_book.SaveProblem is { } problem && step is not (ShopStep.Nothing or ShopStep.Asked)) _notice.Show(problem, Tone.Problem, 20);
            else if (ShopTexts.After(step, item, kind) is { } text) _notice.Show(text, step == ShopStep.Bought ? Tone.Good : Tone.Plain);
            else _notice.Clear();
        });
        return step;
    }

    /// <summary>Red says no if the player was asked something.</summary>
    /// <returns>False if it leaves the page.</returns>
    public bool Refuse() => Page?.Refuse() ?? false;

    /// <returns>False if the page cannot be shown, and then it is closed.</returns>
    public bool Show(Action<ShopPage, int> draw) => Page is { } page && Try(() => draw(page, Money));

    /// <summary>What all stars and bosses of a career are worth. The requests are apart from that.</summary>
    public static int WorthOf(CareerBook career)
    {
        var stages = career.Campaign.Stages.Count;
        return career.PaidSongs.Sum(song => Tips.ForSong(song, stages)) + career.StagesOfBeatenBosses.Sum(stage => Tips.ForBoss(stage, stages));
    }

    /// <summary>Puts what is new in these careers in the tip jar, and gives the player their trophies. For a career that is not being saved, that waits until it is.</summary>
    /// <param name="requestPay">What the crowd pays for the request that the player has just played, in the only one of these careers.</param>
    /// <returns>How much went in, the new trophies, and how much of the money is for what an older version paid less for.</returns>
    private (int Added, IReadOnlyList<ShopItem> Trophies, int Gift) Count(IEnumerable<CareerBook> careers, int requestPay = 0)
    {
        var saved = careers.Where(career => career.IsSaved).ToList();
        var beaten = saved.SelectMany(career => career.Bosses).Where(boss => boss.IsBeaten).Select(boss => boss.Id).ToHashSet();
        var gift = saved.Where(career => _book.WasPaidLess(career.Campaign.Key, Tips.Rates)).Sum(career => GiftOf(career));
        var sources = saved.SelectMany(career => new[] { (career.Campaign.Key, WorthOf(career)), (RequestsOf(career), RequestsWorth(career, requestPay)) });
        var (added, won) = _book.Earn(sources, _items.Where(item => item.Boss is { } boss && beaten.Contains(boss)).Select(item => item.Id),
            (saved.Select(career => (career.Campaign.Key, WorthBefore(career))), Tips.Rates));
        var trophies = _items.Where(item => won.Contains(item.Id)).ToList();
        foreach (var boss in saved.SelectMany(career => career.Bosses))
        {
            var left = trophies.Where(item => item.Boss == boss.Id).ToList();
            if (left.Count > 0 && _newTrophies.All(trophy => trophy.Boss != boss.Id)) _newTrophies.Add(new Trophy(boss.Id, boss.Name, left));
        }

        return (added, trophies, gift);
    }

    /// <summary>What the higher pay adds to what this career has already paid.</summary>
    private int GiftOf(CareerBook career)
    {
        var paid = Math.Max(_book.EarnedFrom(career.Campaign.Key), WorthBefore(career));
        return Math.Max(paid, WorthOf(career)) - paid;
    }

    /// <summary>What all stars and bosses of a career were worth when it was last counted.</summary>
    private int WorthBefore(CareerBook career)
    {
        var (key, bosses) = (career.Campaign.Key, career.StagesOfBeatenBosses.Count());
        var paid = _book.EarnedFrom(key);
        if (_book.RatesOf(key) is >= Tips.RatesOfTests and < Tips.Rates) return paid;
        // the last versions did not always write down that a boss pays double since then, but what was paid shows it
        return Math.Clamp(paid, Tips.Before(career.PaidSongs, bosses, _book.RatesOf(key)), Tips.Before(career.PaidSongs, bosses, int.MaxValue));
    }

    /// <summary>What the player's file calls the requests of a career.</summary>
    private static string RequestsOf(CareerBook career) => $"{career.Campaign.Key}.requests";

    /// <summary>A career that was begun again has forgotten its requests. The one that was just played is paid all the same, because the page has promised that.</summary>
    private int RequestsWorth(CareerBook career, int pay) => Math.Max(career.RequestsPlayed * Tips.LeastPerRequest, _book.EarnedFrom(RequestsOf(career)) + pay);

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
            _logError($"The tip jar and the shop are off until the game is restarted. The careers can still be played, and what they pay is counted later. {error}");
            _notice.Show(ShopTexts.Closed, Tone.Problem);
            return false;
        }
    }
}
