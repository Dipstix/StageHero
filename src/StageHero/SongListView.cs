using System.Globalization;
using StageHero.Careers;
using StageHero.Look;
using StageHero.Play;
using UnityEngine;

namespace StageHero;

using StageHero.Songs; // in here because the game has a namespace called Song, which would win over ours

/// <summary>
/// Draws the campaign page, laid out like the game's own song library: all stages in a strip at the top, the songs on the
/// left with each stage's title above its songs, and on the right the stage, the selected song and how it will be played.
/// The title of the stage at the top of the list stays in view.
/// </summary>
internal sealed class SongListView
{
    private const float ContentWidth = PageParts.ContentWidth;
    private const float Top = 196f;
    private const float RowPitch = 82f;
    private const float RowHeight = 76f;
    private const int Rows = 9;
    private const float ListWidth = 1000f;
    private const float SideWidth = 688f;
    private const float Bottom = PageParts.Bottom; // of the last row

    // A request is on white paper. The frets have all the other colours.
    private static readonly Color Slip = new(0.95f, 0.95f, 0.97f), OnSlip = new(0.04f, 0.045f, 0.08f);

    private readonly Sheet _sheet = new("campaign", 30000);
    private object? _drawn;
    private float _left;

    public void Hide()
    {
        _sheet.Hide();
        _drawn = null;
    }

    /// <summary>Shows the page. Working it out again takes a while, so that is only done if it changed, or once a second for what the game had not loaded yet.</summary>
    /// <param name="tipJar">What is in it, or null if nobody knows.</param>
    /// <param name="onStage">Who plays in this campaign, or null if the player cannot pick that.</param>
    /// <param name="note">What the boss of the selected stage has sent, or null.</param>
    public void Show(SongPicker picker, bool venuesAreOff, Notice notice, bool greenWorks, bool isSaved, string? tipJar, string? onStage, BossNote? note, double now)
    {
        var wanted = (picker.Slot, picker.Career, picker.Venue, venuesAreOff, notice.Read(), greenWorks, isSaved, tipJar, onStage, note, PageParts.Seen(now));
        if (wanted.Equals(_drawn)) return;
        _drawn = wanted;
        Draw(picker, venuesAreOff, notice, greenWorks, isSaved, tipJar, onStage, note);
    }

    private void Draw(SongPicker picker, bool venuesAreOff, Notice notice, bool greenWorks, bool isSaved, string? tipJar, string? onStage, BossNote? note)
    {
        PageParts.Begin(_sheet);
        _left = (_sheet.Width - ContentWidth) / 2f;
        var career = picker.Career;

        DrawTop(picker, isSaved, tipJar);
        var request = tipJar is null || !isSaved ? null : career.Requests.Current; // or nobody would pay for it
        DrawStages(career, picker.Slot?.Stage ?? 1, request);
        DrawList(picker, request);
        if (picker.Slot is { } slot)
        {
            DrawStage(career, career.Stages[slot.Stage - 1], note);
            DrawSong(career, slot, request);
        }

        DrawChoices(picker, venuesAreOff, onStage);
        DrawMessage(career, picker.Slot, notice, picker.CanSkip, request);
        var buttons = new List<(string, bool, Icon[])>
        {
            ("Navigate", true, new[] { Icon.StrumUp, Icon.StrumDown }), ("Play", greenWorks && picker.Choice is not null, new[] { Icon.Green }), ("Back", true, new[] { Icon.Red }),
            ("Venue", true, new[] { Icon.Yellow }), ("Difficulty", true, new[] { Icon.Blue }), ($"Hold + strum: change {career.Campaign.Word}", true, new[] { Icon.Orange }),
        };
        if (career.Campaign.Scenes is not null && !picker.CanSkip) buttons.Add(("Story", career.IsOpen(career.Stages[(picker.Slot?.Stage ?? 1) - 1]), new[] { Icon.Orange, Icon.Yellow })); // there is no room for both
        if (picker.CanSkip) buttons.Insert(2, ("Skip", greenWorks, new[] { Icon.Orange, Icon.Green }));
        PageParts.Buttons(_sheet, _left, buttons.ToArray());
        _sheet.End();
    }

