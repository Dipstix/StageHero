using System.Runtime.CompilerServices;
using RebirthClient.Campaign.TourTimeline.SongSelection;
using RebirthClient.Common.Menu.Pages;
using RebirthClient.Menu;
using RebirthClient.Menu.MusicLibrary;
using Object = UnityEngine.Object;

namespace StageHero.Audio;

/// <summary>
/// The sound of the game's menu below our page. Each page of the game has its music on or off, and one of a few sound
/// filters: most sound like a radio in a garage. While songs are heard on our page, it has to sound like the game's song list.
/// </summary>
internal sealed class MenuSound
{
    private MenuStateManager? _menu;
    private PageConfig? _page; // where it was changed, and has to be put back
    private Action? _putFilterBack; // null if nothing was changed
    private bool _previewsFailed;

    /// <summary>Call this every frame while it is needed, because the game turns its music on when it comes back from a song.</summary>
    public void Silence()
    {
        if (!GameScenes.InMenu) return;
        if (_menu == null)
        {
            _putFilterBack = null; // it was for the menu before the song, and that one is gone
            _menu = Object.FindAnyObjectByType<MenuStateManager>();
        }

        if (_menu == null || _putFilterBack is not null && !_menu._musicPlayer.activeSelf) return;

        _page = _menu._pageManager.CurrentPageConfig;
        _putFilterBack = FilterOf(_menu._garageSnapshotManager);
        _menu._musicPlayer.SetActive(false);
        _menu._garageSnapshotManager.PlaySongSelectSnapshot();
        StopPreviews(); // ours only end it when one starts, and a secret song has none
    }

    public void PutBack()
    {
        if (_putFilterBack is not { } putFilterBack) return;
        _putFilterBack = null;
        if (_menu == null) return; // the next menu starts with its own sound
        var page = _menu._pageManager.CurrentPageConfig;
        if (page == null || page != _page) return; // and so does the next page
        _menu._musicPlayer.SetActive(page.AllowMusicPlayer);
        putFilterBack();
    }

    /// <summary>What turns on the filter that is on now.</summary>
    private static Action FilterOf(GarageSnapshotManager filters)
    {
        if (GarageSnapshotManager.IsEventPlaying(filters._mainGarageSnapshotInstance)) return filters.PlayMainGarageSnapshot;
        if (GarageSnapshotManager.IsEventPlaying(filters._songSelectSnapshotInstance)) return filters.PlaySongSelectSnapshot;
        if (GarageSnapshotManager.IsEventPlaying(filters._preShowSnapshotInstance)) return filters.PlayPreShowSnapshot;
        return filters.StopAll;
    }

    /// <summary>Ends a song that the game plays in a list of its own. F9 opens our page on top of any other, also of those.</summary>
    public void StopPreviews()
    {
        if (_previewsFailed) return;
        try { StopPreviewsOfGame(); }
        catch (Exception error)
        {
            _previewsFailed = true;
            Plugin.Logger.LogWarning($"Stage Hero cannot stop the song previews of this version of Stage Tour. {error}");
        }
    }

    [MethodImpl(MethodImplOptions.NoInlining)] // so that only this fails if the game no longer has one of them
    private static void StopPreviewsOfGame()
    {
        var list = Object.FindAnyObjectByType<MusicLibrary>();
        if (list != null) list.CloseCurrentSongView();
        var tour = Object.FindAnyObjectByType<SongSelectionSubMenu>();
        if (tour != null) tour.StopSongPreview();
    }
}
