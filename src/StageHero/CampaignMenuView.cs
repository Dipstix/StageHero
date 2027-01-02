using StageHero.Careers;
using StageHero.Look;
using StageHero.Play;
using UnityEngine;

namespace StageHero;

/// <summary>Draws the first page: a card for each campaign, with its stages and how far the player is, and the setlists, the shop, the achievements and the options below them.</summary>
internal sealed class CampaignMenuView
{
    private const float Top = 144f;
    private const float Gap = 32f;
    private const float StripHeight = 100f;
    private const float CardBottom = PageParts.Bottom - StripHeight - 20f;

    private readonly Sheet _sheet = new("campaigns", 30000);
    private object? _drawn;

    public void Hide()
    {
        _sheet.Hide();
        _drawn = null;
    }

    /// <summary>Shows the page. Like the campaign page it is only worked out again if it changed, or once a second.</summary>
    /// <param name="onStage">Who plays in the selected campaign, or null if the player cannot pick that.</param>
    /// <param name="tipJar">What is in it, or null if the shop does not work.</param>
    /// <param name="achievements">How many the player has, or null if that does not work.</param>
    /// <param name="update">That there is a newer version, or null.</param>
    public void Show(CampaignMenu menu, IReadOnlyList<SongPicker> pickers, string? onStage, string? tipJar, string? achievements, string? update, Notice notice, bool greenWorks, double now)
    {
        var wanted = (menu.Selected, onStage, tipJar, achievements, update, notice.Read(), greenWorks, PageParts.Seen(now));
        if (wanted.Equals(_drawn)) return;
        _drawn = wanted;

        PageParts.Begin(_sheet);
        var left = (_sheet.Width - PageParts.ContentWidth) / 2f;
        PageParts.Heading(_sheet, left, "Stage Hero", "Choose a career, play a setlist, or spend your tips", Colors.Text, isComplete: false);
        var shown = Math.Min(pickers.Count, CampaignMenu.MostCards);
        var width = (PageParts.ContentWidth + Gap) / shown - Gap;
        for (var i = 0; i < shown; i++) DrawCard(pickers[menu.First + i].Career, new Rect(left + i * (width + Gap), Top, width, CardBottom - Top), menu.First + i == menu.Selected);
        if (shown < pickers.Count) DrawMore(menu, left, shown, pickers.Count);
        const float gap = 20f, quarter = (PageParts.ContentWidth - 3f * gap) / 4f;
        var strip = new Rect(left, PageParts.Bottom - StripHeight, quarter, StripHeight);
        DrawStrip(strip, menu.IsOnSetlists, "Setlists", "Random, or a list of yours");
        _sheet.Icon(strip.x + 30f, strip.y + 26f, 48f, Icon.Music, Colors.Orange);
        strip.x += quarter + gap;
        DrawStrip(strip, menu.IsOnShop, "Shop", tipJar ?? "Closed now");
        _sheet.Text(new Rect(strip.x + 24f, strip.y + 4f, 60f, strip.height), "$", Typeface.Title, 64, Colors.Orange, TextAnchor.MiddleCenter);
        strip.x += quarter + gap;
        DrawStrip(strip, menu.IsOnAchievements, "Achievements", achievements ?? "Off now");
        _sheet.Star(new Rect(strip.x + 28f, strip.y + 24f, 52f, 52f), new Color(0.75f, 0.45f, 0.05f), Colors.Orange);
        strip.x += quarter + gap;
        DrawStrip(strip, menu.IsOnOptions, "Options", menu.HasOwnSongs ? "Import songs, and more" : "Bosses, looks and more");
        for (var i = 0; i < 3; i++) // three sliders
        {
            var y = strip.y + 32f + i * 18f;
            _sheet.Fill(new Rect(strip.x + 32f, y, 44f, 4f), PageParts.Faded(Colors.Orange, 0.6f));
            _sheet.Fill(new Rect(strip.x + 40f + 22f * ((i + 1) % 2), y - 5f, 8f, 14f), Colors.Orange);
        }

        if (notice.Text != "") PageParts.Message(_sheet, left, notice.Text, Notice.Look(notice.Tone));
        else
        {
            var room = PageParts.ContentWidth - (update is null ? 0f : DrawUpdate(left + PageParts.ContentWidth, update) + Gap);
            if (onStage is not null) PageParts.Hint(_sheet, left, onStage, room);
        }

        var buttons = new List<(string, bool, Icon[])> { ("Navigate", true, new[] { Icon.StrumUp, Icon.StrumDown }), ("Select", greenWorks, new[] { Icon.Green }), ("Back", true, new[] { Icon.Red }) };
        if (onStage is not null) buttons.Add(("Character", true, new[] { Icon.Yellow }));
        if (update is not null) buttons.Add(("New version", true, new[] { Icon.Orange }));
        PageParts.Buttons(_sheet, left, buttons.ToArray());
        _sheet.End();
    }

