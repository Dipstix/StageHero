using StageHero.Look;
using StageHero.Shop;
using UnityEngine;

namespace StageHero;

/// <summary>
/// Draws the page about a new trophy: all dark, one light from above, and in it the guitar of the boss, which turns. Its name lands under
/// it, then a line, and then small boxes with what else there is.
/// </summary>
internal sealed class TrophyView
{
    private const float PictureHeight = 800f, PictureMiddle = 338f;
    private const float PaintedHeight = 620f, PaintedMiddle = 306f; // that one is seen from the front, so it is higher
    private const int EdgeSteps = 12;
    private const float EdgeStep = 5f; // together narrower than the free space around the guitar
    private const float NameMiddle = 700f;
    private const float BoxHeight = 92f, BoxGap = 16f;

    private static readonly Color Warm = new(1f, 0.88f, 0.70f);
    private static readonly Icon[] GreenIcon = { Icon.Green }, RedIcon = { Icon.Red };

    private readonly Sheet _sheet = new("trophy", 30000);
    private TrophyPage? _page;
    private double? _pictureSince;

    public void Hide()
    {
        _page = null;
        _sheet.Hide();
    }

    /// <param name="picture">What is in the light, or null as long as there is nothing.</param>
    /// <param name="isPainted">It does not turn, because the real guitar cannot be shown.</param>
    /// <param name="flickers">The light may do that once when it comes on.</param>
    public void Show(TrophyPage page, Texture? picture, bool isPainted, bool buttonsWork, bool flickers, double now)
    {
        if (_page != page) (_page, _pictureSince) = (page, null);
        _sheet.Begin();
        var (width, middle, left) = (_sheet.Width, _sheet.Width / 2f, (_sheet.Width - PageParts.ContentWidth) / 2f);
        _sheet.Fill(new Rect(0f, 0f, width, _sheet.Height + 2f), new Color(0f, 0f, 0f, Smooth((float)page.Age(now) / 0.4f)));

        var light = LightAt(page, flickers, now);
        if (light > 0f)
        {
            if (picture != null) _pictureSince ??= now;
            var there = _pictureSince is { } since && picture != null ? Smooth((float)(now - since) / 0.5f) : 0f;
            if (there > 0f) DrawPicture(picture!, isPainted, middle, there * light);
            DrawLight(middle, light * (1f - 0.7f * there)); // the guitar has light of its own
        }

        DrawWords(page, middle, now);
        DrawBoxes(page, now);
        var isAllThere = page.IsAllThere(now);
        if (isAllThere && !page.IsOne) PageParts.Buttons(_sheet, left, (page.Green, buttonsWork, GreenIcon)); // red does the same
        else PageParts.Buttons(_sheet, left, (isAllThere ? page.Green : "Show all", buttonsWork, GreenIcon), (isAllThere ? "Later" : "Skip", buttonsWork, RedIcon));
        if (isAllThere && page.IsOne) _sheet.Text(new Rect(left, 1006f, PageParts.ContentWidth, 40f), "You find it in the shop.", Typeface.Body, 24, Colors.Dim, TextAnchor.MiddleRight);
        _sheet.End();
    }

    /// <summary>It goes on, nearly goes out once, and stays, like any lamp in a small venue.</summary>
    private static float LightAt(TrophyPage page, bool flickers, double now)
    {
        var on = page.Shown(TrophyPage.Light, now, 0.6f);
        if (!flickers) return Smooth(on);
        return on < 0.2f ? on * 3f : on < 0.4f ? 0.6f - (on - 0.2f) * 2.4f : 0.12f + 0.88f * Smooth((on - 0.4f) / 0.6f);
    }

    /// <summary>A few beams that come out of one lamp far above. They lie over the guitar, so they are strongest before it is there.</summary>
    private void DrawLight(float middle, float light)
    {
        for (var i = -3; i <= 3; i++) _sheet.SoftLine(new Vector2(middle + i * 12f, -340f), new Vector2(middle + i * 125f, 640f), 230f, PageParts.Faded(Warm, 0.045f * light));
        _sheet.SoftLine(new Vector2(middle, -330f), new Vector2(middle, 330f), 200f, PageParts.Faded(Warm, 0.09f * light)); // brighter close to it
    }

