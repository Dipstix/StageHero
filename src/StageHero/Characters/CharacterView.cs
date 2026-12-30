using StageHero.Look;
using UnityEngine;

namespace StageHero.Characters;

/// <summary>Draws the page where the player picks who plays: everyone they have on the left, the selected one in a window in the middle, and what green would pick on the right.</summary>
internal sealed class CharacterView
{
    private const float ChoicesHeight = 222f;

    /// <summary>The list makes room for the window. Without the window it is as wide as on the other pages.</summary>
    private const float WindowWidth = PreviewStage.Width + 4f, ListWidth = PageParts.ContentWidth - PageParts.SideWidth - WindowWidth - 64f;

    private readonly Sheet _sheet = new("characters", 30000);
    private object? _drawn;

    public void Hide()
    {
        _sheet.Hide();
        _drawn = null;
    }

    /// <summary>Shows the page. Like the campaign page it is only worked out again if it changed, or once a second.</summary>
    /// <param name="hint">The line below the page while there is no message.</param>
    /// <param name="fromShop">The name of the guitar that the player has from the shop, or null.</param>
    public void Show(CharacterPage page, string hint, string? fromShop, PreviewState preview, PreviewStage stage, Notice notice, bool greenWorks, double now)
    {
        var wanted = (page, page.Selected, page.Pick, (hint, fromShop), preview, notice.Read(), greenWorks, (Screen.width, Screen.height, (long)now));
        if (wanted.Equals(_drawn)) return;
        _drawn = wanted;

        _sheet.Begin();
        var left = (_sheet.Width - PageParts.ContentWidth) / 2f;
        PageParts.Background(_sheet);
        PageParts.Heading(_sheet, left, "Pick your character", page.Campaign.Name, Colors.Text, isComplete: false);
        var listWidth = preview == PreviewState.Off ? PageParts.ListWidth : ListWidth;
        var first = PageParts.FirstRow(page.Selected, page.Count, PageParts.ListRows);
        for (var i = 0; i < Math.Min(PageParts.ListRows, page.Count); i++) DrawRow(page, first + i, new Rect(left, PageParts.ListTop + i * PageParts.RowPitch, listWidth, PageParts.RowHeight));
        PageParts.ScrollBar(_sheet, left, first, PageParts.ListRows, page.Count, listWidth);
        if (preview != PreviewState.Off) DrawWindow(page, preview, stage, new Rect(left + ListWidth + 40f, PageParts.ListTop, WindowWidth, PageParts.Bottom - PageParts.ListTop));

        var side = new Rect(left + PageParts.ContentWidth - PageParts.SideWidth, PageParts.ListTop, PageParts.SideWidth, PageParts.Bottom - PageParts.ListTop - ChoicesHeight - 8f);
        DrawPerson(page, side);
        DrawChoices(page, fromShop, new Rect(side.x, side.yMax + 8f, side.width, ChoicesHeight));
        if (notice.Text != "") PageParts.Message(_sheet, left, notice.Text, Notice.Look(notice.Tone));
        else PageParts.Hint(_sheet, left, hint);

        var buttons = new List<(string, bool, Icon[])>
        {
            ("Navigate", true, new[] { Icon.StrumUp, Icon.StrumDown }), ("Choose", greenWorks && !page.IsLocked, new[] { Icon.Green }), ("Back", true, new[] { Icon.Red }),
            ("Guitar", page.CanChangeGuitar, new[] { Icon.Yellow }), ("Outfit", page.CanChangeOutfit, new[] { Icon.Blue }),
        };
        if (page.Count > PageParts.ListRows) buttons.Add(("Hold + strum: next letter", true, new[] { Icon.Orange }));
        PageParts.Buttons(_sheet, left, buttons.ToArray());
        _sheet.End();
    }

    private void DrawRow(CharacterPage page, int index, Rect row)
    {
        var selected = index == page.Selected;
        PageParts.Row(_sheet, row, selected);

        var person = page.PersonAt(index);
        var boss = page.BossAt(index);

        // Whoever plays now has a tick, and a locked boss a padlock. The others show the letter that a jump goes to, where a new one begins.
        if (page.IsOnStage(index)) _sheet.Icon(row.x + 29f, row.y + 23f, 36f, Icon.Tick);
        else if (index == 0) _sheet.Icon(row.x + 27f, row.y + 21f, 40f, Icon.Music, Colors.Orange);
        else if (boss is { IsBeaten: false }) _sheet.Icon(row.x + 31f, row.y + 25f, 32f, Icon.Lock, Colors.Dim);
        else if (boss is not null || page.GroupOf(index - 1) != page.GroupOf(index)) _sheet.Text(new Rect(row.x + 4f, row.y + 2f, 86f, row.height), page.GroupOf(index), Typeface.Title, boss is null ? 38 : 32, boss is null ? Colors.Dim : Colors.Orange, TextAnchor.MiddleCenter);

        var hasMore = person is { Outfits.Count: > 1 };
        const float indent = 94f;
        var width = row.width - indent - 14f;
        var name = boss?.Name ?? person?.Name ?? CharacterTexts.AsInStageTour;
        _sheet.Text(new Rect(row.x + indent, row.y + 6f, width, 42f), name, Typeface.Body, _sheet.Measure(name, Typeface.Body, 32).x > width ? 27 : 32, boss is { IsBeaten: false } && !selected ? Colors.Dim : Color.white);
        _sheet.Text(new Rect(row.x + indent, row.y + 43f, hasMore ? width - 124f : width, 34f), boss is not null ? boss.IsBeaten ? $"Boss of {boss.Career}" : CharacterTexts.LockedBoss : page.OutfitAt(index)?.Name ?? page.UsualCharacter, Typeface.Body, 25, person is null && boss is not { IsBeaten: true } ? selected ? Colors.Text : Colors.Dim : Colors.Blue);
        if (hasMore) _sheet.Text(new Rect(row.xMax - 164f, row.y + 43f, 150f, 34f), $"{person!.Outfits.Count} outfits", Typeface.Body, 25, selected ? Colors.Text : Colors.Dim, TextAnchor.MiddleRight);
    }