    /// <summary>That there are more careers than cards: a short line for each, and an arrow on the side where the others are.</summary>
    private void DrawMore(CampaignMenu menu, float left, int shown, int count)
    {
        const float line = 44f, gap = 10f;
        var x = _sheet.Width / 2f - (count * (line + gap) - gap) / 2f;
        for (var i = 0; i < count; i++, x += line + gap)
        {
            var color = i == menu.Selected ? Colors.Orange : i >= menu.First && i < menu.First + shown ? Color.white : Colors.Faint;
            _sheet.Fill(new Rect(x, CardBottom + 8f, line, 4f), color);
        }

        if (left < 50f) return; // no room next to the cards
        if (menu.First > 0) Arrow(left - 30f, -1f);
        if (menu.First + shown < count) Arrow(left + PageParts.ContentWidth + 30f, 1f);

        void Arrow(float at, float way)
        {
            var tip = new Vector2(at + way * 9f, (Top + CardBottom) / 2f);
            _sheet.Line(tip, tip + new Vector2(-way * 18f, -26f), 6f, Colors.Orange);
            _sheet.Line(tip, tip + new Vector2(-way * 18f, 26f), 6f, Colors.Orange);
        }
    }

    /// <summary>A box on the line below the content, with the button that opens the page about it.</summary>
    /// <returns>How wide it is.</returns>
    private float DrawUpdate(float right, string text)
    {
        var (width, look) = (_sheet.Measure(text, Typeface.Body, 28).x + 84f, Notice.Look(Tone.Good));
        var box = new Rect(right - width, PageParts.Bottom + 10f, width, 54f);
        _sheet.Box(box, look.Fill, look.Edge);
        _sheet.Icon(box.x + 16f, box.y + 10f, 34f, Icon.Orange);
        _sheet.Text(new Rect(box.x + 62f, box.y, box.width - 66f, box.height), text, Typeface.Body, 28, Color.white);
        return width;
    }

    /// <summary>The first 100 of it are left free for an icon.</summary>
    private void DrawStrip(Rect strip, bool selected, string title, string about)
    {
        _sheet.Box(strip, Colors.Panel, selected ? new Color(0f, 0f, 0f, 0f) : Colors.Line);
        if (selected)
        {
            _sheet.Glow(strip, Colors.Selected);
            _sheet.Box(strip, new Color(0f, 0f, 0f, 0f), Color.white);
        }

        var fits = Math.Min(1f, (strip.width - 116f) / _sheet.Measure(title.ToUpperInvariant(), Typeface.Title, 54).x);
        _sheet.Text(new Rect(strip.x + 104f, strip.y + 6f, strip.width - 104f, 56f), title.ToUpperInvariant(), Typeface.Title, (int)(54 * fits), selected ? Color.white : Colors.Dim);
        _sheet.Text(new Rect(strip.x + 104f, strip.y + 56f, strip.width - 120f, 34f), about, Typeface.Body, 24, selected ? Colors.Text : Colors.Dim);
    }

