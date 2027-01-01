using StageHero.Careers;
using StageHero.Play;

namespace StageHero.Characters;

/// <summary>
/// When the player is asked who plays in a campaign, and where they go from there. <see cref="CharacterPage"/> decides what each
/// button does on the page itself. Everything can be played without it, so if it fails it is off until the game is restarted,
/// the player goes on to where they were going, and their usual character plays.
/// </summary>
public sealed class CharacterPicker
{
    private readonly Func<Closet> _read;
    private readonly Func<string, string?> _nameOf;
    private readonly string _saves;
    private readonly INotice _notice;
    private readonly Action<string> _log;
    private readonly Action<string> _logError;
    private PickBook? _book;
    private Closet? _closet;
    private (Campaign Campaign, Pick? Pick, string? Guitar, string Text)? _onStage;
    private ModPage _next; // where green leads
    private ModPage _back; // where red leads
    private string? _kept;
    private bool _hasFailed;

    /// <param name="read">Looks who and what the player has.</param>
    /// <param name="nameOf">The name of a character, also if the player does not have it, or null if the game does not know it.</param>
    /// <param name="saves">The folder for the player's picks.</param>
    public CharacterPicker(Func<Closet> read, Func<string, string?> nameOf, string saves, INotice notice, Action<string> log, Action<string> logError)
    {
        _read = read;
        _nameOf = nameOf;
        _saves = saves;
        _notice = notice;
        _log = log;
        _logError = logError;
    }

    /// <summary>The name of the guitar that the player has from the shop, or null. It goes before the one that they picked.</summary>
    public Func<string?> GuitarFromShop { get; set; } = () => null;

    /// <summary>The player can pick someone.</summary>
    public bool Works => !_hasFailed && _book is not null && _closet is not null;

    /// <summary>The page, or null while it is not open.</summary>
    public CharacterPage? Page { get; private set; }

    /// <summary>Looks again who and what the player has. Without this the player cannot pick anyone.</summary>
    public void Refresh() => Try(() =>
    {
        _onStage = null;
        _closet = _read();
        if (_book is not null) return;
        _book = new PickBook(_saves, _logError);
        ShowProblem();
    });

    /// <summary>Who plays in this campaign, in one line, or null if the player cannot pick that.</summary>
    public string? OnStage(Campaign campaign)
    {
        if (!Works) return null;
        var pick = _book![campaign];
        var guitar = GuitarFromShop();
        if (_onStage is { } known && known.Campaign == campaign && known.Pick == pick && known.Guitar == guitar) return known.Text;
        return Try(() => _onStage = (campaign, pick, guitar, CharacterTexts.OnStage(campaign, pick, _closet!, _nameOf, guitar))) ? _onStage!.Value.Text : null;
    }

    /// <summary>The same in as few words as possible, for a page that has more to say.</summary>
    public string? Who(Campaign campaign)
    {
        string? who = null;
        return Works && Try(() => who = CharacterTexts.Who(_book![campaign], _closet!)) ? who : null;
    }

    /// <summary>Who plays in the songs of this campaign, or null for the same people as always.</summary>
    public Cast? CastFor(Campaign campaign) => Works && _book![campaign] is { } pick && (pick.Boss is null || _closet!.FindBoss(pick.Boss) is not null) ? new Cast(campaign.Name, pick) : null;

    /// <summary>The same, for a picture of them.</summary>
    public Pick LookFor(Campaign campaign) => CastFor(campaign)?.Pick ?? new Pick(null, null, null);

    /// <summary>The player chose this campaign. If they have never picked anyone for it, they are asked first.</summary>
    /// <returns>The page to go to.</returns>
    public ModPage Enter(Campaign campaign)
    {
        if (!Works) return ModPage.Campaign;
        var pick = _book![campaign];
        if (pick is null && _closet!.People.Count > 0) return Open(campaign, ModPage.Campaign, ModPage.Start);
        Try(() =>
        {
            if (CharacterTexts.Missing(pick, _closet!, _nameOf, GuitarFromShop()) is { } reason) _notice.Show(reason, Tone.Plain, 12);
        });
        return ModPage.Campaign;
    }

    /// <summary>The player wants to pick someone else.</summary>
    /// <param name="from">The page they are on. Both green and red lead back to it.</param>
    /// <returns>The page to go to.</returns>
    public ModPage Change(Campaign campaign, ModPage from) => Works ? Open(campaign, from, from) : from;

    /// <returns>Whether something changed.</returns>
    public bool Press(MenuButton button, MenuPhase phase)
    {
        var hasChanged = false;
        Try(() => hasChanged = Page?.Press(button, phase) ?? false);
        return hasChanged;
    }

    /// <summary>Whether green does something on the page.</summary>
    public bool CanTake => Page is { IsLocked: false };

    /// <summary>The player wants the selected one. Only if <see cref="CanTake"/>.</summary>
    /// <returns>The page to go to.</returns>
    public ModPage Take()
    {
        if (Page is { } page) Try(() => Save(page));
        Page = null;
        return _next;
    }

    /// <summary>The player leaves the page without choosing. If they were asked, that happens again next time.</summary>
    /// <returns>The page to go to.</returns>
    public ModPage Close()
    {
        var back = Page is null ? ModPage.Start : _back;
        Page = null;
        _next = ModPage.Start;
        return back;
    }

    /// <summary>The page does not hear about buttons that are let go while something else has the screen.</summary>
    public void ForgetHeldButtons() => Page?.ForgetHeldButtons();

    /// <param name="draw">Gets the page and the line below it.</param>
    /// <returns>The page to go to, which is another one if this one cannot be shown.</returns>
    public ModPage Show(bool venuesAreOff, Action<CharacterPage, string> draw) =>
        Page is { } page && Try(() => draw(page, CharacterTexts.Hint(page, _kept, venuesAreOff, GuitarFromShop()))) ? ModPage.Characters : _next;

    private ModPage Open(Campaign campaign, ModPage next, ModPage back)
    {
        (_next, _back) = (next, back);
        var works = Try(() =>
        {
            var old = _book![campaign];
            _kept = CharacterTexts.Kept(old, _closet!, _nameOf);
            Page = new CharacterPage(campaign, _closet!, old);
            _notice.Clear(); // it was about the page before this
            ShowProblem();
        });
        return works ? ModPage.Characters : next;
    }

    private void Save(CharacterPage page)
    {
        var pick = page.Pick;
        if (!page.IsOnStageNow) _log($"On stage in {page.Campaign.Name} from now on: {(pick.Boss is { } boss ? $"the boss '{boss}'" : pick.Character is null ? "the usual character" : $"'{pick.Character}', with {(pick.Guitar is null ? "the usual guitar" : $"'{pick.Guitar}'")}")}.");
        _book!.Set(page.Campaign, pick); // also if it is the same, because it may not have been saved the last time
        ShowProblem();
    }

    private void ShowProblem()
    {
        if (_book!.Problem is { } problem) _notice.Show(problem, Tone.Problem, 20);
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
            _logError($"You cannot pick a character until the game is restarted, and the usual one plays. The careers can still be played. {error}");
            _notice.Show("You cannot pick a character now. See BepInEx\\LogOutput.log.", Tone.Problem);
            return false;
        }
    }
}
