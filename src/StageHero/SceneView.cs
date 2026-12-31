using System.Globalization;
using StageHero.Backdrops;
using StageHero.Careers;
using StageHero.Look;
using StageHero.Play;
using UnityEngine;

namespace StageHero;

/// <summary>
/// Draws a scene of the story over its painting, like a film: black bars at the top and the bottom, a big title, and then what
/// happens as captions at the lower left, where a new line pushes the older ones up. Two are there at a time, for the painting to be
/// seen. After the last line all of them come back, over a strip with
/// how the band is doing and who waits in the next stage. The signs of the road are in the upper bar.
/// </summary>
internal sealed class SceneView
{
    private const float TopBar = 72f;
    private const float BottomBar = 100f;
    private const float PageHeight = 1080f;
    private const float StripTop = 790f;
    private const float StripHeight = 172f;
    private const float LinesAtATime = 2f;
    private const float LinePitch = 62f;
    private const float LinePitchOverStrip = 54f;
    private const float LineWidth = 1520f;
    private const float LastLineTop = PageHeight - BottomBar - 34f - LinePitch;
    private const float LastLineTopOverStrip = StripTop - 22f - LinePitch;
    private const float NextWidth = 960f;
    private const int BigTitleSize = 170;
    private const int TitleSize = 72;
    private const int LineSize = 44;

    private const double SignalStep = 1 / 30d; // moving a hundred bars takes a while, and more often than this nobody sees

    private static readonly string[] Numbers = Enumerable.Range(1, 20).Select(number => $"{number}").ToArray();
    private static readonly Icon[] Green = { Icon.Green }, Red = { Icon.Red };

    private readonly Sheet _sheet = new("story", 30000);
    private readonly Dictionary<(string Line, int From), string> _ends = new();

    public void Hide() => _sheet.Hide();

    /// <summary>Where the painting has to make room for the words.</summary>
    public static (Shade Words, Shade Title) Shades(SceneRun run, double now)
    {
        var width = Sheet.ScreenWidth;
        var lines = Smooth(run.Line(0, now));
        var room = Smooth(run.Room(now));
        var title = Smooth(run.BigTitle(now));
        var top = Mathf.Lerp(PageHeight - BottomBar - 150f - LinePitch * Math.Min(LinesUp(run, now), LinesAtATime), StripTop - 130f - LinePitchOverStrip * run.Page.Scene.Lines.Count, room);
        return (new Shade(new Rect(-width * 0.5f, top, width * Mathf.Lerp(1.4f, 2f, room), PageHeight), 0.17f, 0.80f * lines, 1.6f * lines),
            new Shade(title > 0f ? new Rect(-width * 0.5f, 560f, width * 2f, 500f) : new Rect(-width * 0.5f, -200f, width * 1.05f, 430f), 0.20f, 0.70f * Math.Max(title, lines), 1.2f * Math.Max(title, lines)));
    }

    /// <param name="isBeforeSong">The player has chosen a song, which starts after this.</param>
    /// <param name="buttonsWork">They do not for a moment after each press.</param>
    public void Show(SceneRun run, bool isBeforeSong, bool buttonsWork, double now)
    {
        _sheet.Begin();
        var left = (_sheet.Width - PageParts.ContentWidth) / 2f;
        var signal = (Strength: run.Signal(now), Time: (float)(Math.Floor(run.Age(now) / SignalStep) * SignalStep));
        DrawBigTitle(run.Page.Scene, left, run.BigTitle(now), (float)run.Age(now), signal);
        DrawTitle(run.Page.Scene, left, run.Line(0, now));
        for (var i = 0; i < run.Page.Scene.Lines.Count; i++) DrawLine(run, i, left, now);
        DrawStrip(run, left, signal, now);
        DrawBars(run, left, now);

        var isAllThere = run.IsAllThere(now);
        PageParts.Buttons(_sheet, left, (!isAllThere ? "Show all" : isBeforeSong ? "Play the song" : "Go on", buttonsWork, Green), (isBeforeSong ? "Back to the songs" : "Skip", buttonsWork, Red));
        if (isAllThere) _sheet.Text(new Rect(left, 1006f, PageParts.ContentWidth, 40f), "To read this again, hold orange and press yellow in the song list.", Typeface.Body, 24, Colors.Dim, TextAnchor.MiddleRight);
        _sheet.End();
    }

