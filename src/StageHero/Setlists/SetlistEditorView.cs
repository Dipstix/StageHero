using System.Globalization;
using StageHero.Look;
using StageHero.Play;
using UnityEngine;

namespace StageHero.Setlists;

/// <summary>Draws the page where the player picks songs for a setlist: all songs on the left, and the setlist on the right.</summary>
internal sealed class SetlistEditorView
{
    private const int Rows = SetlistView.Rows - 1; // the first one says how they are sorted

    private readonly Sheet _sheet = new("songs for a setlist", 30000);
    private object? _drawn;

    public void Hide()
    {
        _sheet.Hide();
        _drawn = null;
    }

    /// <param name="isSaved">What the player changes is still there after a restart.</param>
    public void Show(SetlistEditor editor, bool isSaved, Notice notice, bool greenWorks, double now)
    {
        var wanted = (editor.Setlist, editor.Selected, editor.Songs, isSaved, notice.Read(), greenWorks, (Screen.width, Screen.height, (long)now));
        if (wanted.Equals(_drawn)) return;
        _drawn = wanted;

        _sheet.Begin();
        var left = (_sheet.Width - PageParts.ContentWidth) / 2f;
        PageParts.Background(_sheet);
        PageParts.Heading(_sheet, left, editor.Setlist.Name, isSaved ? "Every change is saved at once" : "Your changes are not saved!", isSaved ? Colors.Text : Colors.Orange, isComplete: false);
        DrawHeader(editor, new Rect(left, SetlistView.Top, SetlistView.ListWidth, SetlistView.RowHeight));
        var first = SetlistView.FirstRow(editor.Selected, editor.Songs.Count, Rows);
        for (var i = 0; i < Math.Min(Rows, editor.Songs.Count); i++)
            DrawSong(editor, first + i, new Rect(left, SetlistView.Top + (i + 1) * SetlistView.RowPitch, SetlistView.ListWidth, SetlistView.RowHeight));
        SetlistView.DrawScrollBar(_sheet, left, first, Rows, editor.Songs.Count);
        DrawSetlist(editor, new Rect(left + PageParts.ContentWidth - SetlistView.SideWidth, SetlistView.Top, SetlistView.SideWidth, PageParts.Bottom - SetlistView.Top));
        if (notice.Text != "") PageParts.Message(_sheet, left, notice.Text, Notice.Look(notice.Tone));

        var isIn = editor.PlaceOf(editor.Song) is not null;
        PageParts.Buttons(_sheet, left, ("Navigate", true, new[] { Icon.StrumUp, Icon.StrumDown }), (isIn ? "Take out" : "Put in", greenWorks && (isIn || !editor.IsFull), new[] { Icon.Green }),
            ("Done", true, new[] { Icon.Red }), ("Sort", true, new[] { Icon.Blue }), ($"Hold + strum: {Jump(editor.Sorting)}", true, new[] { Icon.Orange }));
        _sheet.End();
    }

    private static string Jump(SongSorting sorting) => sorting is SongSorting.Title or SongSorting.Artist ? "next letter" : "jump ahead";

    private void DrawHeader(SetlistEditor editor, Rect row)
    {
        _sheet.Box(row, Colors.Header, Colors.Line);
        _sheet.Text(new Rect(row.x + 24f, row.y + 2f, 700f, row.height), $"{editor.Songs.Count} songs by {editor.Sorting}".ToUpperInvariant(), Typeface.Title, 46, Color.white);
        _sheet.Text(new Rect(row.x + 736f, row.y + 2f, 116f, row.height), "LENGTH", Typeface.Title, 26, Colors.Dim, TextAnchor.MiddleRight);
        _sheet.Text(new Rect(row.x + 868f, row.y + 2f, 110f, row.height), "INTENSITY", Typeface.Title, 26, Colors.Dim, TextAnchor.MiddleRight);
    }

