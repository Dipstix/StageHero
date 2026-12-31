using StageHero.Careers;
using StageHero.Look;
using UnityEngine;

namespace StageHero;

/// <summary>A short message to the player, at the top of the screen unless the campaign page is open and shows it itself.</summary>
internal sealed class Notice : INotice
{
    private const float MaxWidth = 900f;
    private const int TextSize = 28;

    private readonly Sheet _sheet = new("message", 30002);
    private double _seconds;
    private double? _until;
    private readonly List<(string Text, Tone Tone, double Seconds)> _next = new();

    /// <summary>The message, or an empty text.</summary>
    public string Text { get; private set; } = "";

    public Tone Tone { get; private set; }

    public void Show(string text, Tone tone, double seconds = 6)
    {
        Text = text;
        Tone = tone;
        _seconds = seconds;
        _until = null;
    }

    /// <summary>What was up already comes back after this one.</summary>
    public void ShowFirst(string text, Tone tone, double seconds = 6)
    {
        if (Text != "") _next.Insert(0, (Text, Tone, _seconds));
        Show(text, tone, seconds);
    }

    /// <summary>Shows this when nothing else is up any more.</summary>
    public void ShowLater(string text, Tone tone, double seconds = 6)
    {
        if (Text == "") Show(text, tone, seconds);
        else _next.Add((text, tone, seconds));
    }

    public void Clear()
    {
        Text = "";
        if (_next.Count == 0) return;
        var (text, tone, seconds) = _next[0];
        _next.RemoveAt(0);
        Show(text, tone, seconds);
    }

    /// <summary>Also what was still to come.</summary>
    public void Forget()
    {
        _next.Clear();
        Clear();
    }

    /// <summary>Gets the message to put on screen. Its time starts now, so one from before the menu appeared is not missed.</summary>
    public string Read()
    {
        var now = Time.unscaledTimeAsDouble;
        _until ??= now + _seconds;
        if (now < _until) return Text;
        Clear();
        if (Text != "") _until = now + _seconds;
        return Text;
    }

    /// <summary>Good news is blue with a star, and only real problems are orange.</summary>
    public static (Color Fill, Color Edge, Icon Icon) Look(Tone tone) => tone switch
    {
        Tone.Good => (new(0.03f, 0.08f, 0.22f, 0.97f), Colors.Blue, Icon.Star),
        Tone.Problem => (new(0.16f, 0.09f, 0.015f, 0.97f), Colors.Orange, Icon.Alert),
        _ => (new(0.05f, 0.055f, 0.075f, 0.97f), Colors.Dim, Icon.Music),
    };

    /// <summary>Draws the message, or else the hint.</summary>
    public void Draw(string hint = "")
    {
        var text = Read();
        var look = Look(text == "" ? Tone.Plain : Tone);
        if (text == "") text = hint;
        if (text == "")
        {
            _sheet.Hide();
            return;
        }

        const float side = 24f, icon = 40f;
        var room = GameLook.Get(look.Icon) == null ? 0f : icon + side; // the game loads its icons after its sound
        _sheet.Begin();
        var size = _sheet.Measure(text, Typeface.Body, TextSize, MaxWidth);
        var box = new Rect(0f, 28f, size.x + room + 2f * side, Math.Max(size.y, icon) + 32f);
        box.x = (_sheet.Width - box.width) / 2f;
        _sheet.Box(box, look.Fill, look.Edge);
        _sheet.Icon(box.x + side, box.y + (box.height - icon) / 2f, icon, look.Icon);
        _sheet.Text(new Rect(box.x + room + side, box.y, size.x + side, box.height), text, Typeface.Body, TextSize, Colors.Text, wrap: true);
        _sheet.End();
    }

    public void Hide() => _sheet.Hide();
}
