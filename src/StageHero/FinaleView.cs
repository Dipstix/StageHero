using StageHero.Audio;
using StageHero.Careers;
using StageHero.Look;
using StageHero.Play;
using StageHero.Shop;
using UnityEngine;

namespace StageHero;

/// <summary>
/// Draws the moment on stage after the last note: big words over the signal, which is loud after a pass and dies away after
/// a fail. Beating a boss gets a bigger one, and the end of the career fills the screen. The game's note highway, scores and
/// menus make way for it, so only the stage is left.
/// </summary>
internal sealed class FinaleView
{
    private const int Bars = 72;

    // The words sit a little above the middle, with a smaller line below them. A lost signal has no edges, so that it is the only red line.
    private static readonly Layout SongEnd = new(Top: 292f, Height: 356f, Title: 0.38f, TitleSize: 200, SignalStrength: 0.30f, Detail: 0.83f, Darkness: 0.92f, Edge: Colors.Blue);
    private static readonly Layout Lost = SongEnd with { Title = 0.34f, Detail = 0.86f, Edge = null };
    private static readonly Layout BossEnd = new(Top: 180f, Height: 640f, Title: 0.41f, TitleSize: 260, SignalStrength: 0.30f, Detail: 0.86f, Darkness: 0.80f, Edge: Colors.Orange);
    private static readonly Layout CareerEnd = new(Top: 0f, Height: 1080f, Title: 0.38f, TitleSize: 330, SignalStrength: 0.50f, Detail: 0.83f, Darkness: 0f, Edge: null);

    private readonly Sheet _sheet = new("moment", 30000);
    private readonly HudCurtain _curtain = new();

    public void Update(SongPlayer player, double now)
    {
        // The game also counts as paused when the player gave up in its fail menu. Then it is on its way to the results.
        var finale = player.Finale;
        var stageIsOurs = player.Active && GameScenes.InSong && finale.Moment is not null && (finale.GameIsLeaving(now) || !player.IsPaused);
        if (stageIsOurs) _curtain.Close(player);
        else _curtain.Open();

        if (stageIsOurs && finale.IsShowing(now)) Draw(finale.Moment!, (float)finale.Age(now));
        else _sheet.Hide();
    }

    public void Hide()
    {
        _curtain.Open();
        _sheet.Hide();
    }

    private void Draw(EndMoment moment, float age)
    {
        _sheet.Begin(strength: Math.Clamp(Math.Min(age / 0.15f, ((float)moment.Seconds - age) / 0.4f), 0f, 1f));
        var width = _sheet.Width;
        var layout = !moment.Passed ? Lost : moment.Size switch { MomentSize.Career => CareerEnd with { Height = _sheet.Height }, MomentSize.Boss => BossEnd, _ => SongEnd };
        var (top, height) = (layout.Top, layout.Height);

        if (moment.Size == MomentSize.Career) _sheet.Fill(new Rect(0f, 0f, width, height), new Color(0f, 0f, 0f, 0.6f));
        else
        {
            if (!moment.Passed) _sheet.Fill(new Rect(0f, 0f, width, _sheet.Height), new Color(0f, 0f, 0f, 0.35f));
            var band = height + (moment.Tips > 0 && moment.Size == MomentSize.Song ? 44f : 0f); // there is no room for one more line in a small one
            _sheet.Fill(new Rect(0f, top, width, band), new Color(0.005f, 0.008f, 0.02f, layout.Darkness));
            if (layout.Edge is { } edge)
            {
                _sheet.Fill(new Rect(0f, top, width, 4f), edge);
                _sheet.Fill(new Rect(0f, top + band - 4f, width, 4f), edge);
            }
        }

        var titleMiddle = top + height * layout.Title;
        if (moment.Passed) DrawSignal(titleMiddle, height * 0.70f, age, layout.SignalStrength);
        else DrawLostSignal(top + height * 0.65f, age);

        // The words land a little too big and settle, so for a moment they can be wider than the screen.
        var lines = moment.TitleLines.Select(line => line.ToUpperInvariant()).ToList();
        var fits = Math.Min(1f, (width - 160f) / lines.Max(line => _sheet.Measure(line, Typeface.Title, layout.TitleSize).x));
        var size = layout.TitleSize * fits * (1f + 0.25f * Math.Max(0f, 1f - age / 0.18f));
        for (var i = 0; i < lines.Count; i++)
        {
            var middle = titleMiddle + (i - (lines.Count - 1) / 2f) * size * 0.88f;
            _sheet.Text(new Rect(-width / 2f, middle - 100f, width * 2f, 200f), lines[i], Typeface.Title, (int)size, Color.white, TextAnchor.MiddleCenter);
        }

        DrawDetail(moment, top + height * layout.Detail, Math.Clamp((age - (float)EndMoment.DetailAfter(moment.Size)) / 0.25f, 0f, 1f));
        _sheet.End();
    }

    /// <summary>What a boss leads to is a reward, so it gets big letters as well.</summary>
    private void DrawDetail(EndMoment moment, float middle, float strength)
    {
        var area = new Rect(80f, middle - 50f, _sheet.Width - 160f, 100f);
        if (moment.Size == MomentSize.Song) _sheet.Text(area, moment.Detail, Typeface.Body, 46, moment.Passed ? Colors.Blue : Colors.Text, TextAnchor.MiddleCenter);
        else
        {
            // There is no band behind the last one, so this makes a soft shadow.
            if (moment.Size == MomentSize.Career) for (var i = 0; i < 8; i++) _sheet.Fill(new Rect(0f, middle - 48f - i * 9f, _sheet.Width, 90f + i * 18f), new Color(0f, 0f, 0f, 0.14f * strength));
            _sheet.Text(area, moment.Detail.ToUpperInvariant(), Typeface.Title, 84, new Color(Colors.Orange.r, Colors.Orange.g, Colors.Orange.b, strength), TextAnchor.MiddleCenter);
        }

        if (moment.Tips > 0) _sheet.Text(new Rect(area.x, middle + (moment.Size == MomentSize.Song ? 30f : 42f), area.width, 48f), Tips.Added(moment.Tips), Typeface.Body, 36, PageParts.Faded(Colors.Text, strength), TextAnchor.MiddleCenter);
    }

    private void DrawSignal(float middle, float height, float age, float strength) =>
        Signal.Draw(_sheet, new Rect(0f, middle - height / 2f, _sheet.Width, height), Bars, 4f, (_, place) => PageParts.Faded(Signal.ColorAt(place), strength), age);

    /// <summary>It dies away, comes back for an instant, and then leaves a flat line under the words.</summary>
    private void DrawLostSignal(float middle, float age)
    {
        var loudness = (float)Synth.Dying(age);
        _sheet.Fill(new Rect(0f, middle - 2.5f, _sheet.Width, 5f), Colors.Red);
        var height = Math.Max(5f, loudness * 200f); // no higher than the flat line, once it is quiet
        Signal.Draw(_sheet, new Rect(0f, middle - height / 2f, _sheet.Width, height), Bars, 5f, (_, _) => PageParts.Faded(Colors.Red, 0.55f), age);
    }

    /// <summary>The numbers of one kind of ending.</summary>
    /// <param name="Title">Where the middle of the words is, as a part of the height.</param>
    /// <param name="Detail">The same for the line below them.</param>
    private sealed record Layout(float Top, float Height, float Title, int TitleSize, float SignalStrength, float Detail, float Darkness, Color? Edge);
}
