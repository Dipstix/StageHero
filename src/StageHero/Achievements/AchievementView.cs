using StageHero.Look;
using UnityEngine;

namespace StageHero.Achievements;

/// <summary>Draws the achievements: all of them on the left, and more about the selected one on the right.</summary>
internal sealed class AchievementView
{
    private readonly Sheet _sheet = new("achievements", 30000);
    private object? _drawn;

    public void Hide()
    {
        _sheet.Hide();
        _drawn = null;
    }

    /// <summary>Shows the page. Like the other pages it is only worked out again if it changed, or once a second.</summary>
    public void Show(AchievementPage page, Notice notice, double now)
    {
        var wanted = (page, page.Selected, notice.Read(), PageParts.Seen(now));
        if (wanted.Equals(_drawn)) return;
        _drawn = wanted;

        PageParts.Begin(_sheet);
        var left = (_sheet.Width - PageParts.ContentWidth) / 2f;
        PageParts.Heading(_sheet, left, "Achievements", $"{page.Done} of {page.Lines.Count}", Colors.Text, isComplete: page.Done == page.Lines.Count, textScale: 1.4f);
        var first = PageParts.FirstRow(page.Selected, page.Lines.Count, PageParts.ListRows);
        for (var i = first; i < Math.Min(page.Lines.Count, first + PageParts.ListRows); i++) DrawRow(page.Lines[i], i == page.Selected, new Rect(left, PageParts.ListTop + (i - first) * PageParts.RowPitch, PageParts.ListWidth, PageParts.RowHeight));
        PageParts.ScrollBar(_sheet, left, first, PageParts.ListRows, page.Lines.Count);
        DrawSide(page, new Rect(left + PageParts.ContentWidth - PageParts.SideWidth, PageParts.ListTop, PageParts.SideWidth, PageParts.Bottom - PageParts.ListTop));

        if (notice.Text != "") PageParts.Message(_sheet, left, notice.Text, Notice.Look(notice.Tone));
        else PageParts.Hint(_sheet, left, page.Hint);
        PageParts.Buttons(_sheet, left, ("Navigate", true, new[] { Icon.StrumUp, Icon.StrumDown }), ("Back", true, new[] { Icon.Red }), ("Hold + strum: next kind", true, new[] { Icon.Orange }));
        _sheet.End();
    }

    private void DrawRow(AchievementLine line, bool selected, Rect row)
    {
        PageParts.Row(_sheet, row, selected);
        DrawStar(new Rect(row.x + 18f, row.y + 16f, 50f, 50f), line.IsDone);
        _sheet.Text(new Rect(row.x + 88f, row.y + 6f, 660f, 42f), line.Achievement.Name, Typeface.Body, 32, line.IsDone || selected ? Color.white : Colors.Dim);
        _sheet.Text(new Rect(row.x + 88f, row.y + 43f, row.width - 104f, 34f), line.Achievement.About, Typeface.Body, 24, selected ? Colors.Text : Colors.Dim);
        _sheet.Text(new Rect(row.xMax - 344f, row.y + 6f, 320f, 42f), line.IsDone ? "Done" : line.Count, Typeface.Body, 28, line.IsDone ? Colors.Orange : Colors.Blue, TextAnchor.MiddleRight);
    }

    private void DrawSide(AchievementPage page, Rect side)
    {
        const float bar = 30f;
        var (line, group) = (page.Line, page.Line.Achievement.Group);
        PageParts.Side(_sheet, side, group, line.Achievement.Name);
        DrawStar(new Rect(side.center.x - 130f, side.y + 150f, 260f, 260f), line.IsDone);
        _sheet.Text(new Rect(side.x + 24f, side.y + 440f, side.width - 48f, 120f), line.Achievement.About, Typeface.Body, 32, Color.white, TextAnchor.UpperCenter, wrap: true);
        _sheet.Text(new Rect(side.x + 24f, side.y + 566f, side.width - 48f, 60f), line.IsDone ? "DONE" : line.HasSteps ? line.Count.ToUpperInvariant() : "NOT YET", Typeface.Title, 54, line.IsDone ? Colors.Orange : Colors.Text, TextAnchor.MiddleCenter);
        if (line.HasSteps)
        {
            var way = new Rect(side.x + 60f, side.y + 636f, side.width - 120f, bar);
            _sheet.Box(way, Colors.Row, Colors.Line);
            _sheet.Fill(new Rect(way.x, way.y, way.width * line.Progress / line.Achievement.Goal, bar), line.IsDone ? Colors.Orange : Colors.Blue);
        }

        var ofGroup = page.Lines.Where(each => each.Achievement.Group == group).ToList();
        _sheet.Text(new Rect(side.x + 24f, side.yMax - 60f, side.width - 48f, 40f), $"{group}: {ofGroup.Count(each => each.IsDone)} of {ofGroup.Count}", Typeface.Body, 26, Colors.Dim, TextAnchor.MiddleCenter);
    }

    /// <summary>Gold for what the player has, and only its shape for the others, so it does not take colour to tell.</summary>
    private void DrawStar(Rect place, bool isDone)
    {
        if (isDone && GameLook.Get(Icon.StarFull) != null) _sheet.Icon(place.x, place.y, place.width, Icon.StarFull);
        else if (isDone) _sheet.Star(place, new Color(0.75f, 0.45f, 0.05f), Colors.Orange);
        else _sheet.Star(place, PageParts.Faded(Colors.Faint, 0.35f), PageParts.Faded(Colors.Faint, 0.25f));
    }
}