    private void DrawTop(SongPicker picker, bool isSaved, string? tipJar)
    {
        var career = picker.Career;
        var isComplete = career.Stages.All(career.IsCleared);
        var text = !isSaved ? "Your progress is not being saved! See BepInEx\\LogOutput.log."
            : $"{(isComplete ? "Career complete! " : "")}{picker.PassedOn(career.Level)} of {career.Slots.Count()} songs {(isComplete ? "" : "passed ")}on {career.Level}{(tipJar is null ? "" : $"  |  {tipJar}")}";
        PageParts.Heading(_sheet, _left, career.Campaign.Name, text, isSaved ? Colors.Text : Colors.Orange, isComplete);
    }

    /// <summary>The stage to play now stands out. Beaten ones have a tick and locked ones a padlock, so it does not take colour to tell. The one with the request has a note on a white slip.</summary>
    private void DrawStages(Career career, int selected, Request? request)
    {
        const float gap = 10f, height = 50f, y = 124f;
        var pitch = (ContentWidth + gap) / career.Stages.Count;
        var isNarrow = pitch < 150f; // with more than eleven stages there is only room for their numbers
        foreach (var stage in career.Stages)
        {
            var box = new Rect(_left + (stage.Number - 1) * pitch, y, pitch - gap, height);
            var open = career.IsOpen(stage);
            _sheet.Box(box, open ? Colors.Header : Colors.Row, stage.Number == selected ? Color.white : Colors.Line);
            if (stage == career.Current && !career.IsCleared(stage)) _sheet.Fill(new Rect(box.x + 8f, box.yMax - 7f, box.width - 16f, 4f), Colors.Orange);

            var isAsked = stage.Number == request?.Slot.Stage;
            var icon = isNarrow && isAsked ? null : !open ? Icon.Lock : career.IsCleared(stage) ? Icon.Tick : (Icon?)null;
            if (icon is { } mark) _sheet.Icon(box.x + (isNarrow ? 8f : 22f), box.y + 12f, 26f, mark, open ? Color.white : Colors.Dim);
            _sheet.Text(new Rect(box.x + (icon is not null ? isNarrow ? 14f : 24f : isNarrow && isAsked ? -14f : 0f), box.y + 2f, box.width, box.height), isNarrow ? $"{stage.Number}" : $"{career.Campaign.StageWord} {stage.Number}".ToUpperInvariant(), Typeface.Title, 32, open ? Color.white : Colors.Faint, TextAnchor.MiddleCenter);
            if (!isAsked) continue;
            _sheet.Fill(new Rect(box.xMax - 38f, box.y + 11f, 28f, 28f), Slip);
            _sheet.Icon(box.xMax - 35f, box.y + 14f, 22f, Icon.Music, OnSlip);
        }
    }

    private void DrawList(SongPicker picker, Request? request)
    {
        var last = Math.Max(0, picker.Lines.Count - Rows);
        var first = Math.Clamp(picker.Selected - Rows / 2, 0, last);
        for (var i = 0; i < Math.Min(Rows, picker.Lines.Count); i++)
        {
            var line = picker.Lines[first + i];
            var row = new Rect(_left, Top + i * RowPitch, ListWidth, RowHeight);
            if (i == 0 || line.Slot is null) DrawTitle(picker.Career, line.Stage, row, isTop: i == 0);
            else DrawRow(picker.Career, line.Slot, first + i == picker.Selected, row, isRequest: line.Slot == request?.Slot);
        }

        if (last == 0) return;
        const float height = Bottom - Top;
        var grip = height * Rows / picker.Lines.Count;
        _sheet.Fill(new Rect(_left + ListWidth + 14f, Top, 6f, height), Colors.Line);
        _sheet.Fill(new Rect(_left + ListWidth + 14f, Top + (height - grip) * first / last, 6f, grip), Colors.Dim);
    }

