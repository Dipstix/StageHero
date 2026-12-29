using System.Globalization;
using StageHero.Careers;
using StageHero.Look;
using StageHero.Play;
using UnityEngine;

namespace StageHero;

/// <summary>
/// Draws a scene of the story. What happened is on the left, line by line. On the right is how the band is doing, with fans
/// that count up, and what else has changed once the last line has been read. At the bottom is who waits in the next stage,
/// and how far down the road that is. The signal from the amp runs behind the title, stronger in each scene until it goes quiet.
/// </summary>
internal sealed class SceneView
{
    private const float TitleMiddle = 214f;
    private const float Top = 344f;
    private const float LeftWidth = 1120f;
    private const float LinePitch = 92f;
    private const float NextTop = 750f;
    private const int TitleSize = 150;
    private const int LineSize = 40;

    private const double SignalStep = 1 / 30d; // moving a hundred bars takes a while, and more often than this nobody sees

    private readonly Sheet _background = new("story background", 29999); // on its own, so that the game's menu never shines through
    private readonly Sheet _sheet = new("story", 30000);

    public void Hide()
    {
        _background.Hide();
        _sheet.Hide();
    }

    /// <param name="isBeforeSong">The player has chosen a song, which starts after this.</param>
    /// <param name="buttonsWork">They do not for a moment after each press.</param>
    public void Show(SceneRun run, bool isBeforeSong, bool buttonsWork, double now)
    {
        _background.Begin();
        PageParts.Background(_background);
        _background.Fill(new Rect(0f, 0f, _background.Width, _background.Height), new Color(0f, 0f, 0f, 0.35f)); // there is more to read than on the other pages
        _background.End();

        var age = (float)run.Age(now);
        _sheet.Begin(strength: Math.Clamp(age / 0.25f, 0f, 1f));
        var left = (_sheet.Width - PageParts.ContentWidth) / 2f;
        var page = run.Page;
        var signal = (Strength: run.Signal(now), Time: (float)(Math.Floor(run.Age(now) / SignalStep) * SignalStep));
        DrawTitle(page, left, age, signal);
        for (var i = 0; i < page.Scene.Lines.Count; i++) DrawLine(page.Scene.Lines[i], left, i, run.Line(i, now));
        DrawBand(run, left, signal, now);

        var isAllThere = run.IsAllThere(now);
        DrawNext(page, left, run.Line(page.Scene.Lines.Count, now));
        if (isAllThere) _sheet.Text(new Rect(left, PageParts.Bottom + 10f, PageParts.ContentWidth, 54f), "To read this again, hold orange and press yellow in the song list.", Typeface.Body, 26, Colors.Dim);
        PageParts.Buttons(_sheet, left, (!isAllThere ? "Show all" : isBeforeSong ? "Play the song" : "Go on", buttonsWork, new[] { Icon.Green }), (isBeforeSong ? "Back to the songs" : "Skip", buttonsWork, new[] { Icon.Red }));
        _sheet.End();
    }

    private void DrawTitle(ScenePage page, float left, float age, (float Strength, float Time) signal)
    {
        DrawSignal(signal, 0f, TitleMiddle, _sheet.Width, 230f, bars: 72, least: 4f, visible: 0.32f);

        var title = page.Scene.Title.ToUpperInvariant();
        var size = FitTo(PageParts.ContentWidth, title, Typeface.Title, TitleSize) * (1f + 0.2f * Math.Max(0f, 1f - age / 0.18f)); // it lands a little too big and settles
        _sheet.Text(new Rect(left, 70f, PageParts.ContentWidth, 60f), page.Scene.Place.ToUpperInvariant(), Typeface.Title, 46, Colors.Orange);
        _sheet.Text(new Rect(left + 5f, TitleMiddle - 95f, _sheet.Width, 200f), title, Typeface.Title, (int)size, new Color(0f, 0f, 0f, 0.7f)); // so that it stands out from the signal
        _sheet.Text(new Rect(left, TitleMiddle - 100f, _sheet.Width, 200f), title, Typeface.Title, (int)size, Color.white);
    }

    private void DrawLine(string line, float left, int index, float strength)
    {
        if (strength <= 0f) return;
        var row = new Rect(left + 30f * (1f - strength), Top + index * LinePitch, LeftWidth, LinePitch - 16f);
        _sheet.Fill(new Rect(row.x, row.y + 14f, 6f, row.height - 28f), PageParts.Faded(Colors.Blue, strength));
        _sheet.Text(new Rect(row.x + 30f, row.y, row.width - 30f, row.height), line, Typeface.Body, (int)FitTo(LeftWidth - 34f, line, Typeface.Body, LineSize), PageParts.Faded(Color.white, strength));
    }