    /// <summary>The picture moves by itself, so the page does not have to be drawn again for it.</summary>
    private void DrawWindow(CharacterPage page, PreviewState preview, PreviewStage stage, Rect box)
    {
        _sheet.Box(box, Colors.Panel, Colors.Line);
        if (preview == PreviewState.Shown)
        {
            _sheet.Picture(new Rect(box.x + 2f, box.y + 2f, PreviewStage.Width, PreviewStage.Height), stage.Picture, Color.white);
            return;
        }

        if (page.IsLocked)
        {
            _sheet.Icon(box.center.x - 48f, box.center.y - 48f, 96f, Icon.Lock, PageParts.Faded(Colors.Dim, 0.5f));
            return;
        }

        if (preview == PreviewState.Failed)
        {
            _sheet.Text(new Rect(box.x + 24f, box.center.y - 30f, box.width - 48f, 60f), CharacterTexts.NoPicture, Typeface.Body, 28, Colors.Dim, TextAnchor.MiddleCenter);
            return;
        }

        const int bars = 24;
        Signal.Draw(_sheet, new Rect(box.center.x - 120f, box.center.y - 40f, 240f, 80f), bars, 4f, (_, place) => PageParts.Faded(Signal.ColorAt(place), 0.25f));
    }

    private void DrawPerson(CharacterPage page, Rect box)
    {
        const float followsHeight = 104f;
        PageParts.Side(_sheet, box, page.IsLocked ? "Locked" : page.IsOnStageNow ? "On stage now" : "Press green to choose", page.Boss?.Name ?? page.Person?.Name ?? CharacterTexts.AsInStageTour);
        _sheet.Text(new Rect(box.x + 24f, box.y + 120f, box.width - 48f, box.height - 136f - followsHeight), CharacterTexts.About(page), Typeface.Body, 28, Colors.Text, TextAnchor.UpperLeft, wrap: true);
        _sheet.Fill(new Rect(box.x + 24f, box.yMax - followsHeight, box.width - 48f, 2f), Colors.Line);
        _sheet.Text(new Rect(box.x + 24f, box.yMax - followsHeight + 14f, box.width - 48f, followsHeight - 16f), CharacterTexts.Follows(page), Typeface.Body, 28, Colors.Blue, TextAnchor.UpperLeft, wrap: true);
    }

    /// <summary>The outfit and the guitar, each next to the button that changes it.</summary>
    private void DrawChoices(CharacterPage page, string? fromShop, Rect box)
    {
        _sheet.Box(box, Colors.Panel, Colors.Line);
        var outfit = page.Boss is null ? page.Names.Outfit : CharacterTexts.OwnOutfit;
        var (guitar, from, pick) = CharacterTexts.Guitar(page, fromShop);
        DrawChoice(Icon.Blue, page.CanChangeOutfit, "OUTFIT", outfit, page.Person is { } person ? $"{page.OutfitNumber} of {person.Outfits.Count}" : page.Boss is null ? CharacterTexts.AsUsual : CharacterTexts.OnlyThis, box.y + 6f, 44f);
        _sheet.Fill(new Rect(box.x + 24f, box.y + 92f, box.width - 48f, 2f), Colors.Line);
        DrawChoice(Icon.Yellow, page.CanChangeGuitar, "GUITAR", guitar, from, box.y + 100f, 78f);
        if (pick is not null) _sheet.Text(new Rect(box.x + 88f, box.y + 168f, box.width - 112f, 52f), pick, Typeface.Body, 22, Colors.Dim, TextAnchor.UpperLeft, wrap: true);

        // The names of some guitars are long, so there is room for two lines.
        void DrawChoice(Icon button, bool works, string label, string name, string note, float y, float height)
        {
            _sheet.Icon(box.x + 20f, y + 11f, 52f, button, works ? Color.white : new Color(1f, 1f, 1f, 0.3f));
            _sheet.Text(new Rect(box.x + 88f, y, 200f, 38f), label, Typeface.Title, 32, Colors.Dim);
            _sheet.Text(new Rect(box.xMax - 324f, y, 300f, 38f), note, Typeface.Body, 26, Colors.Dim, TextAnchor.MiddleRight);
            _sheet.Text(new Rect(box.x + 88f, y + 36f, box.width - 112f, height), name, Typeface.Body, 28, Color.white, TextAnchor.UpperLeft, wrap: true);
        }
    }
}
