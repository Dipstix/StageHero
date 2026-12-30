using StageHero.Play;

namespace StageHero.Updates;

/// <summary>Connects <see cref="UpdateKeeper"/> and its page to the other pages. Nobody needs it to play, so if it fails it is off until the game is restarted.</summary>
internal sealed class UpdatePanel
{
    private readonly UpdateKeeper _keeper;
    private readonly Notice _notice;
    private readonly UpdateView _view = new();
    private bool _hasFailed;

    /// <param name="saves">The folder for the player's progress.</param>
    public UpdatePanel(UpdateSetting setting, string saves, Notice notice)
    {
#if GUITAR_HERO
        const bool hasCampaigns = true;
#else
        const bool hasCampaigns = false;
#endif
        _notice = notice;
        _keeper = new UpdateKeeper(BuildInfo.Version, hasCampaigns, saves, setting, stop => GitHubRelease.Ask(GitHubRelease.Connection(), GitHubRelease.Patience, stop),
            UnityEngine.Application.OpenURL, notice, Plugin.Logger.LogDebug, Plugin.Logger.LogError);
    }

    /// <summary>As in <see cref="UpdateKeeper.Update"/>.</summary>
    public void Update(bool isIdle, bool songIsOn) => Try(() => _keeper.Update(isIdle, songIsOn));

    /// <summary>What the first page says about a newer version, or null. Everything else that it has to say goes first.</summary>
    public string? Line
    {
        get
        {
            string? line = null;
            Try(() => line = _keeper.LineBeside(_notice.Read()));
            return line;
        }
    }

    /// <returns>False if there is nothing to open.</returns>
    public bool Enter()
    {
        var isOpen = false;
        Try(() => isOpen = _keeper.Enter(_notice.Read()));
        return isOpen;
    }

    /// <returns>Whether something changed.</returns>
    public bool Press(MenuButton button, MenuPhase phase)
    {
        var hasChanged = false;
        Try(() => hasChanged = _keeper.Page?.Press(button, phase) == true);
        if (hasChanged) _notice.Clear();
        return hasChanged;
    }

    /// <returns>The page to go to.</returns>
    public ModPage Take()
    {
        var next = ModPage.Start;
        Try(() => next = _keeper.Take());
        return next;
    }

    /// <returns>False if the page cannot be shown.</returns>
    public bool Show(bool greenWorks, double now) => _keeper.Page is { } page && Try(() => _view.Show(page, BuildInfo.Version, _notice, greenWorks, now));

    public void Hide() => _view.Hide();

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
            Plugin.Logger.LogError($"The news about versions is off until the game is restarted. The rest of Stage Hero carries on. {error}");
            return false;
        }
    }
}
