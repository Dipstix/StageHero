using RebirthClient.Common;
using RebirthClient.Common.Loading;
using RebirthClient.Common.Playlists;
using RebirthClient.Common.Song;
using RebirthClient.Results.Scripts;
using StageHero.Play;
using UnityEngine;
using Object = UnityEngine.Object;

namespace StageHero.Setlists;

/// <summary>
/// Starts songs as if the player had chosen them in the game's own song list, so they count there as always. Unlike those of a
/// career they are not changed in any way. The game goes to the next song of a playlist by itself.
/// </summary>
internal sealed class SetPlayer
{
    /// <summary>The game takes this as any venue, and picks another one for each song.</summary>
    private const VenueIndex AnyVenue = VenueIndex.EmptyVenue;

    private readonly SetRun _run = new();
    private double _nextLook;
    private bool _scoresAreUnreadable;

    /// <summary>A set is being loaded or played.</summary>
    public bool Active => _run.Set is not null;

    /// <summary>The first song is still loading over the menu.</summary>
    public bool Starting => _run.Starting;

    /// <summary>How the last set went, or null if there is nothing to say about it.</summary>
    public string? Summary => _run.Summary;

    public bool WasWholeShow => _run.WasWholeShow;

    /// <summary>The title of the song that the game could not start, if that ended the last set.</summary>
    public string? FailedSong => _run.FailedSong;

    /// <summary>The game could not load or set up a song.</summary>
    public void SongFailed() => _run.Fail();

    public void Start(SetToPlay set, double now)
    {
        var songs = GlobalVariables.Songs.Cache;
        SongSelection selection;
        if (set.Songs.Count == 1) selection = new SongSelection(songs[set.Songs[0].Id]);
        else
        {
            var playlist = new Playlist(set.Name);
            foreach (var song in set.Songs) playlist.Add(songs[song.Id]);
            selection = new SongSelection(playlist, 0);
        }

        // The game's own difficulty screen does this too, and like there it stays that way.
        GlobalVariables.Players.GetFirstValidPlayer().Profile.Difficulty = SongPlayer.InGame(set.Level);
        _run.Start(set, now);
        SongPlayer.StartInGame(selection, AnyVenue);
        Plugin.Logger.LogInfo($"Starting '{set.Name}' on {set.Level} as normal songs of the game: {string.Join(", ", set.Songs.Select(song => song.Title))}.");
    }

    public SetChange Update(double now)
    {
        var change = _run.Update(GameScenes.InMenu, GameScenes.InResults, GlobalVariables.LoadingManager.IsLoading, now);
        if (_run.WantsScore && !_scoresAreUnreadable && now >= _nextLook) TryReadScore(now);
        return change;
    }

    /// <summary>Only for what the player hears at the end of the set. Nothing is changed, and without it they hear a little less.</summary>
    private void TryReadScore(double now)
    {
        _nextLook = now + 0.25;
        try
        {
            var panels = Object.FindObjectsByType<ResultsPanelMenu>(FindObjectsSortMode.None);
            if (panels.Length != 1 || panels[0]._playerResultStats is not { } stats) return; // not there yet, or more than one player
            _run.Score(new SetScore(stats.Failed ? 0 : (int)stats.Stars, stats.Accuracy));
        }
        catch (Exception error)
        {
            _scoresAreUnreadable = true;
            Plugin.Logger.LogError($"The stars of a setlist cannot be read, so they are not added up. {error}");
        }
    }
}