    private void DrawBigTitle(Scene scene, float left, float strength, float age, (float Strength, float Time) signal)
    {
        if (strength <= 0f) return;
        const float middle = 790f;
        DrawSignal(signal with { Strength = Math.Max(0.16f, signal.Strength) }, 0f, middle, _sheet.Width, 210f, bars: 72, least: 4f, visible: 0.5f * strength);
        var title = scene.Title.ToUpperInvariant();
        var size = FitTo(PageParts.ContentWidth, title, Typeface.Title, BigTitleSize);
        Words(new Rect(left + 4f, middle - 152f, PageParts.ContentWidth, 60f), scene.Place.ToUpperInvariant(), Typeface.Title, 46, Colors.Orange, strength);
        Words(new Rect(left + 30f * (1f - Smooth(age / 0.6f)), middle - 100f, _sheet.Width, 200f), title, Typeface.Title, (int)size, Color.white, strength);
    }

    /// <summary>The same words, small and out of the way, for as long as the scene takes.</summary>
    private void DrawTitle(Scene scene, float left, float strength)
    {
        if (strength <= 0f) return;
        Words(new Rect(left, TopBar + 26f, PageParts.ContentWidth, 40f), scene.Place.ToUpperInvariant(), Typeface.Title, 32, Colors.Orange, strength);
        Words(new Rect(left, TopBar + 58f, PageParts.ContentWidth, 80f), scene.Title.ToUpperInvariant(), Typeface.Title, TitleSize, Color.white, strength);
    }

    /// <summary>The newest line is at the bottom. The one before it moves up, a little darker, and goes with the next. When all have been read, all come back.</summary>
    private void DrawLine(SceneRun run, int index, float left, double now)
    {
        if (run.Line(index, now) <= 0f) return;
        var count = run.Page.Scene.Lines.Count;
        var room = Smooth(run.Room(now));
        var up = 0f;
        for (var i = index + 1; i < count; i++) up += Smooth(run.Line(i, now));
        var bright = Mathf.Lerp(1f, 0.66f, Math.Min(up, 1f) * (1f - room));
        var there = Mathf.Lerp(Mathf.Clamp01(LinesAtATime - up), 1f, room);
        if (there <= 0f) return;
        bright *= there;
        var y = Mathf.Lerp(LastLineTop, LastLineTopOverStrip, room) - up * Mathf.Lerp(LinePitch, LinePitchOverStrip, room);
        _sheet.Fill(new Rect(left, y + 13f, 6f, LinePitch - 24f), PageParts.Faded(Colors.Blue, run.Line(index, now) * bright));

        var line = run.Page.Scene.Lines[index];
        var size = LineSize;
        foreach (var each in run.Page.Scene.Lines) size = Math.Min(size, (int)FitTo(LineWidth, each, Typeface.Body, LineSize)); // all of them have the same
        var (from, sentences) = (0, run.SentencesOf(index));
        for (var i = 0; i < sentences.Count; i++)
        {
            var strength = run.Sentence(index, i, now);
            if (strength <= 0f) return;
            var before = from == 0 ? 0f : _sheet.Measure(line, Typeface.Body, size).x - _sheet.Measure(TextFrom(line, from), Typeface.Body, size).x;
            Words(new Rect(left + 30f + before + 14f * (1f - Smooth(strength)), y, LineWidth, LinePitch), sentences[i], Typeface.Body, size, Color.white, strength * bright);
            from += sentences[i].Length + 1;
        }
    }

