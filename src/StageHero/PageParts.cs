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

    public static void Background(Sheet sheet)
    {
        sheet.Fill(new Rect(0f, 0f, sheet.Width, sheet.Height), new Color(0.006f, 0.007f, 0.015f));
        if (GameLook.Background() is { } background) sheet.Picture(new Rect(0f, 0f, sheet.Width, sheet.Height), background, new Color(0.55f, 0.55f, 0.55f));
    }

    /// <summary>The page's title and a line at the right, with the signal in the room between them.</summary>
    /// <param name="isComplete">The signal is all gold.</param>
    public static void Heading(Sheet sheet, float left, string title, string text, Color textColor, bool isComplete)
    {
        const float middle = 72f;
        const int titleSize = 92, textSize = 30;
        const float pitch = 13f;
        title = title.ToUpperInvariant();
        sheet.Text(new Rect(left, middle - 50f, 900f, 104f), title, Typeface.Title, titleSize, Color.white);
        sheet.Text(new Rect(left + 700f, middle - 30f, ContentWidth - 700f, 60f), text, Typeface.Body, textSize, textColor, TextAnchor.MiddleRight);

        var from = left + sheet.Measure(title, Typeface.Title, titleSize).x + 28f;
        var bars = Math.Clamp((int)((left + ContentWidth - sheet.Measure(text, Typeface.Body, textSize).x - 48f - from) / pitch), 0, 48);
        if (bars > 0) Signal.Draw(sheet, new Rect(from, middle - 42f, bars * pitch, 84f), bars, 4f, (_, place) => Faded(isComplete ? Colors.Orange : Signal.ColorAt(place), isComplete ? 0.85f : 0.45f));
    }

    public static Color Faded(Color color, float strength) => new(color.r, color.g, color.b, color.a * strength);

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
    public static void Hint(Sheet sheet, float left, string text) => sheet.Text(new Rect(left + 8f, Bottom + 10f, ContentWidth - 16f, 54f), text, Typeface.Body, 28, Colors.Text);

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
        sheet.Text(new Rect(start.xMax + 12f, 1005f, 200f, 50f), "Test guitar", Typeface.Hint, 26, Colors.Text);
        sheet.Text(new Rect(left, 1046f, ContentWidth, 26f), $"Stage Hero {BuildInfo.Version} by {BuildInfo.Author}", Typeface.Body, 20, Colors.Dim, TextAnchor.MiddleRight);
    }
}
