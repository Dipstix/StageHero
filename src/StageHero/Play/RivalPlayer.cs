using RebirthClient.Common;
using RebirthClient.Common.Menu.PlayerPanels;
using RebirthClient.Common.Players;
using RebirthCommon.Info;

namespace StageHero.Play;

/// <summary>
/// The boss of a guitar battle as a second player in the game, a guest that the computer plays. They have to leave again
/// after the song, or they would still be there in the game's own menus. Stage Tour does not save guests.
/// </summary>
internal sealed class RivalPlayer
{
    private readonly LocalPlayer _player;
    private PlayerPanelContainer? _bar;
    private PlayerPanel? _seat;
    private bool _canSit = true;
    private bool _isOffTheBar;

    private RivalPlayer(LocalPlayer player, int place) => (_player, Place) = (player, place);

    /// <summary>Which of the players they are for the game, from 0. Without a guitar they get the menu buttons of everyone, so those have to be kept from them.</summary>
    public int Place { get; }

    /// <summary>Lets the boss in. Do this before the game sets up its players.</summary>
    /// <param name="playsLead">On the same part as the player, or else on the other guitar part of the song.</param>
    public static RivalPlayer Join(string name, bool playsLead, Profile opponent)
    {
        var profile = Profile.CreateGuestProfile();
        profile.Name = name;
        profile.Instrument = playsLead ? Instrument.FiveFretGuitar : Instrument.FiveFretRhythm;
        profile._difficulty = opponent._difficulty;
        profile.TrackSpeed = opponent.TrackSpeed;
        profile.IsBot = true;

        var players = GlobalVariables.Players;
        var before = Everyone().Select(player => player.Pointer).ToHashSet();
        try
        {
            players.AddLocalPlayer(profile, null!); // no guitar
            var boss = Everyone().FirstOrDefault(player => player.Profile.Pointer == profile.Pointer) ?? throw new InvalidOperationException("The boss could not join the song.");
            return new RivalPlayer(boss.Cast<LocalPlayer>(), players.GetPlayerIndex(boss));
        }
        catch
        {
            // Whoever is there now would be in the player's way in the game's own menus.
            foreach (var stranger in Everyone().Where(player => !before.Contains(player.Pointer)).ToList()) players.RemoveLocalPlayer(stranger.Cast<LocalPlayer>());
            throw;
        }

        IEnumerable<Player> Everyone() => players._players.Where(player => player is not null); // the method for one player fails for an empty place
    }

    public bool Is(Player player) => player.Pointer == _player.Pointer;

    /// <summary>
    /// The bar with the names is also in the pause menu, and it is for people with a guitar. The game fills it when it likes,
    /// so call this every frame.
    /// </summary>
    public void StayOffTheBar()
    {
        if (!_canSit) return;
        try
        {
            if (_seat == null)
            {
                var bar = UnityEngine.Object.FindAnyObjectByType<PlayerPanelContainer>(UnityEngine.FindObjectsInactive.Include);
                if (bar == null || !bar.PlayerPanelsInitialized) return;
                _bar = bar;
                _seat = bar.GetPanel(Place);
            }

            if (_seat.Player is not { } there || there.Pointer != _player.Pointer) return;
            _bar!.RemovePlayer(Place); // also clears the picture of their guitar
            _isOffTheBar = true;
        }
        catch (Exception error)
        {
            _canSit = false;
            Plugin.Logger.LogWarning($"The boss will be in the bar with the players. {error}");
        }
    }

    public void Leave()
    {
        // The game only clears away the highway of someone who is still in the bar.
        try { if (_isOffTheBar && _bar != null) _bar.SetPlayer(_player, Place); }
        catch (Exception error) { Plugin.Logger.LogWarning($"The boss had no place in the bar to leave from. {error}"); }
        GlobalVariables.Players.RemoveLocalPlayer(_player);
    }
}
