using StageHero.Backdrops;
using StageHero.Look;
using StageHero.Songs;
using UnityEngine;

namespace StageHero;

/// <summary>What the mod's full-screen pages have in common, laid out like the game's own pages.</summary>
internal static class PageParts
{
    public const float ContentWidth = 1728f;
    public const float Bottom = 928f;

    // A list on the left, and a box about the selected row on the right.
    public const float ListTop = 136f;
    public const float RowPitch = 88f;
    public const float RowHeight = 82f;
    public const int ListRows = 9;
    public const float ListWidth = 1000f;
    public const float SideWidth = 688f;

    private const float GlideWay = 56f;
    private const float WordShade = 0.8f;
    private const float TitleShade = 0.68f; // big letters need less

    /// <summary>How much of a page there is to see, and how far it is from its place, both from 0 to 1. This is the same for all of them, because only one is open.</summary>
    public static (float Strength, float Away) Motion { get; set; } = (1f, 0f);

    /// <summary>What is behind the page, or null if that is the game's own picture.</summary>
    public static Painting? Painting { get; set; }

    /// <summary>What a page looks like also depends on this, so it is drawn again when any of it changes.</summary>
    public static (int, int, long, (float, float), Painting?) Seen(double now) => (Screen.width, Screen.height, (long)now, Motion, Painting);

    /// <summary>The golden sign for a song without a miss.</summary>
    public static void FullCombo(Sheet sheet, Rect sign, string words, float strength = 1f)
    {
        var size = sign.height * 0.86f;
        size *= Math.Min(1f, sign.width * 0.88f / sheet.Measure(words, Typeface.Title, (int)size).x);
        sheet.Fill(sign, Faded(Colors.Gold, strength));
        sheet.Fill(new Rect(sign.x, sign.yMax - sign.height * 0.08f, sign.width, sign.height * 0.08f), Faded(new Color(0.80f, 0.45f, 0.07f), strength));
        sheet.Text(new Rect(sign.x, sign.y + sign.height * 0.03f, sign.width, sign.height), words, Typeface.Title, (int)size, Faded(new Color(0.10f, 0.05f, 0.01f), strength), TextAnchor.MiddleCenter);
    }

    /// <summary>Begins a page. All of them come and step back in the same way.</summary>
    public static void Begin(Sheet sheet) => sheet.Begin(Motion.Strength, Motion.Away * GlideWay);

    /// <summary>How the painting behind a page is to be shown: darker and softer behind the lists, as much as these are there. The words around them have a shade of their own, so the rest of the painting stays bright.</summary>
    /// <param name="progress">How far the player is, from 0 to 1.</param>
    public static Staging Staging(Painting painting, float progress, double now)
    {
        var (width, strength) = (Sheet.ScreenWidth, Motion.Strength);
        var left = (width - ContentWidth) / 2f;
        return new Staging(painting.OnPage(now), 1, 0.25f + 0.75f * progress,
            new Shade(new Rect(left - 10f, 116f, ContentWidth + 20f, Bottom - 108f), 0.03f, 0.74f * strength, 2f * strength),
            new Shade(new Rect(left - 60f, Bottom - 6f, ContentWidth + 120f, 200f), 0.05f, 0.62f * strength, 2f * strength),
            new Shade(new Rect(left - 60f, 14f, ContentWidth + 120f, 116f), 0.06f, 0.25f * strength, 0.8f * strength)) { Corners = 0.3f * strength };
    }

    /// <summary>Darker ground for words outside of the boxes, if there is a painting behind them.</summary>
    private static void Shade(Sheet sheet, Rect area, float strength = WordShade)
    {
        if (Painting is not null) sheet.Shade(area, strength);
    }

