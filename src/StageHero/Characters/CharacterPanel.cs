using StageHero.Careers;
using StageHero.Play;

namespace StageHero.Characters;

/// <summary>
/// Lets the player pick who plays in each campaign. <see cref="CharacterPage"/> decides what each button does, and
/// <see cref="CharacterView"/> draws it. Everything can be played without it, so if it fails it is off until the game is
/// restarted, and the usual character plays.
/// </summary>
internal sealed class CharacterPanel
{
    private readonly SongPlayer _player;
    private readonly string _saves;
    private readonly Notice _notice;
    private readonly CharacterView _view = new();
    private PickBook? _book;
    private Closet? _closet;
    private CharacterPage? _page;
    private (Campaign Campaign, Pick? Pick, string Text)? _onStage;
    private bool _hasFailed;

    /// <param name="saves">The folder for the player's picks.</param>
    public CharacterPanel(SongPlayer player, string saves, Notice notice)
    {
        _player = player;
        _saves = saves;
        _notice = notice;
    }

    /// <summary>The player can pick someone.</summary>
    public bool Works => _player.Casting is not null && !_hasFailed && _book is not null && _closet is not null;

    /// <summary>The player was on their way to the campaign when the page opened.</summary>
    public bool IsOnTheWay { get; private set; }

    /// <summary>Looks who and what the player has. Do this each time that Stage Hero opens.</summary>
    public void Refresh()
    {
        if (_player.Casting is null) return;
        Try(() =>
        {
            _onStage = null;
            _closet = Wardrobe.Read();
            if (_book is not null) return;
            _book = new PickBook(_saves, Plugin.Logger.LogError);
            ShowProblem();
        });
    }

    /// <summary>The player has never said who plays in this campaign, and there is someone to pick.</summary>
    public bool MustAsk(Campaign campaign) => Works && _closet!.People.Count > 0 && _book![campaign] is null;

    /// <summary>Who plays in this campaign, in one line, or null if the player cannot pick that.</summary>
    public string? OnStage(Campaign campaign)
    {
        if (!Works) return null;
        var pick = _book![campaign];
        if (_onStage is { } known && known.Campaign == campaign && known.Pick == pick) return known.Text;
        Try(() => _onStage = (campaign, pick, CharacterTexts.OnStage(campaign, pick, _closet!, Wardrobe.NameOf)));
        return _onStage?.Text;
    }

    /// <summary>Why the one that the player picked does not play, or null if they do.</summary>
    public string? WhyMissing(Campaign campaign)
    {
        string? reason = null;
        if (Works) Try(() => reason = CharacterTexts.Missing(_book![campaign], _closet!, Wardrobe.NameOf));
        return reason;
    }

    /// <summary>Who plays in the songs of this campaign, or null for the same people as always.</summary>
    public Cast? CastFor(Campaign campaign) => Works && _book![campaign] is { } pick ? new Cast(campaign.Name, pick) : null;

    /// <param name="isOnTheWay">The player goes on to the campaign from here.</param>
    public void Open(Campaign campaign, bool isOnTheWay)
    {
        IsOnTheWay = isOnTheWay;
        Try(() =>
        {
            _page = new CharacterPage(campaign, _closet!, _book![campaign], isOnTheWay);
            ShowProblem();
        });
    }

    /// <returns>Whether something changed.</returns>
    public bool Press(MenuButton button, MenuPhase phase)
    {
        var hasChanged = false;
        Try(() => hasChanged = _page?.Press(button, phase) ?? false);
        return hasChanged;
    }

    /// <summary>The player wants the selected one.</summary>
    public void Pick() => Save(_page?.Pick);

    /// <summary>The player wants no change. On their way to the campaign they are not asked again after this.</summary>
    public void Keep()
    {
        if (IsOnTheWay) Save(new Pick(null, null));
    }

    /// <summary>The page does not hear about buttons that are let go while something else has the screen.</summary>
    public void ForgetHeldButtons() => _page?.ForgetHeldButtons();

    /// <returns>False if it cannot be shown.</returns>
    public bool Show(bool venuesAreOff, bool greenWorks, double now) => Try(() => _view.Show(_page!, venuesAreOff, _notice, greenWorks, now));

    public void Hide() => _view.Hide();

    private void Save(Pick? pick)
    {
        if (_page is not { } page || pick is null) return;
        Try(() =>
        {
            _book!.Set(page.Campaign, pick);
            Plugin.Logger.LogInfo($"On stage in {page.Campaign.Name} from now on: {(pick.Character is null ? "the usual character" : $"'{pick.Character}', with {(pick.Guitar is null ? "the usual guitar" : $"'{pick.Guitar}'")}")}.");
            ShowProblem();
        });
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
            _view.Hide();
            Plugin.Logger.LogError($"You cannot pick a character until the game is restarted, and the usual one plays. The careers can still be played. {error}");
            return false;
        }
    }
}