    private void DrawSong(SetlistEditor editor, int index, Rect row)
    {
        var song = editor.Songs[index];
        SetlistView.DrawRow(_sheet, row, index == editor.Selected);

        // The place in the setlist. Other songs show the letter or number that a jump goes to, where a new one begins.
        if (editor.PlaceOf(song) is { } place)
        {
            var badge = new Rect(row.x + 18f, row.y + 14f, 58f, row.height - 28f);
            _sheet.Box(badge, Colors.Blue, Colors.Blue);
            _sheet.Text(new Rect(badge.x, badge.y + 2f, badge.width, badge.height), $"{place}", Typeface.Title, 40, new Color(0.02f, 0.03f, 0.08f), TextAnchor.MiddleCenter);
        }
        else if (index == 0 || editor.GroupOf(editor.Songs[index - 1]) != editor.GroupOf(song))
        {
            var group = editor.GroupOf(song);
            _sheet.Text(new Rect(row.x + 4f, row.y + 2f, 86f, row.height), group.ToUpperInvariant(), Typeface.Title, group.Length > 2 ? 28 : 38, Colors.Dim, TextAnchor.MiddleCenter);
        }

        const float width = 620f;
        _sheet.Text(new Rect(row.x + 104f, row.y + 6f, width, 40f), song.Title, Typeface.Body, 30, Colors.Text);
        _sheet.Text(new Rect(row.x + 104f, row.y + 42f, width, 34f), song.Artist, Typeface.Body, 25, Colors.Blue);
        _sheet.Text(new Rect(row.x + 736f, row.y, 116f, row.height), SetTexts.Time(song.Seconds), Typeface.Body, 28, Colors.Text, TextAnchor.MiddleRight);
        _sheet.Text(new Rect(row.x + 900f, row.y, 78f, row.height), song.Rating(editor.Level)?.ToString("0.0", CultureInfo.InvariantCulture) ?? "-", Typeface.Body, 28, Colors.Text, TextAnchor.MiddleRight);
    }

    private void DrawSetlist(SetlistEditor editor, Rect box)
    {
        _sheet.Box(box, Colors.Panel, Colors.Line);
        var songs = editor.Chosen;
        _sheet.Fill(new Rect(box.x + 24f, box.y + 20f, 8f, 76f), Colors.Blue);
        _sheet.Text(new Rect(box.x + 48f, box.y + 14f, box.width - 72f, 36f), "THE SET", Typeface.Title, 30, Colors.Dim);
        _sheet.Text(new Rect(box.x + 48f, box.y + 44f, box.width - 72f, 58f), (songs.Count == 0 ? "No songs yet" : SetTexts.Size(songs)).ToUpperInvariant(), Typeface.Title, 56, Color.white);
        var gone = editor.Gone switch { 0 => "", 1 => "One more song is not in the game now.", var count => $"{count} more songs are not in the game now." };
        var room = gone != "" && songs.Count > 0 ? 44f : 0f;
        var inner = new Rect(box.x + 24f, box.y + 120f, box.width - 48f, box.height - 136f - room);
        if (room > 0f) _sheet.Text(new Rect(inner.x + 48f, inner.yMax, inner.width - 48f, room), gone, Typeface.Body, 25, Colors.Dim);
        const string how = "Press green to put the selected song in, and once more to take it out. The set is played in the order in which you pick the songs.";
        const string leftOver = "\n\nThe songs that were in it are not in the game now. ";
        var remove = editor.Gone == 0 ? "" : leftOver + (editor.IsEmptied ? "When you go back, they are removed together with this setlist. Put a song in to keep them." : "To remove this setlist, put any song in and take it out again.");
        if (songs.Count == 0) _sheet.Text(inner, how + remove, Typeface.Body, 28, Colors.Text, TextAnchor.UpperLeft, wrap: true);
        else SetlistView.DrawSongs(_sheet, inner, songs, showEnd: true);
    }
}
