using StageHero.Careers;
using StageHero.Look;
using UnityEngine;

namespace StageHero.Loader;

/// <summary>Draws the page for the player's own songs: their folders and how to add one on the left, and how much of each career is there on the right.</summary>
internal sealed class ImportView
{
    private readonly Sheet _sheet = new("your songs", 30000);
    private object? _drawn;

    public void Hide()
    {
        _sheet.Hide();
        _drawn = null;
    }

    /// <summary>Shows the page. Like the other pages it is only worked out again if it changed, or once a second.</summary>
    public void Show(ImportPage page, Notice notice, bool greenWorks, double now)
    {
        var wanted = (page.Selected, page.Lines, page.Careers, page.News, page.IsSearching, page.IsStopping, notice.Read(), greenWorks, PageParts.Seen(now));
        if (wanted.Equals(_drawn)) return;
        _drawn = wanted;

        PageParts.Begin(_sheet);
        var left = (_sheet.Width - PageParts.ContentWidth) / 2f;
        PageParts.Heading(_sheet, left, "Your songs", "Songs are read where they are. Nothing is copied or changed.", Colors.Text, isComplete: false);
        var first = PageParts.FirstRow(page.Selected, page.Lines.Count, PageParts.ListRows);
        for (var i = 0; i < Math.Min(PageParts.ListRows, page.Lines.Count); i++) DrawLine(page, page.Lines[first + i], first + i == page.Selected, new Rect(left, PageParts.ListTop + i * PageParts.RowPitch, PageParts.ListWidth, PageParts.RowHeight));
        PageParts.ScrollBar(_sheet, left, first, PageParts.ListRows, page.Lines.Count);
        DrawCareers(page, new Rect(left + PageParts.ContentWidth - PageParts.SideWidth, PageParts.ListTop, PageParts.SideWidth, PageParts.Bottom - PageParts.ListTop));

        const string restart = "Start the game again to play them.";
        if (notice.Text != "") PageParts.Message(_sheet, left, notice.Text, Notice.Look(notice.Tone));
        else if (page.News is { } news) PageParts.Message(_sheet, left, page.NeedsRestart && !page.IsProblem ? $"{news} {restart}" : news, Notice.Look(page.IsProblem ? Tone.Problem : Tone.Good));
        else if (page.NeedsRestart) PageParts.Message(_sheet, left, $"Your list has changed. {restart}", Notice.Look(Tone.Plain));
        else PageParts.Hint(_sheet, left, "Stage Hero comes with no songs. It plays the ones that you made from your own discs.");

        var green = page.Line.Kind switch { ImportKind.Place => "Open folder", ImportKind.Found => "Add", ImportKind.Search => page.IsStopping ? "Stopping" : page.IsSearching ? "Stop" : "Search", _ => "Add" };
        var buttons = new List<(string, bool, Icon[])> { ("Navigate", true, new[] { Icon.StrumUp, Icon.StrumDown }), (green, greenWorks, new[] { Icon.Green }) };
        if (page.CanRemove) buttons.Add(("Take out", true, new[] { Icon.Yellow }));
        buttons.Add(("Back", true, new[] { Icon.Red }));
        PageParts.Buttons(_sheet, left, buttons.ToArray());
        _sheet.End();
    }

    private void DrawLine(ImportPage page, ImportLine line, bool selected, Rect row)
    {
        PageParts.Row(_sheet, row, selected);
        var (title, about) = line switch
        {
            { Kind: ImportKind.Place, Place: { } place } => (Short(place.Folder), page.Careers is null ? "Counting the songs..." : place.Songs is null or 0 ? "No songs in here yet" : Songs(place)),
            { Kind: ImportKind.Found, Place: { } place } => (Short(place.Folder), $"Found: {Songs(place)}"),
            { Kind: ImportKind.Search } => page.IsStopping ? ("Stopping...", $"Reading the {page.SoFar} that were found") : page.IsSearching ? ("Looking for songs...", $"{page.SoFar} so far. You can stop with green.") : (page.HasSearched ? "Look again" : "Find my songs", "Looks through the drives of this PC for you"),
            _ => ("Add a folder that I copied", "In File Explorer, right-click the folder and choose Copy as path"),
        };
        if (line.Kind is ImportKind.Search or ImportKind.Copied) _sheet.Text(new Rect(row.x + 4f, row.y, 86f, row.height), line.Kind == ImportKind.Search ? "?" : "+", Typeface.Title, 60, Colors.Orange, TextAnchor.MiddleCenter);
        else if (line.Kind == ImportKind.Found) _sheet.Icon(row.x + 27f, row.y + 21f, 40f, Icon.Star, Colors.Orange);
        else _sheet.Icon(row.x + 27f, row.y + 21f, 40f, Icon.Music, Colors.Blue);
        _sheet.Text(new Rect(row.x + 104f, row.y + 6f, 870f, 42f), title, Typeface.Body, 32, Color.white);
        _sheet.Text(new Rect(row.x + 104f, row.y + 43f, 870f, 34f), about, Typeface.Body, 25, selected ? Colors.Text : Colors.Dim);
    }

    private void DrawCareers(ImportPage page, Rect box)
    {
        PageParts.Side(_sheet, box, "With these songs", "Your careers");
        var y = box.y + 124f;
        if (page.Careers is not { } careers)
        {
            _sheet.Text(new Rect(box.x + 24f, y, box.width - 48f, 40f), "Counting...", Typeface.Body, 28, Colors.Dim);
            return;
        }

        foreach (var career in careers)
        {
            _sheet.Text(new Rect(box.x + 24f, y, box.width - 48f, 52f), career.Name.ToUpperInvariant(), Typeface.Title, 44, career.IsReady ? Color.white : Colors.Dim);
            _sheet.Text(new Rect(box.x + 24f, y, box.width - 48f, 52f), career.IsReady ? "Ready" : $"{career.Songs} of {career.Count}", Typeface.Body, 30, career.IsReady ? Colors.Orange : Colors.Text, TextAnchor.MiddleRight);
            var bar = new Rect(box.x + 24f, y + 56f, box.width - 48f, 10f);
            _sheet.Fill(bar, Colors.Line);
            if (career.Songs > 0) _sheet.Fill(new Rect(bar.x, bar.y, bar.width * career.Songs / career.Count, bar.height), career.IsReady ? Colors.Orange : Colors.Blue);
            y += 104f;
        }

        var about = careers.All(career => career.IsReady) ? "All of them are here."
            : careers.Any(career => career.Songs > 0 && !career.IsReady) ? $"A career opens when all its songs are there. Which ones are missing is in BepInEx\\LogOutput.log after the next start{(page.Lines.Any(line => line is { Kind: ImportKind.Place, Place: { } place } && page.IsOurs(place)) ? ", and in the note in your songs folder" : "")}."
            : "A career opens when all its songs are there. Each song is a folder in the Clone Hero format: song.ini, notes.mid or notes.chart, and the sound.";
        _sheet.Text(new Rect(box.x + 24f, y + 6f, box.width - 48f, box.yMax - y - 20f), about, Typeface.Body, 27, Colors.Text, TextAnchor.UpperLeft, wrap: true);
    }

    private static string Songs(SongPlace place) => $"{(place.Songs == 1 ? "1 song" : $"{place.Songs} songs")}, {(place.ForCareers == 0 ? "none" : place.ForCareers == place.Songs ? "all" : $"{place.ForCareers}")} of them for the careers";

    /// <summary>The end of a path says more than its middle.</summary>
    private static string Short(string folder) => folder.Length <= 52 ? folder : $"{folder[..12]}...{folder[^37..]}";
}
