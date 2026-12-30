using StageHero.Backdrops;
using StageHero.Look;
using StageHero.Play;
using UnityEngine;
using Shade = StageHero.Backdrops.Shade;

namespace StageHero;

/// <summary>
/// Draws the player's tour in numbers over the picture of the last scene, so that one screenshot says all of it: the career, the
/// difficulty, and what they did. The signal runs through the title, all gold.
/// </summary>
internal sealed class EndingView
{
    private const float TilesTop = 372f, TileHeight = 252f, Gap = 20f;

    private static readonly Color Gold = new(1f, 0.78f, 0.34f);
    private static readonly Icon[] GreenIcon = { Icon.Green }, RedIcon = { Icon.Red };

    private readonly Sheet _sheet = new("tour", 30000);

    public void Hide() => _sheet.Hide();

    /// <summary>How the picture is to be shown behind it: a little darker everywhere, and calm.</summary>
    public static Staging Staging(Painting painting, double now)
    {
        var width = Sheet.ScreenWidth;
        return new Staging(painting.OnPage(now), 2, 1f, new Shade(new Rect(-width * 0.5f, TilesTop - 60f, width * 2f, 1200f), 0.2f, 0.62f, 1.6f), new Shade(new Rect(-width * 0.5f, -300f, width * 2f, 640f), 0.15f, 0.42f, 0.6f));
    }

    public void Show(EndingPage page, bool buttonsWork, double now)
    {
        _sheet.Begin(Mathf.Clamp01((float)page.Age(now) / 0.3f));
        var (width, left) = (_sheet.Width, (_sheet.Width - PageParts.ContentWidth) / 2f);
        var tour = page.Tour;

        var there = page.Shown(EndingPage.Title, now, 0.18);
        Signal.Draw(_sheet, new Rect(0f, 90f, width, 190f), 72, 4f, (_, _) => PageParts.Faded(Gold, 0.34f * there), (float)(Math.Floor(page.Age(now) * 30) / 30));
        if (there > 0f)
        {
            Words(new Rect(0f, 48f, width, 48f), $"{tour.Career}  -  {tour.Level}".ToUpperInvariant(), Typeface.Title, 42, PageParts.Faded(Colors.Orange, there));
            Words(new Rect(0f, 84f, width, 200f), page.Headline.ToUpperInvariant(), Typeface.Title, (int)(190f * (1f + 0.25f * (1f - there))), PageParts.Faded(Color.white, there));
        }

        var last = page.Shown(page.Next, now, 0.6);
        if (page.Van is { } van && last > 0f)
        {
            _sheet.Shade(new Rect(width / 2f - 260f, 290f, 520f, 30f), 0.55f * last); // the picture is bright there
            Words(new Rect(0f, 278f, width, 52f), van, Typeface.Body, 36, PageParts.Faded(Colors.Text, last));
        }

        DrawTiles(page, left, now);

        if (last > 0f && page.Nexts.Count > 0)
        {
            var nexts = string.Join("   ", page.Nexts);
            var size = (int)(30f * Math.Min(1f, (PageParts.ContentWidth - 60f) / _sheet.Measure(nexts, Typeface.Body, 30).x));
            Words(new Rect(0f, 932f, width, 46f), nexts, Typeface.Body, size, PageParts.Faded(Colors.Text, last));
        }

        var isAllThere = page.IsAllThere(now);
        if (isAllThere) PageParts.Buttons(_sheet, left, ("Go on", buttonsWork, GreenIcon)); // red does the same
        else PageParts.Buttons(_sheet, left, ("Show all", buttonsWork, GreenIcon), ("Skip", buttonsWork, RedIcon));
        _sheet.End();
    }

    /// <summary>The numbers count up as they come. The fans get the lower row for themselves, because there are so many of them.</summary>
    private void DrawTiles(EndingPage page, float left, double now)
    {
        var tiles = page.Tiles;
        var isWide = tiles.Count > 4;
        var upper = isWide ? tiles.Count - 1 : tiles.Count;
        var wide = (PageParts.ContentWidth - (upper - 1) * Gap) / upper;
        var remark = (int)(27f * Math.Min(1f, (wide - 32f) / tiles.Take(upper).Max(tile => _sheet.Measure(tile.Remark, Typeface.Body, 27).x))); // the same size next to each other
        for (var i = 0; i < tiles.Count; i++)
        {
            var isLower = i >= upper;
            DrawTile(page, i, new Rect(isLower ? left : left + i * (wide + Gap), isLower ? TilesTop + TileHeight + Gap : TilesTop + (isWide ? 0f : 90f), isLower ? PageParts.ContentWidth : wide, TileHeight), isLower ? 27 : remark, now);
        }
    }

    private void DrawTile(EndingPage page, int number, Rect box, int remark, double now)
    {
        var there = page.Shown(EndingPage.FirstTile + number, now);
        if (there <= 0f) return;
        var tile = page.Tiles[number];
        box.y += 30f * (1f - Smooth(there));
        _sheet.Box(box, PageParts.Faded(new Color(0.006f, 0.010f, 0.030f, 0.90f), there), PageParts.Faded(Gold, 0.45f * there));
        Words(new Rect(box.x, box.y + 14f, box.width, 42f), tile.Label.ToUpperInvariant(), Typeface.Title, 36, PageParts.Faded(Gold, there));

        var size = (int)(132f * Math.Min(1f, (box.width - 60f) / _sheet.Measure(tile.Text, Typeface.Title, 132).x));
        var text = tile.At(page.Shown(EndingPage.FirstTile + number, now, 0.9));
        Words(new Rect(box.x, box.y + 50f, box.width, 124f), text, Typeface.Title, size, PageParts.Faded(Color.white, there));
        if (tile.Of is { } all)
        {
            var x = box.center.x + _sheet.Measure(tile.Text, Typeface.Title, size).x / 2f + 12f;
            _sheet.Text(new Rect(x, box.y + 112f, Math.Max(0f, box.xMax - x), 40f), $"of {all}", Typeface.Body, 26, PageParts.Faded(Colors.Dim, there));
        }

        Words(new Rect(box.x, box.y + 186f, box.width, 48f), tile.Remark, Typeface.Body, remark, PageParts.Faded(Colors.Text, there));
    }

    private void Words(Rect area, string text, Typeface typeface, int size, Color color) => _sheet.Text(area, text, typeface, size, color, TextAnchor.MiddleCenter);

    private static float Smooth(float part)
    {
        part = Mathf.Clamp01(part);
        return part * part * (3f - 2f * part);
    }
}
