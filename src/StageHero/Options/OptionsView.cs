using StageHero.Look;
using UnityEngine;

namespace StageHero.Options;

/// <summary>Draws the options: all of them with what they are set to on the left, and more about the selected one on the right.</summary>
internal sealed class OptionsView
{
    private readonly Sheet _sheet = new("options", 30000);
    private object? _drawn;

    public void Hide()
    {
        _sheet.Hide();
        _drawn = null;
    }

    /// <summary>Shows the page. Like the other pages it is only worked out again if it changed, or once a second.</summary>
    public void Show(OptionsPage page, Notice notice, bool greenWorks, double now)
    {
        var wanted = (page.Selected, page.Changes, notice.Read(), greenWorks, PageParts.Seen(now));
        if (wanted.Equals(_drawn)) return;
        _drawn = wanted;

        PageParts.Begin(_sheet);
        var left = (_sheet.Width - PageParts.ContentWidth) / 2f;
        PageParts.Heading(_sheet, left, "Options", "Play it your way", Colors.Text, isComplete: false);
        var first = PageParts.FirstRow(page.Selected, page.Options.Count, PageParts.ListRows);
        for (var i = 0; i < Math.Min(PageParts.ListRows, page.Options.Count); i++) DrawRow(page.Options[first + i], first + i == page.Selected, new Rect(left, PageParts.ListTop + i * PageParts.RowPitch, PageParts.ListWidth, PageParts.RowHeight));
        PageParts.ScrollBar(_sheet, left, first, PageParts.ListRows, page.Options.Count);

        var option = page.Option;
        var side = new Rect(left + PageParts.ContentWidth - PageParts.SideWidth, PageParts.ListTop, PageParts.SideWidth, PageParts.Bottom - PageParts.ListTop);
        PageParts.Side(_sheet, side, option.Section, option.Title);
        _sheet.Text(new Rect(side.x + 24f, side.y + 120f, side.width - 48f, side.height - 260f), option.More, Typeface.Body, 28, Colors.Text, TextAnchor.UpperLeft, wrap: true);
        var state = option.Overruled?.Invoke() ?? (option.IsWaiting ? "Restart the game for this" : option.NeedsRestart ? "Changes count after a restart" : null);
        if (state is not null) _sheet.Text(new Rect(side.x + 24f, side.yMax - 122f, side.width - 48f, 36f), state, Typeface.Body, 26, Colors.Orange);
        _sheet.Text(new Rect(side.x + 24f, side.yMax - 84f, side.width - 48f, 66f), option.Step is null ? "" : option.Value().ToUpperInvariant(), Typeface.Title, 60, option.IsOff ? Colors.Dim : Color.white);

        if (notice.Text != "") PageParts.Message(_sheet, left, notice.Text, Notice.Look(notice.Tone));
        else PageParts.Hint(_sheet, left, page.Hint);
        var buttons = new List<(string, bool, Icon[])> { ("Navigate", true, new[] { Icon.StrumUp, Icon.StrumDown }), (option.Step is null ? "Open" : option.IsSwitch ? option.IsOff ? "Turn on" : "Turn off" : "Next", greenWorks, new[] { Icon.Green }) };
        if (!option.IsSwitch && option.Step is not null) buttons.Add(("Previous", true, new[] { Icon.Yellow }));
        buttons.Add(("Back", true, new[] { Icon.Red }));
        PageParts.Buttons(_sheet, left, buttons.ToArray());
        _sheet.End();
    }

    private void DrawRow(Option option, bool selected, Rect row)
    {
        PageParts.Row(_sheet, row, selected);
        var isOverruled = option.Overruled?.Invoke() is not null;
        var isLit = !option.IsOff && !isOverruled;
        _sheet.Fill(new Rect(row.x + 16f, row.y + 16f, 6f, row.height - 32f), isLit ? Colors.Orange : Colors.Line);
        _sheet.Text(new Rect(row.x + 42f, row.y + 6f, 690f, 42f), option.Title, Typeface.Body, 32, isOverruled ? Colors.Dim : Color.white);
        _sheet.Text(new Rect(row.x + 42f, row.y + 43f, 690f, 34f), option.About, Typeface.Body, 25, selected ? Colors.Text : Colors.Dim);

        if (option.IsWaiting) _sheet.Text(new Rect(row.xMax - 324f, row.y, 150f, row.height), "restart", Typeface.Body, 24, Colors.Orange, TextAnchor.MiddleRight);
        var chip = new Rect(row.xMax - 158f, row.y + 16f, 134f, row.height - 32f);
        _sheet.Box(chip, isLit ? Colors.Selected : Colors.Row, isLit ? Color.white : Colors.Line);
        _sheet.Text(chip, isOverruled ? Option.Off : option.Value(), Typeface.Body, 28, isLit ? Color.white : Colors.Dim, TextAnchor.MiddleCenter);
    }
}
