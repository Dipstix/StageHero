using StageHero.Look;
using UnityEngine;

namespace StageHero.Options;

/// <summary>Draws the options: the tabs, the ones of this tab with what they are set to on the left, and more about the selected one on the right.</summary>
internal sealed class OptionsView
{
    private const float TabHeight = 58f;
    private const float ListTop = PageParts.ListTop + TabHeight + 14f;
    private const int Rows = PageParts.ListRows - 1;
    private const float PictureHeight = 340f;

    private readonly Sheet _sheet = new("options", 30000);
    private object? _drawn;

    public void Hide()
    {
        _sheet.Hide();
        _drawn = null;
    }

    /// <summary>Shows the page. Like the other pages it is only worked out again if it changed, or once a second.</summary>
    /// <param name="picture">What the selected option does, or null. It is always the same one, and only what is on it changes.</param>
    public void Show(OptionsPage page, Texture? picture, Notice notice, bool greenWorks, double now)
    {
        var wanted = (page.Selected, page.Changes, picture != null, notice.Read(), greenWorks, PageParts.Seen(now));
        if (wanted.Equals(_drawn)) return;
        _drawn = wanted;

        PageParts.Begin(_sheet);
        var left = (_sheet.Width - PageParts.ContentWidth) / 2f;
        PageParts.Heading(_sheet, left, "Options", "Play it your way", Colors.Text, isComplete: false);
        DrawTabs(page, left);
        var rows = page.OnTab.ToList(); // never more than there is room for
        for (var i = 0; i < Math.Min(Rows, rows.Count); i++) DrawRow(rows[i], rows[i] == page.Option, new Rect(left, ListTop + i * PageParts.RowPitch, PageParts.ListWidth, PageParts.RowHeight));

        var option = page.Option;
        var side = new Rect(left + PageParts.ContentWidth - PageParts.SideWidth, ListTop, PageParts.SideWidth, PageParts.Bottom - ListTop);
        PageParts.Side(_sheet, side, option.Section, option.Title);
        _sheet.Text(new Rect(side.x + 24f, side.y + 120f, side.width - 48f, side.height - 260f), option.More, Typeface.Body, 28, Colors.Text, TextAnchor.UpperLeft, wrap: true);
        if (picture != null)
        {
            var wide = PictureHeight * picture.width / picture.height;
            var window = new Rect(side.center.x - wide / 2f, side.yMax - 138f - PictureHeight, wide, PictureHeight);
            _sheet.Picture(window, picture, Color.white);
            _sheet.Box(window, Color.clear, Colors.Line);
        }

        var state = option.Overruled?.Invoke() ?? (option.IsWaiting ? "Restart the game for this" : option.NeedsRestart ? "Changes count after a restart" : null);
        if (state is not null) _sheet.Text(new Rect(side.x + 24f, side.yMax - 122f, side.width - 48f, 36f), state, Typeface.Body, 26, Colors.Orange);
        _sheet.Text(new Rect(side.x + 24f, side.yMax - 84f, side.width - 48f, 66f), option.Step is null ? "" : option.Shown.ToUpperInvariant(), Typeface.Title, 60, option.IsOff ? Colors.Dim : Color.white);

        if (notice.Text != "") PageParts.Message(_sheet, left, notice.Text, Notice.Look(notice.Tone));
        else PageParts.Hint(_sheet, left, page.Hint);
        var buttons = new List<(string, bool, Icon[])> { ("Navigate", true, new[] { Icon.StrumUp, Icon.StrumDown }), (option.Step is null ? "Open" : option.IsSwitch ? option.IsOff ? "Turn on" : "Turn off" : "Next", greenWorks && option.Overruled?.Invoke() is null, new[] { Icon.Green }) };
        if (!option.IsSwitch && option.Step is not null) buttons.Add(("Previous", true, new[] { Icon.Yellow }));
        buttons.Add(("Back", true, new[] { Icon.Red }));
        buttons.Add(("Hold + strum: next tab", true, new[] { Icon.Orange }));
        PageParts.Buttons(_sheet, left, buttons.ToArray());
        _sheet.End();
    }

    /// <summary>Over the whole width. A tab with something that is switched off is not marked, because the lines say so.</summary>
    private void DrawTabs(OptionsPage page, float left)
    {
        const float gap = 10f;
        var pitch = (PageParts.ContentWidth + gap) / page.Tabs.Count;
        for (var i = 0; i < page.Tabs.Count; i++)
        {
            var isChosen = page.Tabs[i] == page.Tab;
            var tab = new Rect(left + i * pitch, PageParts.ListTop, pitch - gap, TabHeight);
            _sheet.Box(tab, isChosen ? Colors.Selected : Colors.Row, isChosen ? Color.white : Colors.Line);
            _sheet.Text(new Rect(tab.x, tab.y + 2f, tab.width, tab.height), page.Tabs[i].ToUpperInvariant(), Typeface.Title, 36, isChosen ? Color.white : Colors.Dim, TextAnchor.MiddleCenter);
        }
    }

    private void DrawRow(Option option, bool selected, Rect row)
    {
        PageParts.Row(_sheet, row, selected);
        var isOverruled = option.Overruled?.Invoke() is not null;
        var isLit = !option.IsOff;
        _sheet.Fill(new Rect(row.x + 16f, row.y + 16f, 6f, row.height - 32f), isLit ? Colors.Orange : Colors.Line);
        _sheet.Text(new Rect(row.x + 42f, row.y + 6f, 690f, 42f), option.Title, Typeface.Body, 32, isOverruled ? Colors.Dim : Color.white);
        _sheet.Text(new Rect(row.x + 42f, row.y + 43f, 690f, 34f), option.About, Typeface.Body, 25, selected ? Colors.Text : Colors.Dim);

        if (option.IsWaiting) _sheet.Text(new Rect(row.xMax - 324f, row.y, 150f, row.height), "restart", Typeface.Body, 24, Colors.Orange, TextAnchor.MiddleRight);
        var chip = new Rect(row.xMax - 158f, row.y + 16f, 134f, row.height - 32f);
        _sheet.Box(chip, isLit ? Colors.Selected : Colors.Row, isLit ? Color.white : Colors.Line);
        _sheet.Text(chip, option.Shown, Typeface.Body, 28, isLit ? Color.white : Colors.Dim, TextAnchor.MiddleCenter);
    }
}
