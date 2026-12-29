using RebirthClient.Common.Visuals.Highway;
using StageHero.Look;
using StageHero.Play;
using UnityEngine;

namespace StageHero;

/// <summary>
/// Draws what a boss does. It keeps out of the way of the notes: words are next to the highway, never over it, and what happens
/// during the song glows behind its edges, or behind the meter that it is about.
/// </summary>
internal sealed class BattleView
{
    private static readonly Color Backing = new(0.005f, 0.008f, 0.02f, 0.985f);

    private readonly Sheet _room = new("boss room", -10); // over the venue, but under the notes, scores and meters
    private readonly Sheet _sheet = new("boss", 29000);

    private Highway? _theirs;

    public void Update(SongPlayer player, double now)
    {
        var battle = player.Active && GameScenes.InSong && player.IntroAge is null ? player.Battle : null;
        if (battle?.Turn is not { } turn)
        {
            Hide();
            return;
        }

        var alert = player.IsPaused ? null : turn.Alert;
        if (turn.Darkness > 0 || alert is not null)
        {
            _room.Begin();
            _room.Fill(new Rect(0f, 0f, _room.Width, _room.Height), new Color(0f, 0f, 0f, 0.86f * (float)turn.Darkness));
            if (alert is not null && battle.Highway is { } lit && lit != null) HighwayPicture.LightFromBehind(_room, lit, alert.Side, PageParts.Faded(ColorOf(alert), Strength(alert)));
            _room.End();
        }
        else _room.Hide();

        _sheet.Begin();

        // It stays dark in a pause, or that would be a way to look ahead. But the menu after a fail needs the
        // whole middle of the screen. This also leaves both out of later pauses if the player carries on, which does not count anyway.
        var isFailMenu = player.IsPaused && battle.PlayerHasFailed;
        // The boss plays the same notes, so in the dark theirs are not to be read either. After the battle it gets light on both at the same speed.
        _theirs = player.Guitars.Battle?.Sides?.Rival.Highway ?? _theirs;
        if (turn.Darkness > 0 && !isFailMenu)
            foreach (var highway in new[] { battle.Highway, _theirs }) if (highway != null) HighwayPicture.Darken(_sheet, highway, (float)turn.Darkness);
        if (!player.IsPaused)
        {
            if (alert?.Count is { } count && battle.Highway is { } stage && stage != null) DrawCount(alert, count, stage);
            var hasLane = player.Guitars.Battle is ShowdownBattle { Sides: not null };
            if (turn.Announcement is { } announcement) Draw(announcement, hasLane);
            Draw(turn.Sign, hasLane);
        }
        else if (!isFailMenu) Draw(player.Guitars.Battle is ShowdownBattle ? turn.Rule with { Detail = $"{turn.Rule.Detail} Have more than half of the crowd at the end to win." } : turn.Rule, between: false);

        _sheet.End();
    }

    public void Hide()
    {
        _room.Hide();
        _sheet.Hide();
        _theirs = null;
    }

    private static float Strength(double age, double seconds) => (float)Math.Clamp(Math.Min(age / 0.2, (seconds - age) / 0.3), 0, 1);

    /// <summary>It comes and goes softly, and while the player has to act it beats once a second.</summary>
    private static float Strength(Alert alert) =>
        Strength(alert.Age, alert.Seconds) * (alert.Count is null ? 1f : 1f - 0.6f * (float)(alert.Age % 1));

    private static Color ColorOf(Alert alert) => alert.IsGood ? Colors.Blue : Colors.Orange;

    /// <summary>To the left of the highway, where there are no notes and none of the game's own numbers.</summary>
    /// <param name="between">The boss has a highway too, and the words are between the two.</param>
    private void Draw(Announcement announcement, bool between)
    {
        const int titleSize = 56, detailSize = 30;
        const float textWidth = 400f;
        var strength = Strength(announcement.Age, announcement.Seconds);
        var title = announcement.Title.ToUpperInvariant();
        var size = (int)(titleSize * Math.Min(1f, textWidth / _sheet.Measure(title, Typeface.Title, titleSize).x));
        var detailHeight = _sheet.Measure(announcement.Detail, Typeface.Body, detailSize, textWidth).y;

        const float bottom = 408f; // the game puts the name of the song below that
        var height = detailHeight + 104f;
        var box = between ? new Rect((_sheet.Width - textWidth - 56f) / 2f, 356f, textWidth + 56f, height) : new Rect(48f, bottom - height, textWidth + 56f, height);
        _sheet.Fill(box, PageParts.Faded(Backing, 0.95f * strength));
        _sheet.Fill(new Rect(box.x, box.y, 6f, box.height), PageParts.Faded(Colors.Orange, strength));
        _sheet.Text(new Rect(box.x + 30f, box.y + 14f, textWidth, 62f), title, Typeface.Title, size, PageParts.Faded(Colors.Orange, strength));
        _sheet.Text(new Rect(box.x + 30f, box.y + 82f, textWidth, detailHeight), announcement.Detail, Typeface.Body, detailSize, PageParts.Faded(Color.white, strength), TextAnchor.UpperLeft, wrap: true);
    }

    /// <summary>Next to the Stage Power meter, on the outside, how long the player has to use it.</summary>
    private void DrawCount(Alert alert, int count, Highway highway)
    {
        var strength = Strength(alert.Age, alert.Seconds);
        var meter = HighwayPicture.PlaceOf(_sheet, highway, 3.6f, 3f);
        var box = new Rect(meter.x + 24f, meter.y - 100f, 236f, 150f);
        _sheet.Fill(box, PageParts.Faded(Backing, 0.95f * strength));
        _sheet.Fill(new Rect(box.x, box.y, 6f, box.height), PageParts.Faded(ColorOf(alert), strength));
        _sheet.Text(new Rect(box.x + 6f, box.y + 6f, box.width - 6f, 96f), $"{count}", Typeface.Title, 100, PageParts.Faded(Color.white, strength), TextAnchor.MiddleCenter);
        _sheet.Text(new Rect(box.x + 6f, box.y + 100f, box.width - 6f, 40f), "USE IT OR LOSE IT", Typeface.Title, 34, PageParts.Faded(ColorOf(alert), strength), TextAnchor.MiddleCenter);
    }

    /// <summary>Below the game's own stars, or below the crowd if the boss plays too, and only while there is something to count.</summary>
    private void Draw(Sign sign, bool between)
    {
        if (sign.Status == "") return;

        var box = between ? new Rect((_sheet.Width - 330f) / 2f, 144f, 330f, 60f) : new Rect(_sheet.Width - 426f, 194f, 330f, 60f);
        var (name, bar) = (sign.Kind == SignKind.Done ? Colors.Blue : Colors.Orange, sign.Kind == SignKind.Countdown ? Colors.Orange : Colors.Blue);
        _sheet.Fill(box, Backing);
        _sheet.Fill(new Rect(box.x, box.y, 6f, box.height), name);
        _sheet.Fill(new Rect(box.x + 6f, box.yMax - 6f, (box.width - 6f) * (float)Math.Clamp(sign.Part, 0, 1), 6f), bar);
        _sheet.Text(new Rect(box.x + 20f, box.y, 180f, 54f), sign.Name.ToUpperInvariant(), Typeface.Title, 32, name);
        _sheet.Text(new Rect(box.x + 150f, box.y, 166f, 54f), sign.Status, Typeface.Title, 42, Color.white, TextAnchor.MiddleRight);
    }
}
