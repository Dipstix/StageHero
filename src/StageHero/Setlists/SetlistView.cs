using StageHero.Look;
using StageHero.Play;
using StageHero.Songs;
using UnityEngine;

namespace StageHero.Setlists;

/// <summary>Draws the setlists page: what there is to play on the left, and the songs of the selected line and the difficulty on the right.</summary>
internal sealed class SetlistView
{
    private readonly Sheet _sheet = new("setlists", 30000);
    private object? _drawn;

    public void Hide()
    {
        _sheet.Hide();
        _drawn = null;
    }

    /// <summary>Shows the page. Like the campaign page it is only worked out again if it changed, or once a second.</summary>
    public void Show(SetlistMenu menu, bool venuesAreOff, Notice notice, bool greenWorks, double now)
    {
        var wanted = (menu.Selected, menu.Songs, menu.Lines, menu.Level, notice.Read(), greenWorks, (Screen.width, Screen.height, (long)now));
        if (wanted.Equals(_drawn)) return;
        _drawn = wanted;

        _sheet.Begin();
        var left = (_sheet.Width - PageParts.ContentWidth) / 2f;
        PageParts.Background(_sheet);
        PageParts.Heading(_sheet, left, "Setlists", "Songs in a row, without going back to the menu", Colors.Text, isComplete: false);
        var first = PageParts.FirstRow(menu.Selected, menu.Lines.Count, PageParts.ListRows);
        for (var i = 0; i < Math.Min(PageParts.ListRows, menu.Lines.Count); i++) DrawLine(menu, menu.Lines[first + i], first + i == menu.Selected, new Rect(left, PageParts.ListTop + i * PageParts.RowPitch, PageParts.ListWidth, PageParts.RowHeight));
        PageParts.ScrollBar(_sheet, left, first, PageParts.ListRows, menu.Lines.Count);

        const float levelsHeight = 112f;
        var side = new Rect(left + PageParts.ContentWidth - PageParts.SideWidth, PageParts.ListTop, PageParts.SideWidth, PageParts.Bottom - PageParts.ListTop - levelsHeight - 8f);
        DrawSongs(menu, side);
        var levels = new Rect(side.x, side.yMax + 8f, side.width, levelsHeight);
        _sheet.Box(levels, Colors.Panel, Colors.Line);
        PageParts.Levels(_sheet, levels.x, levels.y + 8f, levels.xMax - 24f, menu.Level, "As in the game's own menus");
        DrawMessage(menu, venuesAreOff, left, notice);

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
            sheet.Text(new Rect(box.x + 48f, y, box.width - 48f - 110f, pitch), songs[i].Title, Typeface.Body, 27, Colors.Text);
            sheet.Text(new Rect(box.xMax - 104f, y, 104f, pitch), SetTexts.Time(songs[i].Seconds), Typeface.Body, 25, Colors.Dim, TextAnchor.MiddleRight);
        }

        if (!showEnd && shown < songs.Count) More(y, $"and {songs.Count - shown} more");

        float More(float at, string text)
        {
            sheet.Text(new Rect(box.x + 48f, at, box.width - 48f, pitch), text, Typeface.Body, 25, Colors.Dim);
            return at + pitch;
        }
    }

    private void DrawLine(SetlistMenu menu, SetLine line, bool selected, Rect row)
    {
        PageParts.Row(_sheet, row, selected);
        var songs = menu.SongsOf(line);
        var (icon, title, about) = line.Kind switch
        {
            SetKind.RandomSong => (Icon.Music, "Random song", $"One of {menu.SongsToPickFrom}. You find out which on stage."),
            SetKind.RandomSet => (Icon.Music, "Random set", $"{SetTexts.Size(songs)}, from easy to hard"),
            SetKind.New => (Icon.Star, "New setlist", $"Your own songs in your own order, up to {SetlistBook.MostSongs}"),
            _ => (Icon.Star, line.Setlist!.Name, songs.Count == 0 ? "None of its songs are in the game now" : SetTexts.Size(songs)),
        };

        var isRandom = line.Kind is SetKind.RandomSong or SetKind.RandomSet;
        if (line.Kind == SetKind.New) _sheet.Text(new Rect(row.x + 4f, row.y, 86f, row.height), "+", Typeface.Title, 60, Colors.Orange, TextAnchor.MiddleCenter);
        else _sheet.Icon(row.x + 27f, row.y + 21f, 40f, icon, isRandom ? Colors.Orange : Colors.Blue);
        _sheet.Text(new Rect(row.x + 104f, row.y + 6f, 870f, 42f), title, Typeface.Body, 32, Color.white);
        _sheet.Text(new Rect(row.x + 104f, row.y + 43f, 870f, 34f), about, Typeface.Body, 25, selected ? Colors.Text : Colors.Dim);
    }

    private void DrawSongs(SetlistMenu menu, Rect box)
    {
        var songs = menu.Songs;
        var (label, title) = menu.Line.Kind switch
        {
            SetKind.RandomSong => ("Surprise", "What will it be?"),
            SetKind.RandomSet => ("Tonight's set", SetTexts.Size(songs)),
            SetKind.New => ("Your own", "A new setlist"),
            _ => (menu.Line.Setlist!.Name, SetTexts.Size(songs)),
        };
        PageParts.Side(_sheet, box, label, title);

        var inner = new Rect(box.x + 24f, box.y + 120f, box.width - 48f, box.height - 136f);
        var about = menu.Line.Kind switch
        {
            SetKind.RandomSong => $"Press green, and one of {menu.SongsToPickFrom} songs begins. None comes twice until half of them have had their turn.",
            SetKind.New => "Press green, and then pick songs from everything in your game. They are played in the order in which you pick them.",
            _ when songs.Count == 0 => "Its songs are not in the game now. Perhaps the mod that adds them is off.",
            _ => null,
        };
        if (about is not null) _sheet.Text(inner, about, Typeface.Body, 28, Colors.Text, TextAnchor.UpperLeft, wrap: true);
        else DrawSongs(_sheet, inner, songs, showEnd: false);
    }

    /// <summary>One line that says what matters most now.</summary>
    private void DrawMessage(SetlistMenu menu, bool venuesAreOff, float left, Notice notice)
    {
        if (notice.Text != "")
        {
            PageParts.Message(_sheet, left, notice.Text, Notice.Look(notice.Tone));
            return;
        }

        PageParts.Hint(_sheet, left, SetTexts.About(menu, venuesAreOff));
    }
}
