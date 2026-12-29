using StageHero.Play;
using UnityEngine;

namespace StageHero;

/// <summary>Takes the game's note highways, scores and menus away, so that only the stage is left, and gives them back.</summary>
internal sealed class HudCurtain
{
    private Canvas? _hud;

    public void Close(SongPlayer player)
    {
        if (_hud != null) return;
        _hud = player.Hud;
        if (_hud != null) _hud.enabled = false;
    }

    public void Open()
    {
        if (_hud != null) _hud.enabled = true;
        _hud = null;
    }
}
