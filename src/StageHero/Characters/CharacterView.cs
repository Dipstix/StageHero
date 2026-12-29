using StageHero.Look;
using StageHero.Setlists;
using UnityEngine;

namespace StageHero.Characters;

/// <summary>Draws the page where the player picks who plays: everyone they have on the left, and what green would pick on the right.</summary>
internal sealed class CharacterView
{
    private const float ChoicesHeight = 222f;

    private readonly Sheet _sheet = new("characters", 30000);
    private object? _drawn;

    public void Hide()
    {
        _sheet.Hide();
        _drawn = null;
    }

    /// <summary>Shows the page. Like the campaign page it is only worked out again if it changed, or once a second.</summary>
    public void Show(CharacterPage page, bool venuesAreOff, Notice notice, bool greenWorks, double now)
    {
        var wanted = (page, page.Selected, page.Pick, venuesAreOff, notice.Read(), greenWorks, (Screen.width, Screen.height, (long)now));
        if (wanted.Equals(_drawn)) return;
        _drawn = wanted;

        _sheet.Begin();
        var left = (_sheet.Width - PageParts.ContentWidth) / 2f;
        PageParts.Background(_sheet);
        PageParts.Heading(_sheet, left, "Who is on stage?", page.Campaign.Name, Colors.Text, isComplete: false);
        var first = SetlistView.FirstRow(page.Selected, page.Count, SetlistView.Rows);
        for (var i = 0; i < Math.Min(SetlistView.Rows, page.Count); i++) DrawRow(page, first + i, new Rect(left, SetlistView.Top + i * SetlistView.RowPitch, SetlistView.ListWidth, SetlistView.RowHeight));
        SetlistView.DrawScrollBar(_sheet, left, first, SetlistView.Rows, page.Count);

        var side = new Rect(left + PageParts.ContentWidth - SetlistView.SideWidth, SetlistView.Top, SetlistView.SideWidth, PageParts.Bottom - SetlistView.Top - ChoicesHeight - 8f);
        DrawPerson(page, side);
        DrawChoices(page, new Rect(side.x, side.yMax + 8f, side.width, ChoicesHeight));
        if (notice.Text != "") PageParts.Message(_sheet, left, notice.Text, Notice.Look(notice.Tone));
        else PageParts.Hint(_sheet, left, CharacterTexts.Hint(page, venuesAreOff));

        var buttons = new List<(string, bool, Icon[])>
        {
            ("Navigate", true, new[] { Icon.StrumUp, Icon.StrumDown }), ("Choose", greenWorks, new[] { Icon.Green }), (page.IsOnTheWay ? "Skip" : "Back", true, new[] { Icon.Red }),
            ("Guitar", page.Person is not null && page.GuitarCount > 1, new[] { Icon.Yellow }), ("Look", page.Person is { Looks.Count: > 1 }, new[] { Icon.Blue }),
        };
        if (page.Count > SetlistView.Rows) buttons.Add(("Hold + strum: next letter", true, new[] { Icon.Orange }));
        PageParts.Buttons(_sheet, left, buttons.ToArray());
        _sheet.End();
    }

    private void DrawRow(CharacterPage page, int index, Rect row)
    {
        var selected = index == page.Selected;
        SetlistView.DrawRow(_sheet, row, selected);

        // Whoever plays now has a tick. The others show the letter that a jump goes to, where a new one begins.
        if (index == page.Current) _sheet.Icon(row.x + 29f, row.y + 23f, 36f, Icon.Tick);
        else if (index == 0) _sheet.Icon(row.x + 27f, row.y + 21f, 40f, Icon.Music, Colors.Orange);
        else if (page.GroupOf(index - 1) != page.GroupOf(index)) _sheet.Text(new Rect(row.x + 4f, row.y + 2f, 86f, row.height), page.GroupOf(index), Typeface.Title, 38, Colors.Dim, TextAnchor.MiddleCenter);

        var person = page.PersonAt(index);
        _sheet.Text(new Rect(row.x + 104f, row.y + 6f, 700f, 42f), person?.Name ?? CharacterTexts.AsInStageTour, Typeface.Body, 32, Color.white);
        _sheet.Text(new Rect(row.x + 104f, row.y + 43f, 700f, 34f), page.LookAt(index)?.Name ?? page.UsualCharacter, Typeface.Body, 25, person is null ? selected ? Colors.Text : Colors.Dim : Colors.Blue);
        if (person is { Looks.Count: > 1 }) _sheet.Text(new Rect(row.xMax - 172f, row.y, 150f, row.height), $"{person.Looks.Count} looks", Typeface.Body, 25, selected ? Colors.Text : Colors.Dim, TextAnchor.MiddleRight);
    }