    private void DrawBand(SceneRun run, float left, (float Strength, float Time) signal, double now)
    {
        var box = new Rect(left + LeftWidth + 40f, Top, PageParts.ContentWidth - LeftWidth - 40f, NextTop - 24f - Top);
        var (x, width) = (box.x + 28f, box.width - 56f);
        _sheet.Box(box, Colors.Panel, Colors.Line);
        _sheet.Text(new Rect(x, box.y + 14f, width, 36f), "FANS", Typeface.Title, 30, Colors.Dim);
        _sheet.Text(new Rect(x, box.y + 44f, width, 90f), Count(run.Fans(now)), Typeface.Title, (int)FitTo(width, Count(run.Page.Scene.Band.Fans), Typeface.Title, 88), Colors.Blue);
        _sheet.Fill(new Rect(x, box.y + 136f, width, 2f), Colors.Line);

        var band = run.Band(now);
        var color = PageParts.Faded(Colors.Text, run.BandStrength(now));
        var rows = new[] { ("WHEELS", band?.Wheels ?? ""), ("CASH", band?.Cash ?? ""), ("THE STATIC", band?.Static ?? "") };
        for (var i = 0; i < rows.Length; i++)
        {
            var y = box.y + 144f + i * 76f;
            _sheet.Text(new Rect(x, y, width, 34f), rows[i].Item1, Typeface.Title, 26, Colors.Dim);
            if (rows[i].Item2 != "") _sheet.Text(new Rect(x, y + 28f, width, 42f), rows[i].Item2, Typeface.Body, (int)FitTo(width, rows[i].Item2, Typeface.Body, 30), color);
        }

        // Next to its name, how strong it is now.
        DrawSignal(signal, x + 150f, box.y + 313f, width - 150f, 34f, bars: 30, least: 3f, visible: 1f);
    }

    /// <summary>The signal in the amp, which is a flat line when it is quiet.</summary>
    /// <param name="height">When it is as strong as it can be.</param>
    private void DrawSignal((float Strength, float Time) signal, float x, float middle, float width, float height, int bars, float least, float visible)
    {
        height = Math.Max(least, height * signal.Strength);
        Signal.Draw(_sheet, new Rect(x, middle - height / 2f, width, height), bars, least, (_, place) => PageParts.Faded(Signal.ColorAt(place), visible), signal.Time);
    }

    private void DrawNext(ScenePage page, float left, float strength)
    {
        if (strength <= 0f) return;
        var box = new Rect(left, NextTop + 20f * (1f - strength), PageParts.ContentWidth, PageParts.Bottom - NextTop);
        _sheet.Box(box, PageParts.Faded(Colors.Header, strength), PageParts.Faded(Colors.Blue, 0.5f * strength));
        _sheet.Fill(new Rect(box.x + 28f, box.y + 24f, 8f, box.height - 48f), PageParts.Faded(Colors.Orange, strength));

        var (label, name) = page.Next is { } stage ? ($"Stage {stage.Number}: {stage.Title}", stage.BossName ?? stage.Title) : ("The Last Signal", "The end. For now.");
        _sheet.Text(new Rect(box.x + 60f, box.y + 16f, box.width - 90f, 40f), label.ToUpperInvariant(), Typeface.Title, 34, PageParts.Faded(Colors.Orange, strength));
        _sheet.Text(new Rect(box.x + 60f, box.y + 50f, box.width - 90f, 76f), name.ToUpperInvariant(), Typeface.Title, 76, PageParts.Faded(Color.white, strength));
        _sheet.Text(new Rect(box.x + 60f, box.y + 122f, box.width - 90f, 44f), page.Scene.Gossip, Typeface.Body, 32, PageParts.Faded(Colors.Text, strength));
        DrawRoad(page, box.xMax - 36f, box.y + box.height / 2f, strength);
    }

    /// <summary>A sign for each stage: a tick on those that are done, and an orange edge around the next.</summary>
    private void DrawRoad(ScenePage page, float right, float middle, float strength)
    {
        const float size = 60f, pitch = 84f;
        var from = right - (page.Stages - 1) * pitch - size;
        _sheet.Fill(new Rect(from, middle - 2f, right - from, 4f), PageParts.Faded(Colors.Dim, 0.4f * strength));
        for (var i = 0; i < page.Stages; i++)
        {
            var sign = new Rect(from + i * pitch, middle - size / 2f, size, size);
            var isNext = i == page.Cleared;
            _sheet.Box(sign, new Color(0.02f, 0.03f, 0.09f, strength), PageParts.Faded(isNext ? Colors.Orange : Colors.Dim, strength));
            if (i < page.Cleared) _sheet.Icon(sign.x + 14f, sign.y + 14f, 32f, Icon.Tick, PageParts.Faded(Color.white, strength));
            else _sheet.Text(new Rect(sign.x, sign.y + 3f, size, size), $"{i + 1}", Typeface.Title, 38, PageParts.Faded(isNext ? Color.white : Colors.Dim, strength), TextAnchor.MiddleCenter);
        }
    }

    private static string Count(long fans) => fans.ToString("N0", CultureInfo.InvariantCulture);

    /// <summary>The size at which a text fits in one line, so that nothing of it is ever cut off.</summary>
    private float FitTo(float width, string text, Typeface typeface, int size) => size * Math.Min(1f, width / _sheet.Measure(text, typeface, size).x);
}
