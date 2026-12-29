using System.Globalization;
using StageHero.Look;
using StageHero.Play;
using StageHero.Songs;
using UnityEngine;

namespace StageHero.Setlists;

/// <summary>Draws the setlists page: what there is to play on the left, and the songs of the selected line and the difficulty on the right.</summary>
internal sealed class SetlistView
{
    public const float Top = 136f;
    public const float RowPitch = 88f;
    public const float RowHeight = 82f;
    public const int Rows = 9;
    public const float ListWidth = 1000f;
    public const float SideWidth = 688f;

    private readonly Sheet _sheet = new("setlists", 30000);
    private object? _drawn;

    public void Hide()
    {
        _sheet.Hide();
        _drawn = null;
    }

    /// <summary>Shows the page. Like the campaign page it is only worked out again if it changed, or once a second.</summary>
    public void Show(SetlistMenu menu, Notice notice, bool greenWorks, double now)
    {
        var wanted = (menu.Selected, menu.Songs, menu.Lines, menu.Level, notice.Read(), greenWorks, (Screen.width, Screen.height, (long)now));
        if (wanted.Equals(_drawn)) return;
        _drawn = wanted;

        _sheet.Begin();
        var left = (_sheet.Width - PageParts.ContentWidth) / 2f;
        PageParts.Background(_sheet);
        PageParts.Heading(_sheet, left, "Setlists", "Songs in a row, without going back to the menu", Colors.Text, isComplete: false);
        var first = FirstRow(menu.Selected, menu.Lines.Count, Rows);
        for (var i = 0; i < Math.Min(Rows, menu.Lines.Count); i++) DrawLine(menu, menu.Lines[first + i], first + i == menu.Selected, new Rect(left, Top + i * RowPitch, ListWidth, RowHeight));
        DrawScrollBar(_sheet, left, first, Rows, menu.Lines.Count);

        const float levelsHeight = 112f;
        var side = new Rect(left + PageParts.ContentWidth - SideWidth, Top, SideWidth, PageParts.Bottom - Top - levelsHeight - 8f);
        DrawSongs(menu, side);
        var levels = new Rect(side.x, side.yMax + 8f, side.width, levelsHeight);
        _sheet.Box(levels, Colors.Panel, Colors.Line);
        PageParts.Levels(_sheet, levels.x, levels.y + 8f, levels.xMax - 24f, menu.Level, "As in the game's own menus");
        DrawMessage(menu, left, notice);

        var isNew = menu.Line.Kind == SetKind.New;
        var yellow = menu.Line.Kind switch { SetKind.RandomSet => "Other songs", SetKind.Own => "Change", _ => null };
        var buttons = new List<(string, bool, Icon[])>
        {
            ("Navigate", true, new[] { Icon.StrumUp, Icon.StrumDown }), (isNew ? "Make one" : "Play", greenWorks && (isNew ? menu.CanChange : menu.CanPlay), new[] { Icon.Green }), ("Back", true, new[] { Icon.Red }),
        };
        if (yellow is not null) buttons.Add((yellow, true, new[] { Icon.Yellow }));
        buttons.Add(("Difficulty", true, new[] { Icon.Blue }));
        PageParts.Buttons(_sheet, left, buttons.ToArray());
        _sheet.End();
    }

    /// <summary>The selected row stays in the middle where that is possible.</summary>
    public static int FirstRow(int selected, int count, int rows) => Math.Clamp(selected - rows / 2, 0, Math.Max(0, count - rows));

    public static void DrawScrollBar(Sheet sheet, float left, int first, int rows, int count)
    {
        if (count <= rows) return;
        const float height = PageParts.Bottom - Top;
        var grip = Math.Max(24f, height * rows / count);
        sheet.Fill(new Rect(left + ListWidth + 14f, Top, 6f, height), Colors.Line);
        sheet.Fill(new Rect(left + ListWidth + 14f, Top + (height - grip) * first / (count - rows), 6f, grip), Colors.Dim);
    }

    public static void DrawRow(Sheet sheet, Rect row, bool selected)
    {
        sheet.Box(row, Colors.Row, selected ? new Color(0f, 0f, 0f, 0f) : Colors.Line);
        if (!selected) return;
        sheet.Glow(row, Colors.Selected);
        sheet.Box(row, new Color(0f, 0f, 0f, 0f), Color.white);
    }

    /// <summary>The songs in the order in which they are played.</summary>
    /// <param name="showEnd">If there is no room for all, the last ones are shown and not the first.</param>
    public static void DrawSongs(Sheet sheet, Rect box, IReadOnlyList<Songs.Song> songs, bool showEnd)
    {
        const float pitch = 44f;
        var room = (int)(box.height / pitch);
        var shown = songs.Count <= room ? songs.Count : room - 1; // a line says how many there are more
        var first = showEnd ? songs.Count - shown : 0;
        var y = box.y;
        if (first > 0) y = More(y, $"{first} more before these");
        for (var i = first; i < first + shown; i++, y += pitch)
        {
            sheet.Text(new Rect(box.x, y + 1f, 44f, pitch), $"{i + 1}", Typeface.Title, 32, Colors.Blue);
            sheet.Text(new Rect(box.x + 48f, y, box.width - 48f - 90f, pitch), Fitting(sheet, $"{songs[i].Title}", box.width - 48f - 90f, 27), Typeface.Body, 27, Colors.Text);
            sheet.Text(new Rect(box.xMax - 84f, y, 84f, pitch), Time(songs[i].Seconds), Typeface.Body, 25, Colors.Dim, TextAnchor.MiddleRight);
        }

        if (!showEnd && shown < songs.Count) More(y, $"and {songs.Count - shown} more");

        float More(float at, string text)
        {
            sheet.Text(new Rect(box.x + 48f, at, box.width - 48f, pitch), text, Typeface.Body, 25, Colors.Dim);
            return at + pitch;
        }
    }

