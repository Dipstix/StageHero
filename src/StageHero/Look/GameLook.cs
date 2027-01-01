using RebirthClient.Common.Rendering;
using TMPro;
using UnityEngine;
using Object = UnityEngine.Object;

namespace StageHero.Look;

/// <summary>The game's typefaces: tall capitals for titles, a plain one for reading, and a squarer one for button hints.</summary>
internal enum Typeface { Title, Body, Hint }

/// <summary>The icons that the mod uses. All are the game's own, except the padlock.</summary>
internal enum Icon { Green, Red, Yellow, Blue, Orange, StrumUp, StrumDown, Star, StarMissing, StarFull, Tick, Lock, Clock, Alert, Music }

/// <summary>Colours read off the game's menus, and the mod's own orange for what the player should do next.</summary>
internal static class Colors
{
    public static readonly Color Text = new(0.92f, 0.92f, 0.94f);
    public static readonly Color Dim = new(0.66f, 0.67f, 0.72f);
    public static readonly Color Faint = new(0.54f, 0.55f, 0.61f);
    public static readonly Color Blue = new(0.514f, 0.745f, 0.941f);
    public static readonly Color Orange = new(1f, 0.62f, 0.16f);
    public static readonly Color Red = new(0.93f, 0.27f, 0.25f);
    public static readonly Color Yellow = new(0.98f, 0.85f, 0.25f);
    public static readonly Color Green = new(0.35f, 0.85f, 0.42f);

    public static readonly Color Gold = new(1f, 0.80f, 0.30f);

    public static readonly Color Panel = new(0.01f, 0.012f, 0.025f, 0.80f);
    public static readonly Color Row = new(0.015f, 0.018f, 0.032f, 0.72f);
    public static readonly Color Line = new(1f, 1f, 1f, 0.04f);
    public static readonly Color Header = new(0.035f, 0.09f, 0.29f, 0.95f);
    public static readonly Color Selected = new(0.20f, 0.20f, 0.42f, 1f);
}

/// <summary>
/// Finds the typefaces, icons and moving background that the game has loaded. Nothing is copied out of the game. What a
/// game update has renamed is simply missing: text then uses the standard typeface, and icons are left out.
/// </summary>
internal static class GameLook
{
    private const double SecondsBetweenSearches = 3;
    private const int SearchesPerScene = 5;

    private static readonly Dictionary<Typeface, string> TypefaceNames = new()
    {
        [Typeface.Title] = "BebasNeue-Regular", [Typeface.Body] = "IBMPlexSans", [Typeface.Hint] = "Saira",
    };

    private static readonly Dictionary<Icon, string> IconNames = new()
    {
        [Icon.Green] = "T_UI_ControllerIcons_Fret_Green", [Icon.Red] = "T_UI_ControllerIcons_Fret_Red", [Icon.Yellow] = "T_UI_ControllerIcons_Fret_Yellow",
        [Icon.Blue] = "T_UI_ControllerIcons_Fret_Blue", [Icon.Orange] = "T_UI_ControllerIcons_Fret_Orange",
        [Icon.StrumUp] = "T_UI_ControllerIcons_StrumBar_Up", [Icon.StrumDown] = "T_UI_ControllerIcons_StrumBar_Down",
        [Icon.Star] = "Star_Earned", [Icon.StarMissing] = "Star_Unearned", [Icon.StarFull] = "Star_5Star",
        [Icon.Tick] = "CheckBoxTick", [Icon.Clock] = "ClockIcon", [Icon.Alert] = "AlertIcon", [Icon.Music] = "music icon",
    };

    private static readonly Dictionary<Typeface, TMP_FontAsset> Typefaces = new();
    private static readonly Dictionary<Icon, Sprite> Icons = new();
    private static RenderMenuBackgroundCustomRenderer? _background;
    private static double _searchAgainAt;
    private static bool _wasInMenu;
    private static int _searches;

    public static TMP_FontAsset? Get(Typeface typeface)
    {
        if (Typefaces.TryGetValue(typeface, out var found) && found != null) return found;
        Search();
        return Typefaces.TryGetValue(typeface, out found) && found != null ? found : null;
    }

    public static Sprite? Get(Icon icon)
    {
        if (Icons.TryGetValue(icon, out var found) && found != null) return found;
        Search();
        return Icons.TryGetValue(icon, out found) && found != null ? found : null;
    }

    /// <summary>The picture behind the game's own menu pages, which moves by itself.</summary>
    public static Texture? Background()
    {
        if (_background == null) _background = Object.FindAnyObjectByType<RenderMenuBackgroundCustomRenderer>();
        return _background == null ? null : _background.RenderTarget;
    }

    /// <summary>Goes through everything the game has loaded, which is too slow to keep doing for something that is not there.</summary>
    private static void Search()
    {
        var now = Time.unscaledTimeAsDouble;
        if (now < _searchAgainAt) return;
        _searchAgainAt = now + SecondsBetweenSearches;

        if (_wasInMenu != GameScenes.InMenu) _searches = 0;
        _wasInMenu = GameScenes.InMenu;
        if (++_searches > SearchesPerScene) return;

        foreach (var font in Resources.FindObjectsOfTypeAll<TMP_FontAsset>())
        {
            foreach (var (typeface, name) in TypefaceNames) if (font.name == name) Typefaces[typeface] = font;
        }

        foreach (var sprite in Resources.FindObjectsOfTypeAll<Sprite>())
        {
            var spriteName = sprite.name;
            foreach (var (icon, name) in IconNames) if (spriteName == name) Icons[icon] = sprite;
        }
    }
}
