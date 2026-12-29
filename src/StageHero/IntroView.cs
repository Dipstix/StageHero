using StageHero.Careers;
using StageHero.Look;
using StageHero.Play;
using UnityEngine;

namespace StageHero;

/// <summary>Introduces the boss before the song, like in a film: black bars, the boss on stage, and who they are and what they do.</summary>
internal sealed class IntroView
{
    private const float Bar = 118f;
    private const float Left = 110f;
    private const float NameSize = 190f;

    private readonly Sheet _sheet = new("boss intro", 29500);
    private readonly HudCurtain _curtain = new();

    public void Update(SongPlayer player)
    {
        // In a pause the game's own menu is up, which is on what is hidden here.
        if (player.IntroAge is not { } age || player.Intro.Card is not { } card || player.IsPaused)
        {
            Hide();
            return;
        }

        _curtain.Close(player);
        _sheet.Begin();
        Draw(card, (float)age);
        _sheet.End();
    }

    public void Hide()
    {
        _curtain.Open();
        _sheet.Hide();
    }

    private void Draw(IntroCard card, float age)
    {
        var (width, height) = (_sheet.Width, _sheet.Height);
        var end = (float)BossIntro.Seconds;
        var open = Ease(Math.Min(age / 0.5f, (end - age) / 0.35f));
        _sheet.Fill(new Rect(0f, 0f, width, Bar * open), Color.black);
        _sheet.Fill(new Rect(0f, height - Bar * open, width, Bar * open + 1f), Color.black);
        var strength = Ease((end - age) / 0.3f);
        if (age > 0.6f)
        {
            _sheet.Icon(width - 176f, height - Bar / 2f - 24f, 48f, Icon.Green, PageParts.Faded(Color.white, open));
            _sheet.Text(new Rect(width - 118f, height - Bar, 100f, Bar), "SKIP", Typeface.Title, 38, PageParts.Faded(Colors.Text, open));
        }

        var since = age - (float)BossIntro.NameAt;
        if (since < 0f) return;

        // A shadow from the left, so that the words can be read over any stage.
        const int Steps = 24;
        for (var i = 0; i < Steps; i++) _sheet.Fill(new Rect(0f, Bar, width * 0.62f * (i + 1) / Steps, height - 2f * Bar), new Color(0f, 0f, 0f, 0.055f * strength * Ease(since / 0.2f)));

        var name = card.Boss.ToUpperInvariant();
        var fits = Math.Min(1f, (width * 0.54f - Left) / _sheet.Measure(name, Typeface.Title, (int)NameSize).x);
        var size = NameSize * fits * (1f + 0.3f * Math.Max(0f, 1f - since / 0.18f)); // it lands a little too big and settles
        const float NameMiddle = 560f;
        Signal.Draw(_sheet, new Rect(0f, NameMiddle - 120f, width * 0.66f, 240f), 44, 4f, (_, place) => PageParts.Faded(Signal.ColorAt(place), 0.22f * strength * (1f - place)), since);
        _sheet.Text(new Rect(Left, NameMiddle - 190f, width, 60f), card.Place.ToUpperInvariant(), Typeface.Title, 46, PageParts.Faded(Colors.Orange, strength));
        _sheet.Text(new Rect(Left + 6f, NameMiddle - 113f, width, 240f), name, Typeface.Title, (int)size, new Color(0f, 0f, 0f, 0.75f * strength)); // over a bright sign
        _sheet.Text(new Rect(Left, NameMiddle - 120f, width, 240f), name, Typeface.Title, (int)size, PageParts.Faded(Color.white, strength));

        var line = strength * Ease((age - (float)BossIntro.LineAt) / 0.3f);
        _sheet.Text(new Rect(Left, NameMiddle + 104f, width * 0.6f, 60f), card.Line, Typeface.Body, 42, PageParts.Faded(Colors.Text, line));

        var rule = Ease((age - (float)BossIntro.RuleAt) / 0.3f);
        if (rule <= 0f) return;
        var box = new Rect(Left - 40f * (1f - rule), NameMiddle + 196f, Math.Max(_sheet.Measure(card.Rule, Typeface.Body, 34).x, 420f) + 56f, 126f);
        _sheet.Fill(box, new Color(0.005f, 0.008f, 0.02f, 0.94f * rule * strength));
        _sheet.Fill(new Rect(box.x, box.y, 6f, box.height), PageParts.Faded(Colors.Orange, rule * strength));
        _sheet.Text(new Rect(box.x + 28f, box.y + 8f, box.width, 60f), card.RuleName.ToUpperInvariant(), Typeface.Title, 50, PageParts.Faded(Colors.Orange, rule * strength));
        _sheet.Text(new Rect(box.x + 28f, box.y + 66f, box.width, 48f), card.Rule, Typeface.Body, 34, PageParts.Faded(Color.white, rule * strength));
    }

    private static float Ease(float part) => Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(part));
}