    /// <summary>The rest of a line. It is asked for in every frame, so it is kept.</summary>
    private string TextFrom(string line, int from)
    {
        if (_ends.TryGetValue((line, from), out var end)) return end;
        if (_ends.Count > 50) _ends.Clear();
        return _ends[(line, from)] = line[from..];
    }

    /// <summary>Who waits next on the left, and the band in small rows on the right.</summary>
    private void DrawStrip(SceneRun run, float left, (float Strength, float Time) signal, double now)
    {
        var strength = run.Band(now);
        if (strength <= 0f) return;
        var box = new Rect(left, StripTop + 26f * (1f - Smooth(strength)), PageParts.ContentWidth, StripHeight);
        _sheet.Box(box, PageParts.Faded(new Color(0.008f, 0.012f, 0.04f, 0.72f), strength), PageParts.Faded(Colors.Line, strength));
        _sheet.Fill(new Rect(box.x + NextWidth, box.y + 22f, 2f, box.height - 44f), PageParts.Faded(new Color(1f, 1f, 1f, 0.10f), strength));
        DrawNext(run, box, run.Line(run.Page.Scene.Lines.Count, now));

        var band = run.Page.Scene.Band;
        var (x, right) = (box.x + NextWidth + 34f, box.xMax - 28f);
        var fans = Count(run.Fans(now));
        _sheet.Text(new Rect(x, box.y + 8f, 150f, 60f), "FANS", Typeface.Title, 26, PageParts.Faded(Colors.Dim, strength));
        _sheet.Text(new Rect(x + 150f, box.y + 8f, right - x - 150f, 60f), fans, Typeface.Title, 56, PageParts.Faded(Colors.Blue, strength));
        DrawRow("WHEELS", band.Wheels, 0);
        DrawRow("CASH", band.Cash, 1);
        DrawRow("THE HUM", band.Static, 2);
        const float signalWidth = 220f;
        DrawSignal(signal, right - signalWidth, box.y + 38f, signalWidth, 40f, bars: 30, least: 3f, visible: strength); // how strong it is now

        void DrawRow(string label, string text, int row)
        {
            var y = box.y + 64f + row * 32f;
            _sheet.Text(new Rect(x, y + 1f, 150f, 34f), label, Typeface.Title, 24, PageParts.Faded(Colors.Dim, strength));
            _sheet.Text(new Rect(x + 150f, y, right - x - 150f, 34f), text, Typeface.Body, (int)FitTo(right - x - 150f, text, Typeface.Body, 25), PageParts.Faded(Colors.Text, strength));
        }
    }

    private void DrawNext(SceneRun run, Rect box, float strength)
    {
        if (strength <= 0f) return;
        var x = box.x + 52f + 24f * (1f - Smooth(strength));
        var (label, name) = run.Page.Next is { } stage ? ($"Stage {stage.Number}: {stage.Title}", stage.BossName ?? stage.Title) : ("The Last Signal", "The end. For now.");
        _sheet.Fill(new Rect(box.x + 24f, box.y + 24f, 8f, box.height - 48f), PageParts.Faded(Colors.Orange, strength));
        _sheet.Text(new Rect(x, box.y + 14f, NextWidth - 80f, 40f), label.ToUpperInvariant(), Typeface.Title, 32, PageParts.Faded(Colors.Orange, strength));
        _sheet.Text(new Rect(x, box.y + 46f, NextWidth - 80f, 76f), name.ToUpperInvariant(), Typeface.Title, 78, PageParts.Faded(Color.white, strength));
        _sheet.Text(new Rect(x, box.y + 119f, NextWidth - 80f, 40f), run.Page.Scene.Gossip, Typeface.Body, (int)FitTo(NextWidth - 90f, run.Page.Scene.Gossip, Typeface.Body, 28), PageParts.Faded(Colors.Text, strength));
    }

