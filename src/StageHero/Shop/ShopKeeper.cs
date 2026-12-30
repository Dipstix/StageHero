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
    private bool _hasFailed;
    private int _newTips; // from the last song

    /// <param name="saves">The folder for what the player has.</param>
    public ShopKeeper(IReadOnlyList<ShopKind> kinds, IReadOnlyList<ShopItem> items, string saves, INotice notice, Action<string> log, Action<string> logError)
    {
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
        Count(careers);
        if ((_book.LoadProblem ?? _book.SaveProblem) is { } problem) _notice.Show(problem, Tone.Problem, 20);
        else if (_book.IsNew && Money > 0 && _items.Count > 0) _notice.Show(ShopTexts.Welcome(Money), Tone.Good, 20);
    });

    /// <summary>What the player wears of a kind, or null for what the game itself has.</summary>
    private string? Worn(string kind) => _hasFailed ? null : _book.Worn(kind);

    /// <summary>A song starts, so what the last one brought is not news any more.</summary>
    public void SongStarts() => _newTips = 0;

    /// <summary>Adds to the moment on stage what the song brought.</summary>
    /// <param name="career">The one that the song is in, which has counted it already.</param>
    public EndMoment? SongEnded(EndMoment? moment, CareerBook career)
    {
        if (moment is not { Passed: true }) return moment;
        Try(() =>
        {
            var (added, trophies) = Count(new[] { career });
            _newTips += added; // a song can be played again from the stage
            moment = moment with { Extra = Tips.Added(added, trophies.Select(item => item.Name)) };
        });
        return moment;
    }

    /// <summary>What the player wears of the looks, for a career song.</summary>
    public Worn Looks => new(Worn(ShopCatalogue.IdOf(LookKind.Lane)), Worn(ShopCatalogue.IdOf(LookKind.Notes)), Worn(ShopCatalogue.IdOf(LookKind.Power)));

    /// <summary>The guitar that the player has in career songs, or null for the one of their character. One that this version of the mod does not have counts as none.</summary>
    public ShopItem? Guitar => Worn(ShopCatalogue.Guitar) is { } id ? _items.FirstOrDefault(item => item.Id == id && item.Kind == ShopCatalogue.Guitar) : null;

    /// <summary>What the window in the shop shows, or null while the shop is closed.</summary>
    public LookScene? Scene => Page is not { } page ? null : LookCatalogue.All.FirstOrDefault(look => look.Id == page.Item.Id) is { } look ? LookScene.For(look, Looks) : new LookScene(page.Item.Id, null, null, null);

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
            if (_book.SaveProblem is { } problem) _notice.Show(problem, Tone.Problem, 20);
            return true;
        }

        Page = null;
        _notice.Show(_book.IsOpen ? ShopTexts.Empty : _book.LoadProblem!, _book.IsOpen ? Tone.Plain : Tone.Problem);
        return false;
    }

    public void Leave() => Page = null;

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

    /// <summary>What everything that the player did in a career is worth.</summary>
    public static int WorthOf(CareerBook career) => Tips.For(career.Stars, career.Bosses.Count(boss => boss.IsBeaten));

    /// <summary>Puts what is new in these careers in the tip jar, and gives the player their trophies. For a career that is not being saved, that waits until it is.</summary>
    private (int Added, IReadOnlyList<ShopItem> Trophies) Count(IEnumerable<CareerBook> careers)
    {
        var saved = careers.Where(career => career.IsSaved).ToList();
        var beaten = saved.SelectMany(career => career.Bosses).Where(boss => boss.IsBeaten).Select(boss => boss.Id).ToHashSet();
        var (added, won) = _book.Earn(saved.Select(career => (career.Campaign.Key, WorthOf(career))), _items.Where(item => item.Boss is { } boss && beaten.Contains(boss)).Select(item => item.Id));
        return (added, _items.Where(item => won.Contains(item.Id)).ToList());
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
            _logError($"The tip jar and the shop are off until the game is restarted. The careers can still be played, and what they pay is counted later. {error}");
            _notice.Show(ShopTexts.Closed, Tone.Problem);
            return false;
        }
    }
}
