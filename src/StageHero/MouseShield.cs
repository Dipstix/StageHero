using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace StageHero;

/// <summary>
/// An invisible sheet over the game's menu. The game's menu items take mouse clicks directly, so without it a click on
/// the song list would press whatever is hidden behind it.
/// </summary>
internal sealed class MouseShield
{
    private GameObject? _sheet;

    public void Set(bool up)
    {
        if (_sheet == null)
        {
            if (!up) return;
            _sheet = Create();
        }

        if (_sheet.activeSelf != up) _sheet.SetActive(up);
    }

    private static GameObject Create()
    {
        var sheet = new GameObject("StageHero mouse shield");
        Object.DontDestroyOnLoad(sheet);
        var canvas = sheet.AddComponent<UnityEngine.Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = short.MaxValue;
        sheet.AddComponent<GraphicRaycaster>();
        sheet.AddComponent<Image>().color = Color.clear;
        return sheet;
    }
}