    /// <summary>The picture is a box with a hall behind the guitar, so its sides go into the dark.</summary>
    private void DrawPicture(Texture picture, bool isPainted, float middle, float strength)
    {
        var (height, center) = isPainted ? (PaintedHeight, PaintedMiddle) : (PictureHeight, PictureMiddle);
        var width = height * LookStage.Width / LookStage.Height;
        var area = new Rect(middle - width / 2f, center - height / 2f, width, height);
        _sheet.Picture(area, picture, new Color(strength, strength, strength, 1f));
        for (var i = 0; i < EdgeSteps; i++)
        {
            // They lie next to each other, and each is a little lighter than the one outside of it.
            var part = 1f - (i + 0.5f) / EdgeSteps;
            var dark = new Color(0f, 0f, 0f, part * part * (3f - 2f * part));
            var from = i * EdgeStep;
            _sheet.Fill(new Rect(area.x + from, area.y, EdgeStep, area.height), dark);
            _sheet.Fill(new Rect(area.xMax - from - EdgeStep, area.y, EdgeStep, area.height), dark);
            _sheet.Fill(new Rect(area.x, area.yMax - from - EdgeStep, area.width, EdgeStep), dark);
        }
    }

    private void DrawWords(TrophyPage page, float middle, double now)
    {
        var there = page.Shown(TrophyPage.Name, now, 0.18);
        if (there > 0f)
        {
            var title = page.Title.ToUpperInvariant();
            var fits = Math.Min(1f, 1560f / _sheet.Measure(title, Typeface.Title, 170).x);
            var size = (int)(170f * fits * (1f + 0.3f * (1f - there))); // lands a little too big, and settles
            _sheet.Shade(new Rect(middle - 620f, NameMiddle - 74f, 1240f, 130f), 0.6f * there);
            Words(new Rect(0f, NameMiddle - 128f, middle * 2f, 44f), page.Label.ToUpperInvariant(), Typeface.Title, 38, PageParts.Faded(Colors.Orange, page.Shown(TrophyPage.Name, now)));
            Words(new Rect(0f, NameMiddle - 100f, middle * 2f, 200f), title, Typeface.Title, size, PageParts.Faded(Color.white, there));
        }

        var line = page.Shown(TrophyPage.Joke, now);
        if (line > 0f) Words(new Rect(0f, NameMiddle + 72f + 10f * (1f - Smooth(line)), middle * 2f, 48f), page.Line, Typeface.Body, 34, PageParts.Faded(Colors.Text, line));
    }

    private void Words(Rect area, string text, Typeface typeface, int size, Color color) => _sheet.Text(area, text, typeface, size, color, TextAnchor.MiddleCenter);

    /// <summary>In one row, or in two if there are many.</summary>
    private void DrawBoxes(TrophyPage page, double now)
    {
        var count = page.Boxes.Count;
        if (count == 0) return;
        var rows = count > 5 ? 2 : 1;
        var each = (count + rows - 1) / rows;
        var wide = Math.Min(480f, (PageParts.ContentWidth - (each - 1) * BoxGap) / each);
        var high = rows == 1 ? BoxHeight : 76f;
        for (var i = 0; i < count; i++)
        {
            var there = page.Shown(TrophyPage.FirstBox + i, now);
            if (there <= 0f) continue;
            var (row, place) = (i / each, i % each);
            var inRow = Math.Min(each, count - row * each);
            var x = _sheet.Width / 2f - (inRow * wide + (inRow - 1) * BoxGap) / 2f + place * (wide + BoxGap);
            var box = new Rect(x, (rows == 1 ? 860f : 836f) + row * (high + 10f) + 22f * (1f - Smooth(there)), wide, high);
            var (label, text) = page.Boxes[i];
            _sheet.Box(box, PageParts.Faded(new Color(0.04f, 0.05f, 0.09f, 1f), there), PageParts.Faded(Colors.Orange, 0.55f * there));
            _sheet.Text(new Rect(box.x + 10f, box.y + 6f, box.width - 20f, 32f), label.ToUpperInvariant(), Typeface.Title, 26, PageParts.Faded(Colors.Dim, there), TextAnchor.MiddleCenter);
            var size = (int)(34f * Math.Min(1f, (box.width - 28f) / _sheet.Measure(text, Typeface.Body, 34).x));
            _sheet.Text(new Rect(box.x + 10f, box.y + 34f, box.width - 20f, box.height - 40f), text, Typeface.Body, size, PageParts.Faded(Color.white, there), TextAnchor.MiddleCenter);
        }
    }

    private static float Smooth(float part)
    {
        part = Mathf.Clamp01(part);
        return part * part * (3f - 2f * part);
    }
}