    private void DrawPerson(CharacterPage page, Rect box)
    {
        const float followsHeight = 104f;
        _sheet.Box(box, Colors.Panel, Colors.Line);
        _sheet.Fill(new Rect(box.x + 24f, box.y + 20f, 8f, 76f), Colors.Blue);
        _sheet.Text(new Rect(box.x + 48f, box.y + 14f, box.width - 72f, 36f), page.Selected == page.Current && !page.IsOnTheWay ? "ON STAGE NOW" : "YOUR CHARACTER", Typeface.Title, 30, Colors.Dim);
        _sheet.Text(new Rect(box.x + 48f, box.y + 44f, box.width - 72f, 58f), (page.Person?.Name ?? CharacterTexts.AsInStageTour).ToUpperInvariant(), Typeface.Title, 56, Color.white);
        _sheet.Text(new Rect(box.x + 24f, box.y + 120f, box.width - 48f, box.height - 136f - followsHeight), CharacterTexts.About(page), Typeface.Body, 28, Colors.Text, TextAnchor.UpperLeft, wrap: true);
        _sheet.Fill(new Rect(box.x + 24f, box.yMax - followsHeight, box.width - 48f, 2f), Colors.Line);
        _sheet.Text(new Rect(box.x + 24f, box.yMax - followsHeight + 14f, box.width - 48f, followsHeight - 16f), CharacterTexts.Follows(page), Typeface.Body, 28, Colors.Blue, TextAnchor.UpperLeft, wrap: true);
    }

    /// <summary>The look and the guitar, each next to the button that changes it.</summary>
    private void DrawChoices(CharacterPage page, Rect box)
    {
        _sheet.Box(box, Colors.Panel, Colors.Line);
        var (look, guitar) = page.Names;
        const string usual = "From Stage Tour";
        DrawChoice(Icon.Blue, "LOOK", look, page.Person is { } person ? $"{page.LookNumber} of {person.Looks.Count}" : usual, box.y + 6f, 44f);
        _sheet.Fill(new Rect(box.x + 24f, box.y + 92f, box.width - 48f, 2f), Colors.Line);
        DrawChoice(Icon.Yellow, "GUITAR", guitar, page.Person is null ? usual : page.Guitar is null ? "Your usual one" : $"{page.GuitarNumber} of {page.GuitarCount}", box.y + 100f, 78f);

        // The names of some guitars are long, so there is room for two lines.
        void DrawChoice(Icon button, string label, string name, string note, float y, float height)
        {
            _sheet.Icon(box.x + 20f, y + 11f, 52f, button, page.Person is null ? new Color(1f, 1f, 1f, 0.3f) : Color.white);
            _sheet.Text(new Rect(box.x + 88f, y, 200f, 38f), label, Typeface.Title, 32, Colors.Dim);
            _sheet.Text(new Rect(box.xMax - 324f, y, 300f, 38f), note, Typeface.Body, 26, Colors.Dim, TextAnchor.MiddleRight);
            _sheet.Text(new Rect(box.x + 88f, y + 36f, box.width - 112f, height), name, Typeface.Body, 28, Color.white, TextAnchor.UpperLeft, wrap: true);
        }
    }
}