    /// <param name="isTop">It also heads the column with the ratings.</param>
    private void DrawTitle(Career career, Stage stage, Rect row, bool isTop)
    {
        var open = career.IsOpen(stage);
        _sheet.Box(row, open ? Colors.Header : new Color(0.07f, 0.075f, 0.10f, 0.95f), Colors.Line);
        var icon = !open ? Icon.Lock : career.IsCleared(stage) ? Icon.Tick : (Icon?)null;
        if (icon is { } mark) _sheet.Icon(row.x + 24f, row.y + 22f, 32f, mark, open ? Color.white : Colors.Dim);
        else _sheet.Fill(new Rect(row.x + 36f, row.y + 16f, 7f, row.height - 32f), Colors.Orange);
        const int titleSize = 46, statusSize = 26;
        var title = $"{career.Campaign.StageWord} {stage.Number}: {stage.Title}".ToUpperInvariant();
        _sheet.Text(new Rect(row.x + 78f, row.y + 2f, 600f, row.height), title, Typeface.Title, titleSize, open ? Color.white : Colors.Dim);
        if (isTop) _sheet.Text(new Rect(row.x + 878f, row.y + 2f, 100f, row.height), "INTENSITY", Typeface.Title, 26, Colors.Dim, TextAnchor.MiddleRight);

        // A long title leaves less room. The boss's name is on the right of the page too.
        var from = row.x + 78f + _sheet.Measure(title, Typeface.Title, titleSize).x + 28f;
        var room = row.xMax - 22f - (isTop ? 126f : 0f) - from;
        var status = CareerWords.Status(career, stage);
        if (_sheet.Measure(status, Typeface.Body, statusSize).x > room) status = CareerWords.Status(career, stage, brief: true);

        _sheet.Text(new Rect(from, row.y, room, row.height), status, Typeface.Body, statusSize, open ? Colors.Text : Colors.Dim, TextAnchor.MiddleRight);
    }

    private void DrawRow(Career career, Slot slot, bool selected, Rect row, bool isRequest)
    {
        var locked = career.WhyLocked(slot) is not null;
        var hidden = career.IsHidden(slot);
        _sheet.Box(row, Colors.Row, selected ? new Color(0f, 0f, 0f, 0f) : Colors.Line);
        if (selected)
        {
            _sheet.Glow(row, locked ? new Color(0.25f, 0.25f, 0.29f) : Colors.Selected);
            _sheet.Box(row, new Color(0f, 0f, 0f, 0f), Color.white);
        }

        // The selected row can always be read well, also if it is locked.
        var label = slot.Kind switch { SlotKind.Boss => "BOSS", SlotKind.Encore => "ENCORE", SlotKind.Secret => "SECRET", _ => $"{slot.Number}" };
        _sheet.Text(new Rect(row.x + 4f, row.y + 2f, 86f, row.height), label, Typeface.Title, label.Length > 4 ? 30 : 38,
            locked && !selected ? Colors.Faint : locked || slot.Kind == SlotKind.Song ? Colors.Dim : Colors.Orange, TextAnchor.MiddleCenter);

        var isFullCombo = !locked && career.IsFullCombo(slot.Song);
        var main = locked && !selected ? Colors.Dim : Colors.Text;
        if (hidden) _sheet.Text(new Rect(row.x + 104f, row.y, 600f, row.height), "???", Typeface.Body, 30, main);
        else
        {
            var room = (isRequest ? 498f : 610f) - (isFullCombo ? 62f : 0f);
            _sheet.Text(new Rect(row.x + 104f, row.y + 4f, room, 40f), slot.Song.Title, Typeface.Body, 30, main);
            _sheet.Text(new Rect(row.x + 104f, row.y + 39f, room, 34f), slot.Song.Artist, Typeface.Body, 25, !locked ? Colors.Blue : selected ? Colors.Text : Colors.Faint);
            _sheet.Text(new Rect(row.x + 900f, row.y, 78f, row.height), Rating(slot.Song, career.Level), Typeface.Body, 28, main, TextAnchor.MiddleRight);
        }

        if (isRequest)
        {
            var slip = new Rect(row.x + 616f, row.y + 21f, 104f, 34f);
            _sheet.Fill(slip, Slip);
            _sheet.Text(new Rect(slip.x, slip.y + 1f, slip.width, slip.height), RequestWords.Tag, Typeface.Title, 30, OnSlip, TextAnchor.MiddleCenter);
        }

        if (isFullCombo) PageParts.FullCombo(_sheet, new Rect(row.x + (isRequest ? 556f : 668f), row.y + 21f, 52f, 34f), "FC");

        if (locked) _sheet.Icon(row.x + 826f, row.y + 22f, 32f, Icon.Lock, Colors.Dim);
        else if (career.IsSkipped(slot)) _sheet.Text(new Rect(row.x + 736f, row.y, 168f, row.height), "Skipped", Typeface.Body, 26, Colors.Dim, TextAnchor.MiddleCenter);
        else if (career.Stars(slot.Song) is { } stars) DrawStars(row.x + 736f, row.y + 22f, 32f, stars, isFullCombo);
    }

