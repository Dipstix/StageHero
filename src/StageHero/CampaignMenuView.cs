using StageHero.Careers;
using StageHero.Look;
using StageHero.Play;
using UnityEngine;

namespace StageHero;

/// <summary>Draws the choice between campaigns: a card for each, with its stages and how far the player is.</summary>
internal sealed class CampaignMenuView
{
    private const float Top = 144f;
    private const float Gap = 32f;

    private readonly Sheet _sheet = new("campaigns", 30000);
    private object? _drawn;

    public void Hide()
    {
        _sheet.Hide();
        _drawn = null;
    }

    /// <summary>Shows the page. Like the campaign page it is only worked out again if it changed, or once a second.</summary>
    public void Show(CampaignMenu menu, IReadOnlyList<SongPicker> pickers, Notice notice, bool greenWorks, double now)
    {
        var wanted = (menu.Selected, notice.Read(), greenWorks, Screen.width, Screen.height, (long)now);
        if (wanted.Equals(_drawn)) return;
        _drawn = wanted;

        _sheet.Begin();
        var left = (_sheet.Width - PageParts.ContentWidth) / 2f;
        PageParts.Background(_sheet);
        PageParts.Heading(_sheet, left, "Stage Hero", "Choose your career", Colors.Text, isComplete: false);
        var width = (PageParts.ContentWidth + Gap) / pickers.Count - Gap;
        for (var i = 0; i < pickers.Count; i++) DrawCard(pickers[i].Career, new Rect(left + i * (width + Gap), Top, width, PageParts.Bottom - Top), i == menu.Selected);
        if (notice.Text != "") PageParts.Message(_sheet, left, notice.Text, Notice.Look(notice.Tone));
        PageParts.Buttons(_sheet, left, ("Navigate", true, new[] { Icon.StrumUp, Icon.StrumDown }), ("Select", greenWorks, new[] { Icon.Green }), ("Back", true, new[] { Icon.Red }));
        _sheet.End();
    }

    private void DrawCard(Career career, Rect card, bool selected)
    {
        const float rowPitch = 54f, firstRow = 176f;
        var isNarrow = card.width < 600f; // with more than two careers
        var margin = isNarrow ? 22f : 36f;
        var small = isNarrow ? 0.72f : 1f;
        _sheet.Box(card, Colors.Panel, selected ? new Color(0f, 0f, 0f, 0f) : Colors.Line);
        if (selected)
        {
            _sheet.Glow(new Rect(card.x, card.y, card.width, 156f), Colors.Selected);
            _sheet.Box(card, new Color(0f, 0f, 0f, 0f), Color.white);
        }

        var inner = card.width - 2f * margin;
        _sheet.Text(new Rect(card.x + margin, card.y + 18f, inner, 84f), career.Campaign.Name.ToUpperInvariant(), Typeface.Title, (int)(78 * small), selected ? Color.white : Colors.Dim);
        _sheet.Text(new Rect(card.x + margin, card.y + 98f, inner, isNarrow ? 72f : 44f), career.Campaign.About, Typeface.Body, isNarrow ? 23 : 26, selected ? Colors.Text : Colors.Dim, isNarrow ? TextAnchor.UpperLeft : TextAnchor.MiddleLeft, wrap: isNarrow);

        var (titleSize, numberWidth) = isNarrow ? (30, 32f) : (38, 52f);
        foreach (var stage in career.Stages)
        {
            var row = new Rect(card.x + margin, card.y + firstRow + (stage.Number - 1) * rowPitch, inner, rowPitch);
            var open = career.IsOpen(stage);
            var cleared = career.IsCleared(stage);
            if (stage == career.Current && !cleared) _sheet.Fill(new Rect(row.x - 16f, row.y + 9f, 6f, row.height - 18f), Colors.Orange);
            _sheet.Text(new Rect(row.x, row.y + 2f, 60f, row.height), $"{stage.Number}", Typeface.Title, titleSize, open ? Colors.Blue : Colors.Faint);
            _sheet.Text(new Rect(row.x + numberWidth, row.y + 2f, inner - numberWidth - 44f, row.height), stage.Title.ToUpperInvariant(), Typeface.Title, titleSize, open ? Color.white : Colors.Dim);
            if (!open) _sheet.Icon(row.xMax - 32f, row.y + 12f, 30f, Icon.Lock, Colors.Dim);
            else if (cleared) _sheet.Icon(row.xMax - 32f, row.y + 12f, 30f, Icon.Tick);
            else if (!isNarrow) _sheet.Text(new Rect(row.xMax - 240f, row.y, 240f, row.height), $"{career.Passed(stage)} of {stage.Slots.Count}", Typeface.Body, 26, Colors.Text, TextAnchor.MiddleRight);
        }

        // How much of the career is done.
        var passed = career.Stages.Sum(career.Passed);
        var total = career.Slots.Count();
        var isComplete = career.Stages.All(career.IsCleared);
        var middle = card.yMax - 68f;
        var bars = isNarrow ? 20 : 48;
        var lit = passed == 0 ? 0 : Math.Max(1, bars * passed / total);
        Signal.Draw(_sheet, new Rect(card.x + margin, middle - 32f, inner - (isNarrow ? 170f : 300f), 64f), bars, 14f,
            (i, place) => i >= lit ? new Color(1f, 1f, 1f, 0.03f) : isComplete ? Colors.Orange : Signal.ColorAt(place));

        _sheet.Text(new Rect(card.xMax - margin - 290f, middle - 40f, 290f, 46f), isComplete ? "COMPLETE" : $"{passed} / {total}", Typeface.Title, 46, passed > 0 ? Color.white : Colors.Dim, TextAnchor.MiddleRight);
        _sheet.Text(new Rect(card.xMax - margin - 290f, middle + 2f, 290f, 36f), $"{(isComplete || isNarrow ? "" : "songs passed ")}on {career.Level}", Typeface.Body, 24, Colors.Dim, TextAnchor.MiddleRight);
    }
}
