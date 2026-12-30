using Gilzoide.FlexUi;
using RebirthClient.Common.Localization;
using RebirthClient.Common.Menu;
using RebirthClient.Menu.MainMenu;
using StageHero.Look;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace StageHero;

/// <summary>
/// The Stage Hero item in the game's main menu, under Play. It is a copy of one of the game's own items with its preview, so
/// it looks, sounds and works like them. The game makes a new menu after every song, and each gets a new copy.
/// </summary>
internal sealed class MenuEntry
{
    private const string Name = "Stage Hero";
    private const string TheLastSignal = "Play your way from a garage to the biggest stage there is. Seven stages, seven bosses, and a strange signal in your amp.";
    private const string NoChanges = "Careers do not change your Stage Tour scores, XP or achievements.";

    // The menu has room for six items as the game makes them. Seven fit when they are a little less tall.
    private const float ItemHeight = 90f;
    private const float ItemGap = 12f;

    // The player gets to the main menu right after joining. If it is not there by then, the game has changed.
    private const double SecondsToWait = 15;

    private MainMenu? _menu;
    private AsyncButtonNavigatable? _item;
    private CanvasGroup? _preview;
    private bool _isPressed;

    private double _missingSince;
    private double _lastMissed = double.NegativeInfinity;

    private bool _cannotAdd;

    /// <summary>The item could not be added to this version of the game.</summary>
    public bool Failed { get; private set; }

    /// <summary>Adds the item if this menu does not have it yet. Call this while the main menu is open.</summary>
    /// <param name="addedLine">About the campaigns for songs that the player added, if there are any.</param>
    public void Update(string? addedLine)
    {
        if (_cannotAdd || _item != null) return;
        if (_menu == null) _menu = Object.FindAnyObjectByType<MainMenu>();
        if (_menu == null) return;
        Failed = false; // it came late, but it is there

        try { Add(_menu, addedLine is not null ? $"{TheLastSignal}\n\n{addedLine}\n\n{NoChanges}" : $"{TheLastSignal}\n\n{NoChanges}"); }
        catch (Exception error)
        {
            Failed = _cannotAdd = true;
            Remove();
            Plugin.Logger.LogError($"Stage Hero could not add itself to the main menu. Its key still works. {error}");
        }
    }

    /// <summary>The player is in the menus, but the main menu is not there. That is normal, but not before it has been there once.</summary>
    public void Miss(double now)
    {
        if (Failed || _menu is not null) return;
        if (now - _lastMissed > 1) _missingSince = now; // the game was loading or showed a message in the meantime
        _lastMissed = now;
        if (now - _missingSince < SecondsToWait) return;
        Failed = true;
        Plugin.Logger.LogError("Stage Hero could not find the main menu to add itself to. A game update may have changed it. Its key still works.");
    }

    public void Remove()
    {
        var item = _item;
        if (_preview != null) Object.Destroy(_preview.gameObject);
        if (item == null) return;
        Object.Destroy(item.gameObject); // at the end of the frame, so the menu can still move on from it

        if (_menu == null) return;
        var items = _menu._mainSubMenu;
        var selected = items.GetComponent<NavGroup>().SelectedNavigatable;
        if (selected != null && selected.name == Name) Child(items.transform, "Play").GetComponent<AsyncButtonNavigatable>().Select();
    }

    /// <summary>Says, once, that the player chose the item.</summary>
    public bool TakePress()
    {
        var pressed = _isPressed;
        _isPressed = false;
        return pressed;
    }

    /// <summary>Goes back to the item, for when the campaign page closes.</summary>
    public void Select()
    {
        if (_item != null && _item.isActiveAndEnabled) _item.Select();
    }

    private void Add(MainMenu menu, string description)
    {
        var items = menu._mainSubMenu.transform;
        var play = Child(items, "Play");
        var playPreview = menu._allPreviews.First(preview => preview.name == "Play Preview");

        // The copies are changed inside something that is switched off, so that they never run as "Play".
        var workshop = new GameObject("StageHero workshop");
        workshop.SetActive(false);

        _preview = Object.Instantiate(playPreview, workshop.transform, false);
        _preview.name = $"{Name} Preview";
        SetText(Child(_preview.transform, "Text BG/Top Title/Text"), Name);
        SetText(Child(_preview.transform, "Text BG/Description"), description);
        var picture = Child(_preview.transform, "Image/Image");
        Object.DestroyImmediate(picture.GetComponent<Image>());
        picture.gameObject.AddComponent<RawImage>().texture = Signal.Picture();
        _preview.gameObject.SetActive(false);
        _preview.transform.SetParent(playPreview.transform.parent, false);

        var copy = Object.Instantiate(play.gameObject, workshop.transform, false);
        copy.name = Name;
        _item = copy.GetComponent<AsyncButtonNavigatable>();
        SetText(Child(copy.transform, "Text Parent/Text"), Name);
        Silence(_item._onSubmitAsync);
        Silence(_item._onSelected);
        _item.AddOnSelectedListener((Action)(() => menu.ShowPreview(_preview)));
        _item.AddOnSubmitAsyncListener((Action<AsyncButtonNavigatable.Context>)(_ => _isPressed = true));
        copy.transform.SetParent(items, false);
        copy.transform.SetSiblingIndex(play.GetSiblingIndex() + 1);
        Object.Destroy(workshop);

        for (var i = 0; i < items.childCount; i++)
        {
            var layout = items.GetChild(i).GetComponent<FlexLayout>();
            if (layout != null) layout.Height = ItemHeight;
        }

        items.GetComponent<FlexLayout>().GapRow = ItemGap;
    }

    /// <summary>What the game's designers connected to an item cannot be removed, only switched off.</summary>
    private static void Silence(UnityEventBase happening)
    {
        for (var i = 0; i < happening.GetPersistentEventCount(); i++) happening.SetPersistentListenerState(i, UnityEventCallState.Off);
    }

    /// <summary>Without the game's translation, which would put its own words back.</summary>
    private static void SetText(Transform place, string text)
    {
        if (place.GetComponent<LocalizeText>() is { } translation) Object.DestroyImmediate(translation);
        place.GetComponent<TMP_Text>().text = text;
    }

    private static Transform Child(Transform parent, string path) =>
        parent.Find(path) is { } child && child != null ? child : throw new MissingMemberException($"The game's menu has no '{path}' in '{parent.name}'.");
}