    private static string Rating(Song song, Level level) => song.Rating(level)!.Value.ToString("0.0", CultureInfo.InvariantCulture);

    /// <summary>A song can be passed without any stars, and then has a tick.</summary>
    private void DrawStars(float x, float y, float size, int stars, bool isFullCombo)
    {
        if (stars == 0) _sheet.Icon(x + 2f * (size + 2f), y, size, Icon.Tick);
        else for (var i = 0; i < 5; i++) _sheet.Icon(x + i * (size + 2f), y, size, StarAt(i, stars, isFullCombo));
    }

    /// <summary>Gold is only for a full combo. All five stars without one are blue.</summary>
    private static Icon StarAt(int place, int stars, bool isFullCombo) => place >= stars ? Icon.StarMissing : isFullCombo ? Icon.StarFull : Icon.Star;

    private Rect SidePanel(float y, float height)
    {
        var box = new Rect(_left + ContentWidth - SideWidth, y, SideWidth, height);
        _sheet.Box(box, Colors.Panel, Colors.Line);
        return box;
    }

    /// <summary>Who or what waits at the end of this stage. The signal towards them gets one bar stronger with each song passed.</summary>
    /// <param name="note">What the boss has sent. It takes the place of the lines about them for a while.</param>
    private void DrawStage(Career career, Stage stage, BossNote? note)
    {
        var box = SidePanel(Top, 306f);
        if (note is not null) _sheet.Box(box, Color.clear, Colors.Orange);
        var cleared = career.IsCleared(stage);
        var (label, name, kind, rule) = CareerWords.Ending(career, stage);
        _sheet.Fill(new Rect(box.x + 24f, box.y + 20f, 8f, 76f), note is null ? Colors.Blue : Colors.Orange);
        _sheet.Text(new Rect(box.x + 48f, box.y + 14f, 400f, 36f), (note?.From ?? label).ToUpperInvariant(), Typeface.Title, 30, note is null ? Colors.Dim : Colors.Orange);
        _sheet.Text(new Rect(box.x + 48f, box.y + 44f, box.width - 72f, 58f), name.ToUpperInvariant(), Typeface.Title, 56, Color.white);
        if (note is not null) _sheet.Text(new Rect(box.x + 24f, box.y + 114f, box.width - 48f, 104f), BossLines.Quote(note.Text), Typeface.Body, 34, Color.white, TextAnchor.UpperLeft, wrap: true);
        else
        {
            _sheet.Text(new Rect(box.x + 24f, box.y + 102f, box.width - 48f, 40f), CareerWords.About(career, stage), Typeface.Body, 26, Colors.Text);
            _sheet.Text(new Rect(box.x + 24f, box.y + 149f, box.width - 48f, 36f), kind.ToUpperInvariant(), Typeface.Title, 30, cleared ? Colors.Dim : Colors.Orange);
            DrawRule(rule, new Rect(box.x + 24f, box.y + 181f, box.width - 48f, 40f), cleared ? Colors.Dim : Color.white);
        }

        if (cleared)
        {
            _sheet.Icon(box.x + 28f, box.y + 244f, 34f, Icon.Tick);
            _sheet.Text(new Rect(box.x + 80f, box.y + 234f, 200f, 58f), CareerWords.HowCleared(career, stage).ToUpperInvariant(), Typeface.Title, 50, Colors.Blue);
            _sheet.Text(new Rect(box.x + 250f, box.y + 234f, box.width - 274f, 54f), $"{career.Passed(stage)} of {stage.Slots.Count} songs passed", Typeface.Body, 26, Colors.Text, TextAnchor.MiddleRight);
            return;
        }

        var needed = career.SongsNeeded(stage);
        if (needed == 0) return;
        var done = career.IsOpen(stage) ? needed - career.SongsToGo(stage) : 0;
        const float middle = 264f;
        var barsPerSong = 45 / needed;
        var bars = needed * barsPerSong;
        var unlit = new Color(1f, 1f, 1f, 0.03f);
        Signal.Draw(_sheet, new Rect(box.x + 24f, box.y + middle - 31f, box.width - 48f - 110f, 62f), bars, 20f, // tall enough at the ends for the first songs to show
            (i, place) => i < done * barsPerSong ? Signal.ColorAt(place) : unlit);

        _sheet.Text(new Rect(box.xMax - 124f, box.y + middle - 29f, 100f, 60f), $"{done} / {needed}", Typeface.Title, 44, done > 0 ? Color.white : Colors.Dim, TextAnchor.MiddleRight);
    }

