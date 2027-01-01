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

    private static readonly Color DarkGold = new(0.93f, 0.50f, 0.07f), LightGold = new(1f, 0.83f, 0.36f), DarkBlue = new(0.05f, 0.33f, 0.86f), LightBlue = new(0.32f, 0.80f, 1f);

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
        _sheet.Begin(strength: Math.Clamp(Math.Min(age / 0.15f, ((float)moment.Seconds - age) / (float)Finale.FadeSeconds), 0f, 1f));
        var width = _sheet.Width;
        var layout = !moment.Passed ? Lost : moment.Size switch { MomentSize.Career => CareerEnd with { Height = _sheet.Height }, MomentSize.Boss => BossEnd, _ => SongEnd };
        var (top, height) = (layout.Top, layout.Height);

        if (moment.Size == MomentSize.Career) _sheet.Fill(new Rect(0f, 0f, width, height), new Color(0f, 0f, 0f, 0.6f));
        else
        {
            if (!moment.Passed) _sheet.Fill(new Rect(0f, 0f, width, _sheet.Height), new Color(0f, 0f, 0f, 0.35f));
            var band = height + StarRoom(moment) + (moment.Extra is null ? 0f : 58f); // one more line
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

        if (moment.Stars is { } stars) DrawStars(moment, stars, moment.Size switch { MomentSize.Career => top + height * 0.69f, MomentSize.Boss => 716f, _ => 556f }, age);
        DrawDetail(moment, top + height * layout.Detail + StarRoom(moment), age, Math.Clamp((age - (float)EndMoment.DetailAfter(moment.Size)) / 0.25f, 0f, 1f));
        _sheet.End();
    }

    /// <summary>How much further down everything below the stars is. The end of a career has room for them as it is.</summary>
    private static float StarRoom(EndMoment moment) => moment.Stars is null ? 0f : moment.Size switch { MomentSize.Career => 0f, MomentSize.Boss => 98f, _ => 82f };

    /// <summary>They come down one after another, each from closer to the eye, and sparks fly where they land. The places are there from the start, so nobody has to count.</summary>
    private void DrawStars(EndMoment moment, int stars, float middle, float age)
    {
        const int most = EndSteps.MostStars;
        const float landing = (float)EndSteps.LandSeconds;
        var size = moment.Size switch { MomentSize.Career => 104f, MomentSize.Boss => 92f, _ => 80f };
        var pitch = size * 1.2f;
        var sign = moment.IsFullCombo ? new Vector2(size * 3.5f, size * 0.84f) : Vector2.zero; // it is next to them, and together they are in the middle
        var gap = size * 0.4f;
        var row = _sheet.Width / 2f - (moment.IsFullCombo ? (sign.x + gap) / 2f : 0f);
        var there = Math.Clamp((age - (float)EndSteps.StarAt(moment.Size, 0) + 0.25f) / 0.2f, 0f, 1f);
        var isGold = moment.IsFullCombo && age >= (float)EndSteps.FullComboAt(moment) + landing; // from when the sign lands. Five stars without it stay blue
        var full = isGold ? age - (float)EndSteps.FullComboAt(moment) - landing : stars >= most ? age - (float)EndSteps.StarAt(moment.Size, most - 1) - landing : -1f;
        for (var i = 0; i < most; i++)
        {
            var center = new Vector2(row + (i - (most - 1) / 2f) * pitch, middle);
            var fell = (age - (float)EndSteps.StarAt(moment.Size, i)) / landing;
            if (i >= stars || fell < 1f) Star(center, size, Icon.StarMissing, there);
            if (i >= stars || fell <= 0f) continue;

            var closer = 1f + 1.3f * Math.Max(0f, 1f - fell);
            if (full >= 0f) closer += 0.22f * Math.Max(0f, 1f - full / 0.35f); // and all of them jump once
            Star(center, size * closer, isGold ? Icon.StarFull : Icon.Star, Math.Min(1f, fell));
            PageParts.Sparks(_sheet, center, size, (age - (float)EndSteps.StarAt(moment.Size, i) - landing) / 0.32f, i);
        }

        if (moment.IsFullCombo) DrawFullCombo(new Vector2(row + most * pitch / 2f + gap + sign.x / 2f, middle), sign, age - (float)EndSteps.FullComboAt(moment));

        void Star(Vector2 center, float wide, Icon icon, float strength)
        {
            // The missing ones of the game are too dark for a dark band. It has the golden ones only on its pages.
            if (icon != Icon.StarMissing && GameLook.Get(icon) != null) _sheet.Icon(center.x - wide / 2f, center.y - wide / 2f, wide, icon, new Color(1f, 1f, 1f, strength));
            else
            {
                var (dark, light) = icon switch { Icon.StarFull => (DarkGold, LightGold), Icon.Star => (DarkBlue, LightBlue), _ => (PageParts.Faded(Colors.Faint, 0.35f), PageParts.Faded(Colors.Faint, 0.25f)) };
                _sheet.Star(new Rect(center.x - wide / 2f, center.y - wide / 2f, wide, wide), PageParts.Faded(dark, strength), PageParts.Faded(light, strength));
            }
        }
    }

    /// <summary>A golden sign that lands like a star.</summary>
    private void DrawFullCombo(Vector2 center, Vector2 size, float age)
    {
        var fell = age / (float)EndSteps.LandSeconds;
        if (fell <= 0f) return;
        var closer = 1f + 0.9f * Math.Max(0f, 1f - fell);
        PageParts.FullCombo(_sheet, new Rect(center.x - size.x * closer / 2f, center.y - size.y * closer / 2f, size.x * closer, size.y * closer), "FULL COMBO", Math.Min(1f, fell));
        for (var i = -1; i <= 1; i++) PageParts.Sparks(_sheet, center + new Vector2(i * size.x * 0.36f, 0f), size.y, (age - (float)EndSteps.LandSeconds) / 0.32f, i + 7);
    }

    /// <summary>What a boss leads to is a reward, so it gets big letters as well.</summary>
    private void DrawDetail(EndMoment moment, float middle, float age, float strength)
    {
        var area = new Rect(80f, middle - 50f, _sheet.Width - 160f, 100f);
        if (moment.Size == MomentSize.Song) _sheet.Text(area, moment.Detail, Typeface.Body, 46, moment.Passed ? Colors.Blue : Colors.Text, TextAnchor.MiddleCenter);
        else
        {
            // There is no band behind the last one, so this makes a soft shadow.
            if (moment.Size == MomentSize.Career) for (var i = 0; i < 8; i++) _sheet.Fill(new Rect(0f, middle - 48f - i * 9f, _sheet.Width, (moment.Extra is null ? 90f : 148f) + i * 18f), new Color(0f, 0f, 0f, 0.14f * strength));
            _sheet.Text(area, moment.Detail.ToUpperInvariant(), Typeface.Title, 84, new Color(Colors.Orange.r, Colors.Orange.g, Colors.Orange.b, strength), TextAnchor.MiddleCenter);
        }

        if (moment.Extra is not { } extra) return;

        // The money is counted up from the left end of where the whole line will be, so that it does not wander.
        var counted = EndSteps.TipsNow(moment, age);
        var line = counted >= moment.Tips ? extra : counted > 0 ? $"+{Tips.Money(counted)}" : "";
        var width = _sheet.Measure(extra, Typeface.Body, 40).x;
        var comes = Math.Clamp((age - (float)EndSteps.TipsAt(moment)) / 0.2f, 0f, 1f);
        _sheet.Text(new Rect((_sheet.Width - width) / 2f, middle + (moment.Size == MomentSize.Song ? 40f : 52f), width + 40f, 48f), line, Typeface.Body, 40, PageParts.Faded(Colors.Text, comes));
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