    public static string Time(double seconds) => TimeSpan.FromSeconds(seconds).ToString(@"m\:ss", CultureInfo.InvariantCulture);

    /// <summary>Such as "5 songs, 21 minutes".</summary>
    public static string Size(IReadOnlyList<Songs.Song> songs)
    {
        var minutes = Math.Max(1, (int)Math.Round(songs.Sum(song => song.Seconds) / 60));
        return $"{(songs.Count == 1 ? "1 song" : $"{songs.Count} songs")}, {(minutes == 1 ? "1 minute" : $"{minutes} minutes")}";
    }

    public static string Fitting(Sheet sheet, string text, float width, int size)
    {
        if (sheet.Measure(text, Typeface.Body, size).x <= width) return text;
        var length = text.Length;
        while (length > 1 && sheet.Measure(text[..length].TrimEnd() + "...", Typeface.Body, size).x > width) length--;
        return text[..length].TrimEnd() + "...";
    }

    private void DrawLine(SetlistMenu menu, SetLine line, bool selected, Rect row)
    {
        DrawRow(_sheet, row, selected);
        var songs = menu.SongsOf(line);
        var (icon, title, about) = line.Kind switch
        {
            SetKind.RandomSong => (Icon.Music, "Random song", $"One of {menu.SongsToPickFrom}. You find out which on stage."),
            SetKind.RandomSet => (Icon.Music, "Random set", $"{Size(songs)}, from easy to hard"),
            SetKind.New => (Icon.Star, "New setlist", $"Your own songs in your own order, up to {SetlistBook.MostSongs}"),
            _ => (Icon.Star, line.Setlist!.Name, songs.Count == 0 ? "None of its songs are in the game now" : Size(songs)),
        };

        var isRandom = line.Kind is SetKind.RandomSong or SetKind.RandomSet;
        if (line.Kind == SetKind.New) _sheet.Text(new Rect(row.x + 4f, row.y, 86f, row.height), "+", Typeface.Title, 60, Colors.Orange, TextAnchor.MiddleCenter);
        else _sheet.Icon(row.x + 27f, row.y + 21f, 40f, icon, isRandom ? Colors.Orange : Colors.Blue);
        _sheet.Text(new Rect(row.x + 104f, row.y + 6f, 870f, 42f), Fitting(_sheet, title, 870f, 32), Typeface.Body, 32, Color.white);
        _sheet.Text(new Rect(row.x + 104f, row.y + 43f, 870f, 34f), about, Typeface.Body, 25, selected ? Colors.Text : Colors.Dim);
    }

    private void DrawSongs(SetlistMenu menu, Rect box)
    {
        _sheet.Box(box, Colors.Panel, Colors.Line);
        var songs = menu.Songs;
        var (label, title) = menu.Line.Kind switch
        {
            SetKind.RandomSong => ("Surprise", "What will it be?"),
            SetKind.RandomSet => ("Tonight's set", Size(songs)),
            SetKind.New => ("Your own", "A new setlist"),
            _ => (menu.Line.Setlist!.Name, Size(songs)),
        };
        _sheet.Fill(new Rect(box.x + 24f, box.y + 20f, 8f, 76f), Colors.Blue);
        _sheet.Text(new Rect(box.x + 48f, box.y + 14f, box.width - 72f, 36f), Fitting(_sheet, label.ToUpperInvariant(), box.width - 72f, 30), Typeface.Title, 30, Colors.Dim);
        _sheet.Text(new Rect(box.x + 48f, box.y + 44f, box.width - 72f, 58f), title.ToUpperInvariant(), Typeface.Title, 56, Color.white);

        var inner = new Rect(box.x + 24f, box.y + 120f, box.width - 48f, box.height - 136f);
        var about = menu.Line.Kind switch
        {
            SetKind.RandomSong => $"Press green, and one of {menu.SongsToPickFrom} songs begins. None comes twice until half of them have had their turn.",
            SetKind.New => "Press green, and then pick songs from everything in your game. They are played in the order in which you pick them.",
            _ => null,
        };
        if (about is not null) _sheet.Text(inner, about, Typeface.Body, 28, Colors.Text, TextAnchor.UpperLeft, wrap: true);
        else DrawSongs(_sheet, inner, songs, showEnd: false);
    }

    /// <summary>One line that says what matters most now.</summary>
    private void DrawMessage(SetlistMenu menu, float left, Notice notice)
    {
        if (notice.Text != "")
        {
            PageParts.Message(_sheet, left, notice.Text, Notice.Look(notice.Tone));
            return;
        }

        var text = menu.Missing switch
        {
            0 => "These count in Stage Tour like any other song. Each one is at another venue.",
            1 => $"One song of this setlist is not in the game now or has no guitar part on {menu.Level}. It is skipped.",
            var missing => $"{missing} songs of this setlist are not in the game now or have no guitar part on {menu.Level}. They are skipped.",
        };
        _sheet.Text(new Rect(left + 8f, PageParts.Bottom + 10f, PageParts.ContentWidth - 16f, 54f), text, Typeface.Body, 28, Colors.Text);
    }
}
