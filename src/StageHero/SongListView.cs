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

    private readonly Sheet _sheet = new("campaign", 30000);
    private object? _drawn;
    private float _left;

    public void Hide()
    {
        _sheet.Hide();
        _drawn = null;
    }

    /// <summary>Shows the page. Working it out again takes a while, so that is only done if it changed, or once a second for what the game had not loaded yet.</summary>
    public void Show(SongPicker picker, bool venuesAreOff, Notice notice, bool greenWorks, bool isSaved, double now)
    {
        var wanted = (picker.Slot, picker.Career, picker.Venue, venuesAreOff, notice.Read(), greenWorks, isSaved, Screen.width, Screen.height, (long)now);
        if (wanted.Equals(_drawn)) return;
        _drawn = wanted;
        Draw(picker, venuesAreOff, notice, greenWorks, isSaved);
    }

    private void Draw(SongPicker picker, bool venuesAreOff, Notice notice, bool greenWorks, bool isSaved)
    {
        _sheet.Begin();
        _left = (_sheet.Width - ContentWidth) / 2f;
        var career = picker.Career;

        PageParts.Background(_sheet);
        DrawTop(picker, isSaved);
        DrawStages(career, picker.Slot?.Stage ?? 1);
        DrawList(picker);
        if (picker.Slot is { } slot)
        {
            DrawStage(career, career.Stages[slot.Stage - 1]);
            DrawSong(career, slot);
        }

        DrawChoices(picker, venuesAreOff);
        DrawMessage(career, picker.Slot, notice, picker.CanSkip);
        var buttons = new List<(string, bool, Icon[])>
        {
            ("Navigate", true, new[] { Icon.StrumUp, Icon.StrumDown }), ("Play", greenWorks && picker.Choice is not null, new[] { Icon.Green }), ("Back", true, new[] { Icon.Red }),
            ("Venue", true, new[] { Icon.Yellow }), ("Difficulty", true, new[] { Icon.Blue }), ($"Hold + strum: change {career.Campaign.Word}", true, new[] { Icon.Orange }),
        };
        if (picker.CanSkip) buttons.Insert(2, ("Skip", greenWorks, new[] { Icon.Orange, Icon.Green }));
        PageParts.Buttons(_sheet, _left, buttons.ToArray());
        _sheet.End();
    }

    private void DrawTop(SongPicker picker, bool isSaved)
    {
        var career = picker.Career;
        var progress = $"{picker.PassedOn(career.Level)} of {career.Slots.Count()} songs passed on {career.Level}";
        var isComplete = career.Stages.All(career.IsCleared);
        var text = !isSaved ? "Your progress is not being saved! See BepInEx\\LogOutput.log."
            : isComplete ? $"Career complete! {progress}" : progress;
        PageParts.Heading(_sheet, _left, career.Campaign.Name, text, isSaved ? Colors.Text : Colors.Orange, isComplete);
    }

    /// <summary>The stage to play now stands out. Beaten ones have a tick and locked ones a padlock, so it does not take colour to tell.</summary>
    private void DrawStages(Career career, int selected)
    {
        const float gap = 10f, height = 50f, y = 124f;
        var pitch = (ContentWidth + gap) / career.Stages.Count;
        foreach (var stage in career.Stages)
        {
            var box = new Rect(_left + (stage.Number - 1) * pitch, y, pitch - gap, height);
            var open = career.IsOpen(stage);
            _sheet.Box(box, open ? Colors.Header : Colors.Row, stage.Number == selected ? Color.white : Colors.Line);
            if (stage == career.Current && !career.IsCleared(stage)) _sheet.Fill(new Rect(box.x + 8f, box.yMax - 7f, box.width - 16f, 4f), Colors.Orange);

            var icon = !open ? Icon.Lock : career.IsCleared(stage) ? Icon.Tick : (Icon?)null;
            if (icon is { } mark) _sheet.Icon(box.x + 22f, box.y + 12f, 26f, mark, open ? Color.white : Colors.Dim);
            _sheet.Text(new Rect(box.x + (icon is null ? 0f : 24f), box.y + 2f, box.width, box.height), $"{career.Campaign.StageWord} {stage.Number}".ToUpperInvariant(), Typeface.Title, 32, open ? Color.white : Colors.Faint, TextAnchor.MiddleCenter);
        }
    }

    private void DrawList(SongPicker picker)
    {
        var last = Math.Max(0, picker.Lines.Count - Rows);
        var first = Math.Clamp(picker.Selected - Rows / 2, 0, last);
        for (var i = 0; i < Math.Min(Rows, picker.Lines.Count); i++)
        {
            var line = picker.Lines[first + i];
            var row = new Rect(_left, Top + i * RowPitch, ListWidth, RowHeight);
            if (i == 0 || line.Slot is null) DrawTitle(picker.Career, line.Stage, row, isTop: i == 0);
            else DrawRow(picker.Career, line.Slot, first + i == picker.Selected, row);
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

    private void DrawRow(Career career, Slot slot, bool selected, Rect row)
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

        var main = locked && !selected ? Colors.Dim : Colors.Text;
        if (hidden) _sheet.Text(new Rect(row.x + 104f, row.y, 600f, row.height), "???", Typeface.Body, 30, main);
        else
        {
            _sheet.Text(new Rect(row.x + 104f, row.y + 4f, 610f, 40f), slot.Song.Title, Typeface.Body, 30, main);
            _sheet.Text(new Rect(row.x + 104f, row.y + 39f, 610f, 34f), slot.Song.Artist, Typeface.Body, 25, !locked ? Colors.Blue : selected ? Colors.Text : Colors.Faint);
            _sheet.Text(new Rect(row.x + 900f, row.y, 78f, row.height), Rating(slot.Song, career.Level), Typeface.Body, 28, main, TextAnchor.MiddleRight);
        }

        if (locked) _sheet.Icon(row.x + 826f, row.y + 22f, 32f, Icon.Lock, Colors.Dim);
        else if (career.IsSkipped(slot)) _sheet.Text(new Rect(row.x + 736f, row.y, 168f, row.height), "Skipped", Typeface.Body, 26, Colors.Dim, TextAnchor.MiddleCenter);
        else if (career.Stars(slot.Song) is { } stars) DrawStars(row.x + 736f, row.y + 22f, 32f, stars);
    }

    private static string Rating(Song song, Level level) => song.Rating(level)!.Value.ToString("0.0", CultureInfo.InvariantCulture);

    /// <summary>A song can be passed without any stars, and then has a tick.</summary>
    private void DrawStars(float x, float y, float size, int stars)
    {
        if (stars == 0) _sheet.Icon(x + 2f * (size + 2f), y, size, Icon.Tick);
        else for (var i = 0; i < 5; i++) _sheet.Icon(x + i * (size + 2f), y, size, i >= stars ? Icon.StarMissing : stars >= 5 ? Icon.StarFull : Icon.Star);
    }

    private Rect SidePanel(float y, float height)
    {
        var box = new Rect(_left + ContentWidth - SideWidth, y, SideWidth, height);
        _sheet.Box(box, Colors.Panel, Colors.Line);
        return box;
    }

    /// <summary>Who or what waits at the end of this stage. The signal towards them gets one bar stronger with each song passed.</summary>
    private void DrawStage(Career career, Stage stage)
    {
        var box = SidePanel(Top, 306f);
        var cleared = career.IsCleared(stage);
        var (label, name, kind, rule) = CareerWords.Ending(career, stage);
        _sheet.Fill(new Rect(box.x + 24f, box.y + 20f, 8f, 76f), Colors.Blue);
        _sheet.Text(new Rect(box.x + 48f, box.y + 14f, 400f, 36f), label.ToUpperInvariant(), Typeface.Title, 30, Colors.Dim);
        _sheet.Text(new Rect(box.x + 48f, box.y + 44f, box.width - 72f, 58f), name.ToUpperInvariant(), Typeface.Title, 56, Color.white);
        _sheet.Text(new Rect(box.x + 24f, box.y + 102f, box.width - 48f, 40f), CareerWords.About(career, stage), Typeface.Body, 26, Colors.Text);
        _sheet.Text(new Rect(box.x + 24f, box.y + 149f, box.width - 48f, 36f), kind.ToUpperInvariant(), Typeface.Title, 30, cleared ? Colors.Dim : Colors.Orange);
        _sheet.Text(new Rect(box.x + 24f, box.y + 181f, box.width - 48f, 40f), rule, Typeface.Body, 26, cleared ? Colors.Dim : Color.white);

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

    private void DrawSong(Career career, Slot slot)
    {
        var box = SidePanel(Top + 314f, 186f);
        var hidden = career.IsHidden(slot);
        _sheet.Text(new Rect(box.x + 24f, box.y + 14f, box.width - 48f, 56f), hidden ? "???" : slot.Song.Title, Typeface.Body, 40, Color.white);
        _sheet.Text(new Rect(box.x + 24f, box.y + 66f, box.width - 48f, 42f), hidden ? slot.Kind == SlotKind.Encore ? "The encore" : "A secret song" : slot.Song.Artist, Typeface.Body, 30, Colors.Blue);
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
            _sheet.Icon(box.x + 24f + i * 42f, box.y + line + 5f, 40f, i >= stars ? Icon.StarMissing : stars >= 5 ? Icon.StarFull : Icon.Star);
        }

        _sheet.Text(new Rect(box.x + 260f, box.y + line, 210f, 50f), $"Intensity {Rating(slot.Song, career.Level)}", Typeface.Body, 28, Colors.Text, TextAnchor.MiddleRight);
        _sheet.Icon(box.x + 530f, box.y + line + 9f, 32f, Icon.Clock);
        _sheet.Text(new Rect(box.x + 566f, box.y + line, 98f, 50f), TimeSpan.FromSeconds(slot.Song.Seconds).ToString(@"m\:ss", CultureInfo.InvariantCulture), Typeface.Body, 28, Colors.Text, TextAnchor.MiddleRight);
    }

    private void DrawChoices(SongPicker picker, bool venuesAreOff)
    {
        var box = SidePanel(Top + 508f, Bottom - Top - 508f);
        var right = box.xMax - 24f;
        _sheet.Icon(box.x + 20f, box.y + 17f, 52f, Icon.Yellow);
        _sheet.Text(new Rect(box.x + 88f, box.y + 6f, 200f, 38f), "VENUE", Typeface.Title, 32, Colors.Dim);
        _sheet.Text(new Rect(box.x + 88f, box.y + 37f, right - box.x - 88f, 44f), venuesAreOff ? "Off in the game's settings" : picker.Venue.Name, Typeface.Body, 30, Color.white);
        if (!venuesAreOff) _sheet.Text(new Rect(right - 400f, box.y + 6f, 400f, 38f), $"{(picker.IsStageVenue ? $"{picker.Career.Campaign.StageWord} venue" : "Your pick")}, {picker.VenueNumber} of {picker.VenueCount}", Typeface.Body, 26, Colors.Dim, TextAnchor.MiddleRight);

        _sheet.Fill(new Rect(box.x + 24f, box.y + 86f, box.width - 48f, 2f), Colors.Line);
        _sheet.Icon(box.x + 20f, box.y + 149f, 52f, Icon.Blue);
        _sheet.Text(new Rect(box.x + 88f, box.y + 94f, 300f, 38f), "DIFFICULTY", Typeface.Title, 32, Colors.Dim);
        _sheet.Text(new Rect(right - 400f, box.y + 94f, 400f, 38f), "Each one is its own career", Typeface.Body, 26, Colors.Dim, TextAnchor.MiddleRight);
        var levels = Enum.GetValues<Level>();
        const float gap = 10f;
        var pitch = (right - box.x - 88f + gap) / levels.Length;
        for (var i = 0; i < levels.Length; i++)
        {
            var chosen = levels[i] == picker.Career.Level;
            var chip = new Rect(box.x + 88f + i * pitch, box.y + 134f, pitch - gap, 80f);
            _sheet.Box(chip, chosen ? Colors.Selected : Colors.Row, chosen ? Color.white : Colors.Line);
            _sheet.Text(new Rect(chip.x, chip.y + 4f, chip.width, 42f), $"{levels[i]}", Typeface.Body, 28, chosen ? Color.white : Colors.Dim, TextAnchor.MiddleCenter);
            _sheet.Text(new Rect(chip.x, chip.y + 44f, chip.width, 34f), $"{picker.PassedOn(levels[i])} passed", Typeface.Body, 25, chosen ? Colors.Text : Colors.Dim, TextAnchor.MiddleCenter);
        }
    }

    /// <summary>One line that says what matters most now: the last song's news, why this song is locked, or what to go for.</summary>
    private void DrawMessage(Career career, Slot? slot, Notice notice, bool canSkip)
    {
        var problem = slot is null ? null : career.WhyLocked(slot);
        var box = new Rect(_left, Bottom + 10f, ContentWidth, 54f);
        if (notice.Text == "" && problem is null)
        {
            _sheet.Text(new Rect(box.x + 8f, box.y, box.width - 16f, box.height), canSkip ? $"Knock out {career.Stages[slot!.Stage - 1].BossName}, or skip the battle: hold orange and press green." : CareerWords.Goal(career, slot), Typeface.Body, 28, Colors.Text);
            return;
        }

        PageParts.Message(_sheet, _left, notice.Text == "" ? problem! : notice.Text, notice.Text == "" ? Notice.Look(Tone.Plain) with { Icon = Icon.Lock } : Notice.Look(notice.Tone));
    }
}
