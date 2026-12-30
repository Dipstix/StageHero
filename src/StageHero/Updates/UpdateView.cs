using StageHero.Look;
using UnityEngine;

namespace StageHero.Updates;

/// <summary>Draws the page about a newer version: the choices on the left, and more about the selected one on the right.</summary>
internal sealed class UpdateView
{
    private readonly Sheet _sheet = new("new version", 30000);
    private object? _drawn;

    public void Hide()
    {
        _sheet.Hide();
        _drawn = null;
    }

    /// <summary>Shows the page. Like the other pages it is only worked out again if it changed, or once a second.</summary>
    /// <param name="version">The version that the player has.</param>
    public void Show(UpdatePage page, string version, Notice notice, bool greenWorks, double now)
    {
        var wanted = (page, page.Selected, notice.Read(), greenWorks, PageParts.Seen(now));
        if (wanted.Equals(_drawn)) return;
        _drawn = wanted;

        PageParts.Begin(_sheet);
        var left = (_sheet.Width - PageParts.ContentWidth) / 2f;
        PageParts.Heading(_sheet, left, "New version", $"Stage Hero {page.Latest} is out. You have {version}.", Colors.Text, isComplete: false);
        for (var i = 0; i < page.Lines.Count; i++)
        {
            var (line, row) = (page.Lines[i], new Rect(left, PageParts.ListTop + i * PageParts.RowPitch, PageParts.ListWidth, PageParts.RowHeight));
            PageParts.Row(_sheet, row, i == page.Selected);
            _sheet.Text(new Rect(row.x + 36f, row.y + 6f, 930f, 42f), line.Title, Typeface.Body, 32, Color.white);
            _sheet.Text(new Rect(row.x + 36f, row.y + 43f, 930f, 34f), line.About, Typeface.Body, 25, i == page.Selected ? Colors.Text : Colors.Dim);
        }

        var isSite = page.Line.Choice == UpdateChoice.Site;
        var side = new Rect(left + PageParts.ContentWidth - PageParts.SideWidth, PageParts.ListTop, PageParts.SideWidth, 5f * PageParts.RowPitch - (PageParts.RowPitch - PageParts.RowHeight));
        PageParts.Side(_sheet, side, isSite ? "Get it from" : "Leave it", page.Line.Title);
        _sheet.Text(new Rect(side.x + 24f, side.y + 120f, side.width - 48f, side.height - 200f), page.Line.More, Typeface.Body, 28, Colors.Text, TextAnchor.UpperLeft, wrap: true);
        _sheet.Text(new Rect(side.x + 24f, side.yMax - 60f, side.width - 48f, 40f), page.Line.Address.Replace("https://", ""), Typeface.Body, 21, Colors.Dim);

        if (notice.Text != "") PageParts.Message(_sheet, left, notice.Text, Notice.Look(notice.Tone));
        else PageParts.Hint(_sheet, left, UpdateTexts.ModManager);
        PageParts.Buttons(_sheet, left, ("Navigate", true, new[] { Icon.StrumUp, Icon.StrumDown }), (isSite ? "Open" : "Choose", greenWorks, new[] { Icon.Green }), ("Back", true, new[] { Icon.Red }));
        _sheet.End();
    }
}