    /// <summary>The black bars of a film, which slide in with the title.</summary>
    private void DrawBars(SceneRun run, float left, double now)
    {
        var shut = Smooth((float)run.Age(now) / 0.7f);
        _sheet.Fill(new Rect(0f, TopBar * (shut - 1f), _sheet.Width, TopBar), Color.black);
        _sheet.Fill(new Rect(0f, PageHeight - BottomBar * shut, _sheet.Width, _sheet.Height - PageHeight + BottomBar + 2f), Color.black);
        _sheet.Text(new Rect(left, TopBar * (shut - 1f), 600f, TopBar + 4f), "THE LAST SIGNAL", Typeface.Title, 30, Colors.Dim);
        DrawRoad(run, left + PageParts.ContentWidth, TopBar * (shut - 0.5f), now);
    }

    /// <summary>A sign for each stage: a tick on those that are done. The next one lights up when the scene shows who waits there.</summary>
    private void DrawRoad(SceneRun run, float right, float middle, double now)
    {
        const float size = 38f, pitch = 58f;
        var page = run.Page;
        var next = run.Line(page.Scene.Lines.Count, now);
        var from = right - (page.Stages - 1) * pitch - size;
        _sheet.Fill(new Rect(from, middle - 1f, right - from, 2f), PageParts.Faded(Colors.Dim, 0.4f));
        for (var i = 0; i < page.Stages; i++)
        {
            var sign = new Rect(from + i * pitch, middle - size / 2f, size, size);
            var lit = i == page.Cleared ? next : 0f;
            _sheet.Fill(sign, Color.black);
            _sheet.Box(sign, new Color(0.10f, 0.055f, 0.01f, lit), Color.Lerp(PageParts.Faded(Colors.Dim, 0.6f), Colors.Orange, lit));
            if (i < page.Cleared) _sheet.Icon(sign.x + 9f, sign.y + 9f, 20f, Icon.Tick, Color.white);
            else _sheet.Text(new Rect(sign.x, sign.y + 2f, size, size), Numbers[i % Numbers.Length], Typeface.Title, 26, Color.Lerp(Colors.Dim, Color.white, lit), TextAnchor.MiddleCenter);
        }
    }

    /// <summary>The signal in the amp, which is a flat line when it is quiet.</summary>
    /// <param name="height">When it is as strong as it can be.</param>
    private void DrawSignal((float Strength, float Time) signal, float x, float middle, float width, float height, int bars, float least, float visible)
    {
        height = Math.Max(least, height * signal.Strength);
        Signal.Draw(_sheet, new Rect(x, middle - height / 2f, width, height), bars, least, (_, place) => PageParts.Faded(Signal.ColorAt(place), visible), signal.Time);
    }

    /// <summary>Text on the painting, with a shadow, so that it can be read on anything.</summary>
    private void Words(Rect area, string text, Typeface typeface, int size, Color color, float strength)
    {
        var shadow = new Color(0f, 0f, 0f, 0.75f * strength);
        var away = Math.Max(2f, size * 0.035f);
        _sheet.Text(new Rect(area.x + away, area.y + away, area.width, area.height), text, typeface, size, shadow);
        _sheet.Text(area, text, typeface, size, PageParts.Faded(color, strength));
    }

    /// <summary>How many lines there are now. One that is on its way counts for a part.</summary>
    private static float LinesUp(SceneRun run, double now)
    {
        var up = 0f;
        for (var i = 0; i < run.Page.Scene.Lines.Count; i++) up += Smooth(run.Line(i, now));
        return up;
    }

    private static float Smooth(float part)
    {
        part = Mathf.Clamp01(part);
        return part * part * (3f - 2f * part);
    }

    private static string Count(long fans) => fans.ToString("N0", CultureInfo.InvariantCulture);

    /// <summary>The size at which a text fits in one line, so that nothing of it is ever cut off.</summary>
    private float FitTo(float width, string text, Typeface typeface, int size) => size * Math.Min(1f, width / _sheet.Measure(text, typeface, size).x);
}