    /// <summary>The page's title and a line at the right, with the signal in the room between them, unless the painting has it already.</summary>
    /// <param name="isComplete">The signal is all gold.</param>
    /// <param name="textScale">How much larger the text is than usual.</param>
    public static void Heading(Sheet sheet, float left, string title, string text, Color textColor, bool isComplete, float textScale = 1)
    {
        const float middle = 72f;
        const int titleSize = 92;
        var textSize = (int)Math.Round(30 * textScale);
        const float pitch = 13f;
        title = title.ToUpperInvariant();
        var (titleWidth, textWidth) = (sheet.Measure(title, Typeface.Title, titleSize).x, sheet.Measure(text, Typeface.Body, textSize).x);
        Shade(sheet, new Rect(left, middle - 36f, titleWidth, 72f), TitleShade);
        Shade(sheet, new Rect(left + ContentWidth - textWidth, middle - 20f, textWidth, 40f));
        sheet.Text(new Rect(left, middle - 50f, 900f, 104f), title, Typeface.Title, titleSize, Color.white);
        sheet.Text(new Rect(left + 700f, middle - 30f, ContentWidth - 700f, 60f), text, Typeface.Body, textSize, textColor, TextAnchor.MiddleRight);

        if (Painting is { HasSignal: true }) return;
        var from = left + titleWidth + 28f;
        var bars = Math.Clamp((int)((left + ContentWidth - textWidth - 48f - from) / pitch), 0, 48);
        var strength = (isComplete ? 0.85f : 0.45f) * (Painting is null ? 1f : 0.5f); // calmer over a painting
        if (bars > 0) Signal.Draw(sheet, new Rect(from, middle - 42f, bars * pitch, 84f), bars, 4f, (_, place) => Faded(isComplete ? Colors.Orange : Signal.ColorAt(place), strength));
    }

    public static Color Faded(Color color, float strength) => new(color.r, color.g, color.b, color.a * strength);

    /// <summary>They fly off a star that has just landed.</summary>
    /// <param name="part">How much of their time is over, from 0 to 1.</param>
    /// <param name="turn">So that two stars next to each other do not look the same.</param>
    public static void Sparks(Sheet sheet, Vector2 center, float size, float part, int turn)
    {
        if (part is < 0f or >= 1f) return;
        for (var i = 0; i < 8; i++)
        {
            var angle = (i + 0.35f * turn) * Mathf.PI / 4f;
            var way = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
            var far = size * (0.5f + 0.55f * (1f - (1f - part) * (1f - part)));
            sheet.SoftLine(center + way * (far - size * 0.22f * (1f - part)), center + way * far, 7f, Faded(Colors.Yellow, 0.9f * (1f - part)));
        }
    }

    /// <summary>The first row to draw. The selected one stays in the middle where that is possible.</summary>
    public static int FirstRow(int selected, int count, int rows) => Math.Clamp(selected - rows / 2, 0, Math.Max(0, count - rows));

    public static void ScrollBar(Sheet sheet, float left, int first, int rows, int count, float width = ListWidth)
    {
        if (count <= rows) return;
        const float height = Bottom - ListTop;
        var grip = Math.Max(24f, height * rows / count);
        sheet.Fill(new Rect(left + width + 14f, ListTop, 6f, height), Colors.Line);
        sheet.Fill(new Rect(left + width + 14f, ListTop + (height - grip) * first / (count - rows), 6f, grip), Colors.Dim);
    }

    /// <summary>The box of one row in the list.</summary>
    public static void Row(Sheet sheet, Rect row, bool selected)
    {
        sheet.Box(row, Colors.Row, selected ? new Color(0f, 0f, 0f, 0f) : Colors.Line);
        if (!selected) return;
        sheet.Glow(row, Colors.Selected);
        sheet.Box(row, new Color(0f, 0f, 0f, 0f), Color.white);
    }

    /// <summary>The box next to the list, with a title and a small line above that. The rest of it begins 120 below its top.</summary>
    public static void Side(Sheet sheet, Rect box, string label, string title)
    {
        sheet.Box(box, Colors.Panel, Colors.Line);
        sheet.Fill(new Rect(box.x + 24f, box.y + 20f, 8f, 76f), Colors.Blue);
        sheet.Text(new Rect(box.x + 48f, box.y + 14f, box.width - 72f, 36f), label.ToUpperInvariant(), Typeface.Title, 30, Colors.Dim);
        sheet.Text(new Rect(box.x + 48f, box.y + 44f, box.width - 72f, 58f), title.ToUpperInvariant(), Typeface.Title, 56, Color.white);
    }

    /// <summary>One line in a box below the content.</summary>
    public static void Message(Sheet sheet, float left, string text, (Color Fill, Color Edge, Icon Icon) look)
    {
        var box = new Rect(left, Bottom + 10f, ContentWidth, 54f);
        sheet.Box(box, look.Fill, look.Edge);
        sheet.Icon(box.x + 16f, box.y + 10f, 34f, look.Icon);
        sheet.Text(new Rect(box.x + 66f, box.y, box.width - 82f, box.height), text, Typeface.Body, 28, Color.white);
    }