    /// <summary>What a boss does and what the crowd wants has to be read to its end. A long one gets smaller letters, and a very long one a second line.</summary>
    private void DrawRule(string rule, Rect area, Color color)
    {
        const int usual = 26, least = 22;
        var wide = _sheet.Measure(rule, Typeface.Body, usual).x;
        var size = wide <= area.width ? usual : (int)(usual * area.width / wide);
        if (size >= least) _sheet.Text(area, rule, Typeface.Body, size, color);
        else _sheet.Text(new Rect(area.x, area.y - 1f, area.width, 58f), rule, Typeface.Body, least, color, TextAnchor.UpperLeft, wrap: true);
    }

    /// <param name="request">If it is about this song, the wish takes the place of the artist, who is in the list as well.</param>
    private void DrawSong(Career career, Slot slot, Request? request)
    {
        var box = SidePanel(Top + 314f, 186f);
        var hidden = career.IsHidden(slot);
        _sheet.Text(new Rect(box.x + 24f, box.y + 14f, box.width - 48f, 56f), hidden ? "???" : slot.Song.Title, Typeface.Body, 40, Color.white);
        if (slot == request?.Slot) DrawRule(request.Wish, new Rect(box.x + 24f, box.y + 66f, box.width - 48f, 42f), Color.white);
        else _sheet.Text(new Rect(box.x + 24f, box.y + 66f, box.width - 48f, 42f), hidden ? slot.Kind == SlotKind.Encore ? "The encore" : "A secret song" : slot.Song.Artist, Typeface.Body, 30, Colors.Blue);
        _sheet.Fill(new Rect(box.x + 24f, box.y + 114f, box.width - 48f, 2f), Colors.Line);
        if (hidden) return;

        const float line = 125f;
        if (career.IsSkipped(slot)) _sheet.Text(new Rect(box.x + 24f, box.y + line, 210f, 50f), "Skipped", Typeface.Body, 28, Colors.Dim);
        else if (career.Stars(slot.Song) is 0)
        {
            _sheet.Icon(box.x + 28f, box.y + line + 8f, 34f, Icon.Tick);
            _sheet.Text(new Rect(box.x + 80f, box.y + line, 160f, 50f), "Passed", Typeface.Body, 28, Colors.Text);
        }
        else for (var i = 0; i < 5; i++)
        {
            var stars = career.Stars(slot.Song) ?? 0;
            _sheet.Icon(box.x + 24f + i * 42f, box.y + line + 5f, 40f, StarAt(i, stars, career.IsFullCombo(slot.Song)));
        }

        var isFullCombo = career.IsFullCombo(slot.Song);
        if (isFullCombo) PageParts.FullCombo(_sheet, new Rect(box.x + 244f, box.y + line + 8f, 52f, 34f), "FC");
        _sheet.Text(new Rect(box.x + (isFullCombo ? 304f : 260f), box.y + line, 210f, 50f), $"Intensity {Rating(slot.Song, career.Level)}", Typeface.Body, 28, Colors.Text, TextAnchor.MiddleRight);
        _sheet.Icon(box.x + 530f, box.y + line + 9f, 32f, Icon.Clock);
        _sheet.Text(new Rect(box.x + 566f, box.y + line, 98f, 50f), TimeSpan.FromSeconds(slot.Song.Seconds).ToString(@"m\:ss", CultureInfo.InvariantCulture), Typeface.Body, 28, Colors.Text, TextAnchor.MiddleRight);
    }

