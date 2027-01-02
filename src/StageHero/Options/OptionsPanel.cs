using StageHero.Careers;
using StageHero.Play;
using UnityEngine;

namespace StageHero.Options;

/// <summary>Connects <see cref="OptionsPage"/> to the other pages. Nobody needs it to play, so if it fails it is off until the game is restarted, and there still is the settings file.</summary>
internal sealed class OptionsPanel
{
    private readonly OptionsPage _page;
    private readonly Action _changed;
    private readonly Notice _notice;
    private readonly OptionsView _view = new();
    private bool _hasFailed;

    /// <param name="changed">What to do after each change.</param>
    public OptionsPanel(IReadOnlyList<Option> options, Action changed, Notice notice) => (_page, _changed, _notice) = (new OptionsPage(options), changed, notice);

    /// <summary>Green: changes the selected option.</summary>
    /// <returns>Whether it could.</returns>
    public bool Take() => Change(() => _page.Change(1));

    /// <summary>The selected line opens the page for the player's songs.</summary>
    public bool OpensPage => !_hasFailed && _page.Option.Step is null;

    /// <returns>Whether something changed.</returns>
    public bool Press(MenuButton button, MenuPhase phase) => Change(() => _page.Press(button, phase));

    /// <summary>The selected line has a window with a picture of what it does.</summary>
    public bool WantsPicture => !_hasFailed && _page.Option.HasPicture;

    /// <param name="picture">For that window, or null while there is none.</param>
    /// <returns>False if the page cannot be shown.</returns>
    public bool Show(Texture? picture, bool greenWorks, double now) => Try(() => _view.Show(_page, WantsPicture ? picture : null, _notice, greenWorks, now));

    public void Hide() => _view.Hide();

    public void ForgetHeldButtons() => _page.ForgetHeldButtons();

    private bool Change(Func<bool> change)
    {
        var (did, before) = (false, _page.Changes);
        if (!Try(() =>
        {
            did = change();
            if (_page.Changes != before) _changed();
        })) return false;
        if (did) _notice.Clear();
        return did;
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
            Plugin.Logger.LogError($"The options page is off until the game is restarted. The settings are also in BepInEx\\config\\{Plugin.Id}.cfg. {error}");
            _notice.Show("The options do not work now. See BepInEx\\LogOutput.log.", Tone.Problem, 12);
            return false;
        }
    }
}