    /// <summary>One line in the same place, for when there is no message.</summary>
    public static void Hint(Sheet sheet, float left, string text, float width = ContentWidth)
    {
        if (text != "") Shade(sheet, new Rect(left + 8f, Bottom + 18f, Math.Min(sheet.Measure(text, Typeface.Body, 28).x, width - 16f), 38f));
        sheet.Text(new Rect(left + 8f, Bottom + 10f, width - 16f, 54f), text, Typeface.Body, 28, Colors.Text);
    }

    /// <summary>The difficulties, next to the button that changes them.</summary>
    /// <param name="note">What there is to know about them.</param>
    /// <param name="below">A second line for each of them.</param>
    public static void Levels(Sheet sheet, float left, float y, float right, Level chosen, string note, Func<Level, string>? below = null)
    {
        const float gap = 10f;
        var height = below is null ? 52f : 80f;
        sheet.Icon(left + 20f, y + 41f + (height - 52f) / 2f, 52f, Icon.Blue);
        sheet.Text(new Rect(left + 88f, y, 300f, 38f), "DIFFICULTY", Typeface.Title, 32, Colors.Dim);
        sheet.Text(new Rect(right - 400f, y, 400f, 38f), note, Typeface.Body, 26, Colors.Dim, TextAnchor.MiddleRight);
        var levels = Enum.GetValues<Level>();
        var pitch = (right - left - 88f + gap) / levels.Length;
        for (var i = 0; i < levels.Length; i++)
        {
            var isChosen = levels[i] == chosen;
            var chip = new Rect(left + 88f + i * pitch, y + 40f, pitch - gap, height);
            sheet.Box(chip, isChosen ? Colors.Selected : Colors.Row, isChosen ? Color.white : Colors.Line);
            sheet.Text(new Rect(chip.x, chip.y + 4f, chip.width, 42f), $"{levels[i]}", Typeface.Body, 28, isChosen ? Color.white : Colors.Dim, TextAnchor.MiddleCenter);
            if (below is not null) sheet.Text(new Rect(chip.x, chip.y + 44f, chip.width, 34f), below(levels[i]), Typeface.Body, 25, isChosen ? Colors.Text : Colors.Dim, TextAnchor.MiddleCenter);
        }
    }

    /// <summary>The same row of buttons as at the bottom of the game's own pages. Start, which tests the guitar, is always the last. Who made the mod is in small letters below them.</summary>
    public static void Buttons(Sheet sheet, float left, params (string Text, bool Works, Icon[] Icons)[] buttons)
    {
        const string test = "Test guitar";
        var made = $"Stage Hero {BuildInfo.Version} by {BuildInfo.Author}";
        var all = buttons.Sum(button => button.Icons.Length * 46f + sheet.Measure(button.Text, Typeface.Hint, 26).x + 36f) + 102f + sheet.Measure(test, Typeface.Hint, 26).x;
        var madeWidth = sheet.Measure(made, Typeface.Body, 20).x;
        Shade(sheet, new Rect(left + 6f, 1010f, all - 6f, 40f));
        Shade(sheet, new Rect(left + ContentWidth - madeWidth, 1048f, madeWidth, 22f));
        var x = left;
        foreach (var (text, works, icons) in buttons)
        {
            var tint = new Color(1f, 1f, 1f, works ? 1f : 0.3f);
            foreach (var icon in icons)
            {
                sheet.Icon(x + 6f, 1010f, 40f, icon, tint);
                x += 46f;
            }

            var width = sheet.Measure(text, Typeface.Hint, 26).x + 8f;
            sheet.Text(new Rect(x + 12f, 1005f, width, 50f), text, Typeface.Hint, 26, Colors.Text * tint);
            x += width + 28f;
        }

        var start = new Rect(x + 4f, 1012f, 86f, 38f);
        sheet.Box(start, Colors.Row, Colors.Dim);
        sheet.Text(start, "START", Typeface.Hint, 20, Colors.Text, TextAnchor.MiddleCenter);
        sheet.Text(new Rect(start.xMax + 12f, 1005f, 200f, 50f), test, Typeface.Hint, 26, Colors.Text);
        sheet.Text(new Rect(left, 1046f, ContentWidth, 26f), made, Typeface.Body, 20, Colors.Dim, TextAnchor.MiddleRight);
    }
}
