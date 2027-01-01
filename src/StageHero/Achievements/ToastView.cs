using RebirthClient.Common;
using StageHero.Look;
using StageHero.Play;
using UnityEngine;

namespace StageHero.Achievements;

/// <summary>Draws a new achievement at the top of the screen, over the stage and over every page. It never takes a button.</summary>
internal sealed class ToastView
{
    private const float Top = 20f, High = 138f, StarSize = 84f, TextLeft = 132f, Right = 36f;
    private const int NameSize = 50, KindSize = 22, AboutSize = 26;
    private const float StarLands = 0.5f;

    private static readonly Color Ground = new(0.012f, 0.015f, 0.032f, 1f);

    private readonly Sheet _sheet = new("toast", 30020);

    public void Hide() => _sheet.Hide();

    /// <param name="came">Called when one comes, for its sound.</param>
    public void Update(AchievementToasts? toasts, SongListPanel? list, SongPlayer player, double now, Action came)
    {
        if (toasts is null or { IsEmpty: true })
        {
            _sheet.Hide();
            return;
        }

        if (toasts.Update(Time.unscaledDeltaTime, MayCome(list, player, now))) came();
        if (toasts.Now is { } toast) Draw(toast, (float)toasts.Age, (float)toasts.Shown);
        else _sheet.Hide();
    }

    /// <summary>Not during the notes, on a loading screen, or over a scene of the story.</summary>
    private static bool MayCome(SongListPanel? list, SongPlayer player, double now)
    {
        if (GlobalVariables.LoadingManager.IsLoading) return false;
        return GameScenes.InSong ? player.Active && !player.IsPaused && player.Finale.Moment is { Passed: true } && player.Finale.IsShowing(now) : list is not { IsCovered: true };
    }

    private void Draw(Toast toast, float age, float shown)
    {
        var name = toast.Name.ToUpperInvariant();
        _sheet.Begin(strength: shown);
        var words = Math.Max(_sheet.Measure(name, Typeface.Title, NameSize).x, Math.Max(_sheet.Measure(toast.About, Typeface.Body, AboutSize).x, _sheet.Measure(toast.Kind, Typeface.Body, KindSize).x));
        var width = Math.Clamp(TextLeft + words + 8f + Right, 620f, 1240f);
        var place = new Rect((_sheet.Width - width) / 2f, Top - (High + Top) * (1f - shown) * (1f - shown), width, High); // fast at first, and it settles
        _sheet.Box(place, Ground, PageParts.Faded(Colors.Orange, 0.55f));
        _sheet.Fill(new Rect(place.x + 3f, place.y + 10f, 5f, High - 20f), Colors.Orange);

        var star = new Vector2(place.x + 72f, place.center.y);
        var size = StarSize * (1f + 0.5f * Math.Clamp(1f - age / StarLands, 0f, 1f));
        var area = new Rect(star.x - size / 2f, star.y - size / 2f, size, size);
        if (GameLook.Get(Icon.StarFull) != null) _sheet.Icon(area.x, area.y, size, Icon.StarFull);
        else _sheet.Star(area, new Color(0.75f, 0.45f, 0.05f), Colors.Orange);
        PageParts.Sparks(_sheet, star, StarSize, (age - StarLands) / 0.4f, turn: 1);

        var text = new Rect(place.x + TextLeft, 0f, width - TextLeft - Right, 0f);
        _sheet.Text(new Rect(text.x, place.y + 12f, text.width, 30f), toast.Kind, Typeface.Body, KindSize, Colors.Orange);
        _sheet.Text(new Rect(text.x, place.y + 40f, text.width, 54f), name, Typeface.Title, NameSize, Color.white);
        _sheet.Text(new Rect(text.x, place.y + 93f, text.width, 34f), toast.About, Typeface.Body, AboutSize, Colors.Text);
        _sheet.End();
    }
}