    private void DrawChoices(SongPicker picker, bool venuesAreOff, string? onStage)
    {
        var box = SidePanel(Top + 508f, Bottom - Top - 508f);
        var right = box.xMax - 24f;
        var middle = onStage is null ? right : box.x + 318f; // the venue has all the room if there is nothing next to it
        _sheet.Icon(box.x + 20f, box.y + 20f, 46f, Icon.Yellow);
        var place = venuesAreOff ? "VENUE" : $"{(picker.IsStageVenue ? "VENUE" : "YOUR VENUE")} {picker.VenueNumber}/{picker.VenueCount}";
        DrawChoice(box.x + 78f, middle, box.y, place, venuesAreOff ? "Off in the settings" : onStage is null ? picker.Venue.Name : picker.Venue.Name.Split(" (")[0]); // what it is in brackets has no room here
        if (onStage is not null)
        {
            _sheet.Fill(new Rect(middle + 8f, box.y + 16f, 2f, 56f), Colors.Line);
            _sheet.Icon(middle + 22f, box.y + 20f, 46f, Icon.Orange);
            _sheet.Icon(middle + 72f, box.y + 20f, 46f, Icon.Blue);
            DrawChoice(middle + 130f, right, box.y, "ON STAGE", onStage);
        }

        _sheet.Fill(new Rect(box.x + 24f, box.y + 86f, box.width - 48f, 2f), Colors.Line);
        PageParts.Levels(_sheet, box.x, box.y + 94f, right, picker.Career.Level, "Each one is its own career", level => $"{picker.PassedOn(level)} passed");
    }

    private void DrawChoice(float left, float right, float top, string label, string text)
    {
        const int size = 30;
        var width = right - left;
        _sheet.Text(new Rect(left, top + 6f, width, 38f), label, Typeface.Title, 32, Colors.Dim);
        _sheet.Text(new Rect(left, top + 37f, width, 44f), text, Typeface.Body, (int)(size * Math.Clamp(width / _sheet.Measure(text, Typeface.Body, size).x, 0.66f, 1f)), Color.white);
    }

    /// <summary>One line that says what matters most now: the last song's news, why this song is locked, or what to go for.</summary>
    private void DrawMessage(Career career, Slot? slot, Notice notice, bool canSkip, Request? request)
    {
        var problem = slot is null ? null : career.WhyLocked(slot);
        if (notice.Text == "" && problem is null)
        {
            PageParts.Hint(_sheet, _left, canSkip ? $"Knock out {career.Stages[slot!.Stage - 1].BossName}, or skip the battle: hold orange and press green."
                : slot is not null && slot == request?.Slot ? RequestWords.Goal(request) : CareerWords.Goal(career, slot));
            return;
        }

        PageParts.Message(_sheet, _left, notice.Text == "" ? problem! : notice.Text, notice.Text == "" ? Notice.Look(Tone.Plain) with { Icon = Icon.Lock } : Notice.Look(notice.Tone));
    }
}
