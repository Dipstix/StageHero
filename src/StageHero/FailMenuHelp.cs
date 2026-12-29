using RebirthClient.Common.Menu;
using RebirthClient.Gameplay.Menu;
using StageHero.Play;
using Object = UnityEngine.Object;

namespace StageHero;

/// <summary>
/// After a lost guitar battle the game shows its own fail menu. That says how much of the song was played, and starts on
/// "Continue Song", which cannot win the battle any more. Here it says who won, and starts on "Restart Song".
/// </summary>
internal sealed class FailMenuHelp
{
    private FailMenu? _menu;

    public void Update(SongPlayer player)
    {
        if (!player.Active || !player.Guitars.IsLost || !player.IsPaused)
        {
            _menu = null;
            return;
        }

        if (_menu != null) return;
        _menu = Object.FindAnyObjectByType<FailMenu>();
        if (_menu == null) return;
        _menu._descriptionText.text = player.Guitars.Battle?.HowItWasLost ?? "The boss won the battle";

        // The items have no names of their own. Restart is the one before No Fail.
        var items = _menu.GetComponentsInChildren<Navigatable>();
        for (var i = 1; i < items.Length; i++) if (items[i].Pointer == _menu._noFailToggle.Pointer) items[i - 1].Select();
    }
}
