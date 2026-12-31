using System.Diagnostics;
using StageHero.Careers;
using StageHero.Options;
using StageHero.Play;
using UnityEngine;

namespace StageHero.Loader;

/// <summary>Connects <see cref="ImportPage"/> to the PC and to the other pages. If it fails it is off until the game is restarted, and there still is the settings file.</summary>
internal sealed class ImportPanel : IExtraPage
{
    private readonly ImportPage _page;
    private readonly Notice _notice;
    private readonly ImportView _view = new();
    private bool _isShown;
    private bool _hasFailed;

    /// <param name="setting">What is in the settings file.</param>
    public ImportPanel(string setting, Action<string> save, string gameFolder, Notice notice)
    {
        _notice = notice;
        _page = new ImportPage(setting, gameFolder, new ImportTools(save, SongCounter.Look, SongCounter.Search, () => GUIUtility.systemCopyBuffer, OpenFolder));
    }

    public void Enter() => Try(_page.Enter);

    public void Leave() => Try(_page.Leave);

    public bool Take()
    {
        var did = false;
        Try(() => did = _page.Take());
        _notice.Clear();
        return did;
    }

    public bool Press(MenuButton button, MenuPhase phase)
    {
        var did = false;
        Try(() => did = _page.Press(button, phase));
        if (did) _notice.Clear();
        return did;
    }

    public bool Show(bool greenWorks, double now) => Try(() =>
    {
        _isShown = true;
        _page.Update();
        _view.Show(_page, _notice, greenWorks, now);
    });

    /// <summary>The game can also close the pages by itself, such as for an online song, and then nobody says that the player leaves.</summary>
    public void Hide()
    {
        _view.Hide();
        if (_isShown) Leave();
        _isShown = false;
    }

    private static void OpenFolder(string folder)
    {
        var explorer = new ProcessStartInfo("explorer.exe") { UseShellExecute = false };
        explorer.ArgumentList.Add(folder);
        using var _ = Process.Start(explorer);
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
            Plugin.Logger.LogError($"The page for your songs is off until the game is restarted. The same setting is SongsFolder in BepInEx\\config\\{Plugin.Id}.cfg. {error}");
            _notice.Show("The page for your songs does not work now. See BepInEx\\LogOutput.log.", Tone.Problem, 12);
            return false;
        }
    }
}
