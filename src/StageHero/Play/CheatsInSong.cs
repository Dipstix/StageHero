using RebirthClient.Gameplay.Controllers;

namespace StageHero.Play;

/// <summary>Does what the cheats say in one song of a career. All it changes goes with the song.</summary>
internal sealed class CheatsInSong
{
    private readonly HudCurtain _curtain = new();
    private readonly HashSet<IntPtr> _sped = new();
    private IntPtr _player;
    private bool _hasFailed;

    /// <summary>What is on in this song.</summary>
    public Cheats Now { get; private set; } = Cheats.None;

    public void Begin(Cheats cheats)
    {
        Now = _hasFailed ? Cheats.None : cheats;
        _sped.Clear();
        _player = IntPtr.Zero;
        if (Now != Cheats.None) Plugin.Logger.LogInfo($"Cheats in this song: {Now}");
    }

    /// <param name="player">Whoever plays the song, or null while their guitar is away.</param>
    /// <param name="rival">The boss of a guitar battle. Both lanes look the same.</param>
    /// <param name="mayHide">There is no boss, whose tricks have to be seen.</param>
    public void Update(SongPlayer song, PlayerController? player, PlayerController? rival, bool mayHide)
    {
        if (_hasFailed || Now == Cheats.None) return; // an easier song still does not count
        try
        {
            SpeedUp(player);
            SpeedUp(rival);
            if (player?.EngineControl is { } engine && engine.GetConfig() is { } config && config.Pointer != _player)
            {
                config.TimingWindow.SetScale(Now.HitWindow); // the game asks for this with each note
                _player = config.Pointer;
            }

            if (!Now.HidesNotes || !mayHide) return;
            if (song.IsPaused) _curtain.Open(); // the menus are behind it too
            else if (!song.Finale.HasBegun) _curtain.Close(song); // the end of a song has a curtain of its own
        }
        catch (Exception error)
        {
            _hasFailed = true;
            Plugin.Logger.LogError($"The cheats do not work, and are off until the game is restarted. {error}");
            _curtain.Open();
        }
    }

    private void SpeedUp(PlayerController? player)
    {
        if (Now.Hyperspeed == 0 || player?.TryCast<FiveFretController>()?.Highway is not { } highway || highway == null || !_sped.Add(highway.Pointer)) return;
        highway._trackSpeedMultiplier *= Now.Speed;
    }
}
