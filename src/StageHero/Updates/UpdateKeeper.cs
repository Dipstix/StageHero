using StageHero.Careers;
using StageHero.Play;

namespace StageHero.Updates;

/// <summary>The player's own setting.</summary>
/// <param name="TurnOff">For good. Throws if that cannot be saved.</param>
public sealed record UpdateSetting(Func<bool> IsOn, Action TurnOff);

/// <summary>
/// Finds out once, after the game has started, whether there is a newer version, and tells the player on the first page until
/// they have opened the page about it. It asks on another thread, and at most once a day. If that fails, only the log says so.
/// </summary>
public sealed class UpdateKeeper
{
    private readonly ReleaseVersion? _own;
    private readonly bool _hasCampaigns;
    private readonly UpdateBook _book;
    private readonly UpdateSetting _setting;
    private readonly Func<CancellationToken, Task<ReleaseVersion>> _ask;
    private readonly Action<string> _open;
    private readonly INotice _notice;
    private readonly Action<string> _log;
    private readonly Action<string> _logError;
    private readonly Func<DateTimeOffset> _clock;
    private readonly CancellationTokenSource _stop = new();
    private Task<string>? _looking; // nothing else may use the book until it is done
    private bool _isReady;
    private bool _isQuiet; // until the game is closed

    /// <param name="own">The version that the player has.</param>
    /// <param name="hasCampaigns">It is the one with the Guitar Hero careers.</param>
    /// <param name="saves">The folder for the file of this.</param>
    /// <param name="ask">Gives the newest version. It is called on another thread.</param>
    /// <param name="open">Opens an address in the browser.</param>
    public UpdateKeeper(string own, bool hasCampaigns, string saves, UpdateSetting setting, Func<CancellationToken, Task<ReleaseVersion>> ask, Action<string> open,
        INotice notice, Action<string> log, Action<string> logError, Func<DateTimeOffset>? clock = null)
    {
        _own = ReleaseVersion.Read(own);
        _hasCampaigns = hasCampaigns;
        _book = new UpdateBook(saves);
        _setting = setting;
        _ask = ask;
        _open = open;
        _notice = notice;
        _log = log;
        _logError = logError;
        _clock = clock ?? (() => DateTimeOffset.UtcNow);
    }

    /// <summary>The page, or null if it was not opened yet.</summary>
    public UpdatePage? Page { get; private set; }

    /// <summary>The version to tell the player about, or null.</summary>
    private ReleaseVersion? News => _isReady && !_isQuiet && _setting.IsOn() && _own is { } own && _book.Latest is { } latest && latest.IsNewerThan(own)
        && !(_book.Dismissed is { } dismissed && !latest.IsNewerThan(dismissed)) ? latest : null;

    /// <summary>Call this every frame.</summary>
    /// <param name="isIdle">The game has started, and the player is in its menus.</param>
    /// <param name="songIsOn">Nothing may be asked now.</param>
    public void Update(bool isIdle, bool songIsOn)
    {
        if (_isReady) return;
        if (_looking is null)
        {
            if (isIdle && !songIsOn && _own is not null && _setting.IsOn()) _looking = Task.Run(Look);
            return;
        }

        if (songIsOn && !_stop.IsCancellationRequested) _stop.Cancel();
        if (!_looking.IsCompleted) return;
        _isReady = true;
        _log(_looking.Result);
    }

    /// <summary>The line about a newer version, or null if there is none or something else has to be read first.</summary>
    /// <param name="message">What the page says now, or an empty text.</param>
    public string? LineBeside(string message) => message == "" && News is { } latest ? UpdateTexts.IsOut(latest, _own!.Value) : null;

    /// <summary>The player wants to know more. After that the first page does not mention it until the game is started again.</summary>
    /// <param name="message">What the page says now, or an empty text.</param>
    /// <returns>False if there is nothing to know.</returns>
    public bool Enter(string message)
    {
        if (LineBeside(message) is null) return false;
        Page = new UpdatePage(News!.Value, _hasCampaigns);
        _isQuiet = true;
        return true;
    }

    /// <summary>The player pressed green.</summary>
    /// <returns>The page to go to.</returns>
    public ModPage Take()
    {
        if (Page is not { } page) return ModPage.Start;
        switch (page.Line.Choice)
        {
            case UpdateChoice.Site:
                if (Try(() => _open(page.Line.Address), "The browser could not be opened.")) _notice.Show(UpdateTexts.IsOpen(page.Line.Title), Tone.Good, 10);
                else _notice.Show(UpdateTexts.NoBrowser, Tone.Problem, 10);
                return ModPage.Updates;
            case UpdateChoice.NotThisVersion:
                if (Try(() => _book.Dismiss(page.Latest), "It could not be saved that the player does not want this version.")) _notice.Show(UpdateTexts.Dismissed(page.Latest), Tone.Plain);
                else _notice.Show(UpdateTexts.NotOff, Tone.Problem, 10);
                return ModPage.Start;
            default:
                if (Try(_setting.TurnOff, "The setting for new versions could not be saved.")) _notice.Show(UpdateTexts.Off, Tone.Plain, 15);
                else _notice.Show(UpdateTexts.NotOff, Tone.Problem, 10);
                return ModPage.Start;
        }
    }

    /// <summary>On another thread. The time is saved before the question, so that it cannot be asked twice on one day, whatever happens.</summary>
    /// <returns>What to write in the log. It has no names of servers or folders, because players share their log.</returns>
    private async Task<string> Look()
    {
        try
        {
            _book.Load();
            var now = _clock();
            if (!_book.IsDue(now)) return "GitHub was already asked for the newest Stage Hero in the last 24 hours.";
            _book.Asks(now);
            var latest = await _ask(_stop.Token);
            _book.Found(latest);
            return $"The newest Stage Hero is {latest}.";
        }
        catch (Exception error) { return $"Could not find out whether there is a newer Stage Hero ({error.GetType().Name}). It is tried again another day."; }
    }

    private bool Try(Action action, string problem)
    {
        try
        {
            action();
            return true;
        }
        catch (Exception error)
        {
            _logError($"{problem} {error}");
            return false;
        }
    }
}