    private void DrawCard(Career career, Rect card, bool selected)
    {
        const float firstRow = 170f;
        var rowPitch = Math.Min(46f, (card.height - firstRow - 104f) / Math.Min(career.Stages.Count, CampaignMenu.MostRows));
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
        var name = career.Campaign.Name.ToUpperInvariant();
        var fits = Math.Min(1f, inner / _sheet.Measure(name, Typeface.Title, (int)(78 * small)).x);
        _sheet.Text(new Rect(card.x + margin, card.y + 18f, inner, 84f), name, Typeface.Title, (int)(78 * small * fits), selected ? Color.white : Colors.Dim);
        _sheet.Text(new Rect(card.x + margin, card.y + 98f, inner, isNarrow ? 72f : 44f), career.Campaign.About, Typeface.Body, isNarrow ? 23 : 26, selected ? Colors.Text : Colors.Dim, isNarrow ? TextAnchor.UpperLeft : TextAnchor.MiddleLeft, wrap: isNarrow);

        var (titleSize, numberWidth) = isNarrow ? (30, 32f) : (38, 52f);
        var (first, shown) = CampaignMenu.StagesOn(career.Current.Number, career.Stages.Count);
        foreach (var stage in career.Stages.Skip(first).Take(shown))
        {
            var row = new Rect(card.x + margin, card.y + firstRow + (stage.Number - 1 - first) * rowPitch, inner, rowPitch);
            var open = career.IsOpen(stage);
            var cleared = career.IsCleared(stage);
            if (stage == career.Current && !cleared) _sheet.Fill(new Rect(row.x - 16f, row.y + 7f, 6f, row.height - 14f), Colors.Orange);
            _sheet.Text(new Rect(row.x, row.y + 2f, 60f, row.height), $"{stage.Number}", Typeface.Title, titleSize, open ? Colors.Blue : Colors.Faint);
            _sheet.Text(new Rect(row.x + numberWidth, row.y + 2f, inner - numberWidth - 44f, row.height), stage.Title.ToUpperInvariant(), Typeface.Title, titleSize, open ? Color.white : Colors.Dim);
            if (!open) _sheet.Icon(row.xMax - 32f, row.y + 8f, 30f, Icon.Lock, Colors.Dim);
            else if (cleared) _sheet.Icon(row.xMax - 32f, row.y + 8f, 30f, Icon.Tick);
            else if (!isNarrow) _sheet.Text(new Rect(row.xMax - 240f, row.y, 240f, row.height), $"{career.Passed(stage)} of {stage.Slots.Count}", Typeface.Body, 26, Colors.Text, TextAnchor.MiddleRight);
        }

        if (shown < career.Stages.Count)
            _sheet.Text(new Rect(card.x + margin + numberWidth, card.y + firstRow + shown * rowPitch + 2f, inner - numberWidth, rowPitch), $"{career.Stages.Count - shown} more", Typeface.Body, 24, Colors.Dim);

        // How much of the career is done.
        var passed = career.Stages.Sum(career.Passed);
        var total = career.Slots.Count();
        var isComplete = career.Stages.All(career.IsCleared);
        var middle = card.yMax - 54f;
        var bars = isNarrow ? 20 : 48;
        var lit = passed == 0 ? 0 : Math.Max(1, bars * passed / total);
        Signal.Draw(_sheet, new Rect(card.x + margin, middle - 32f, inner - (isNarrow ? 170f : 300f), 64f), bars, 14f,
            (i, place) => i >= lit ? new Color(1f, 1f, 1f, 0.03f) : isComplete ? Colors.Orange : Signal.ColorAt(place));

        _sheet.Text(new Rect(card.xMax - margin - 290f, middle - 40f, 290f, 46f), isComplete ? "COMPLETE" : $"{passed} / {total}", Typeface.Title, 46, passed > 0 ? Color.white : Colors.Dim, TextAnchor.MiddleRight);
        _sheet.Text(new Rect(card.xMax - margin - 290f, middle + 2f, 290f, 36f), $"{(isComplete || isNarrow ? "" : "songs passed ")}on {career.Level}", Typeface.Body, 24, Colors.Dim, TextAnchor.MiddleRight);
    }
}
