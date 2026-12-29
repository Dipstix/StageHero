using StageHero.Guitar;
using StageHero.Look;
using UnityEngine;

namespace StageHero;

/// <summary>Draws the guitar test and feeds it input. <see cref="GuitarTest"/> makes the decisions.</summary>
internal sealed class GuitarPanel
{
    private const float Width = 860f;
    private const float Height = 500f;
    private const float Padding = 32f;
    private const float Gap = 12f;
    private const float BoxHeight = 64f;

    private static readonly (GuitarControls Control, string Name, Color Color)[] Frets =
    {
        (GuitarControls.Green, "Green", new Color(0.10f, 0.72f, 0.25f)),
        (GuitarControls.Red, "Red", new Color(0.86f, 0.17f, 0.17f)),
        (GuitarControls.Yellow, "Yellow", new Color(0.92f, 0.80f, 0.12f)),
        (GuitarControls.Blue, "Blue", new Color(0.13f, 0.45f, 0.85f)),
        (GuitarControls.Orange, "Orange", new Color(0.95f, 0.53f, 0.10f)),
    };

    private static readonly (GuitarControls Control, string Name)[] OtherControls =
    {
        (GuitarControls.StrumUp, "Strum up"), (GuitarControls.StrumDown, "Strum down"), (GuitarControls.Whammy, "Whammy"), (GuitarControls.Tilt, "Tilt"),
    };

    private readonly GuitarTest _test;
    private readonly Hotkey _toggleKey;
    private readonly Sheet _sheet = new("guitar test", 30001);
    private bool _isOff;
    private (GuitarControls Missing, string Text) _instruction = (GuitarControls.None, "");

    public GuitarPanel(Hotkey toggleKey, bool showOnStart)
    {
        _toggleKey = toggleKey;
        _test = new GuitarTest(showOnStart, Time.unscaledTimeAsDouble, Plugin.Logger.LogInfo);
    }

    public bool Visible => _test.Visible;

    public void Toggle(double now)
    {
        if (!_isOff) _test.Toggle(now);
    }

    public void Update(double now)
    {
        if (_toggleKey.WasPressed) _test.Toggle(now);

        _test.SetInSong(GameScenes.InSong);

        if (GuitarReader.Current is { } guitar)
        {
            if (guitar.deviceId != _test.GuitarId) _test.UseGuitar(guitar.deviceId, guitar.displayName, guitar.layout, now);
            if (_test.Visible && GuitarReader.TryRead(guitar, out var reading)) _test.Add(reading, now);
        }
        else
        {
            _test.NoGuitar();
        }

        _test.Tick(now);
        if (_test.Visible) Draw();
        else _sheet.Hide();
    }

    /// <summary>The game is closing.</summary>
    public void Quit() => _test.LogMissing();

    /// <summary>Takes the test off the screen for good.</summary>
    public void Release()
    {
        _isOff = true;
        if (_test.Visible) _test.Toggle(0);
        _sheet.Hide();
    }

    private void Draw()
    {
        _sheet.Begin();
        var inMenu = GameScenes.InMenu;
        if (inMenu) _sheet.Fill(new Rect(0f, 0f, _sheet.Width, _sheet.Height), new Color(0f, 0f, 0f, 0.65f));

        // Only the menus stop for the test. In a song it stays out of the way of the notes.
        var box = new Rect(inMenu ? (_sheet.Width - Width) / 2f : 24f, inMenu ? (_sheet.Height - Height) / 2f : 24f, Width, Height);
        var left = box.x + Padding;
        _sheet.Box(box, new Color(0.006f, 0.008f, 0.02f), new Color(1f, 1f, 1f, 0.35f));
        _sheet.Fill(new Rect(left, box.y + 30f, 8f, 44f), Colors.Blue);
        _sheet.Text(new Rect(left + 24f, box.y + 28f, 400f, 52f), "GUITAR TEST", Typeface.Title, 50, Color.white);
        _sheet.Text(new Rect(box.x + 330f, box.y + 28f, Width - 330f - Padding, 52f), _test.GuitarName, Typeface.Body, 24, Colors.Dim, TextAnchor.MiddleRight);

        if (_test.GuitarId is null)
        {
            _sheet.Text(new Rect(left, box.y + 120f, Width - 2f * Padding, 44f), "No guitar found. Plug yours in or switch it on.", Typeface.Body, 30, Colors.Text);
            _sheet.Text(new Rect(left, box.y + 180f, Width - 2f * Padding, 130f),
                "Already on? The game may see it as another kind of controller. BepInEx\\LogOutput.log in the game folder lists what it sees.", Typeface.Body, 26, Colors.Dim, TextAnchor.UpperLeft, wrap: true);
        }
        else
        {
            const float room = Width - 2f * Padding;
            const float fretWidth = (room - 4f * Gap) / 5f;
            for (var i = 0; i < Frets.Length; i++)
            {
                var (control, name, color) = Frets[i];
                DrawControl(new Rect(left + i * (fretWidth + Gap), box.y + 112f, fretWidth, BoxHeight), control, name, color);
            }

            const float otherWidth = (room - Gap) / 2f;
            for (var i = 0; i < OtherControls.Length; i++)
            {
                var (control, name) = OtherControls[i];
                DrawControl(new Rect(left + i % 2 * (otherWidth + Gap), box.y + 196f + i / 2 * (BoxHeight + Gap), otherWidth, BoxHeight), control, name, Colors.Text);
            }

            _sheet.Text(new Rect(left, box.y + 358f, room, 50f), Instruction(), Typeface.Body, 30, Colors.Text);
        }

        var bottom = box.y + Height - 78f;
        if (_test.HidesSoon) _sheet.Text(new Rect(left, bottom, 600f, 50f), "Closes in a few seconds", Typeface.Hint, 26, Colors.Text);
        else if (inMenu && _test.GuitarId is not null)
        {
            var start = new Rect(left, bottom + 6f, 86f, 38f);
            _sheet.Box(start, Colors.Row, Colors.Dim);
            _sheet.Text(start, "START", Typeface.Hint, 20, Colors.Text, TextAnchor.MiddleCenter);
            _sheet.Text(new Rect(start.xMax + 14f, bottom, 500f, 50f), "Close", Typeface.Hint, 26, Colors.Text);
        }
        else if (_toggleKey.Name is { } key) _sheet.Text(new Rect(left, bottom, 600f, 50f), $"{key} on the keyboard closes this", Typeface.Hint, 26, Colors.Text);

        _sheet.End();
    }

    private string Instruction()
    {
        var missing = _test.Missing;
        if (_instruction.Text == "" || _instruction.Missing != missing)
        {
            var few = System.Numerics.BitOperations.PopCount((uint)missing) <= 2; // more would not fit on the line
            _instruction = (missing, missing == GuitarControls.None ? "All nine controls work."
                : few ? $"Still to try: {GuitarControlNames.List(missing)}."
                : "Try each control until it has a tick.");
        }

        return _instruction.Text;
    }

    /// <summary>A control starts as an outline, lights up while it is used, and keeps a tick once it has worked.</summary>
    private void DrawControl(Rect box, GuitarControls control, string name, Color color)
    {
        var held = _test.Reading.Held.HasFlag(control);
        var seen = _test.Seen.HasFlag(control);
        _sheet.Box(box, held ? color : seen ? new Color(color.r, color.g, color.b, 0.20f) : Colors.Row, held || seen ? color : new Color(color.r, color.g, color.b, 0.30f));
        if (seen) _sheet.Icon(box.x + 12f, box.y + 17f, 30f, Icon.Tick, held ? Color.black : Color.white);
        _sheet.Text(new Rect(box.x + (seen ? 26f : 0f), box.y, box.width - (seen ? 26f : 0f), box.height), name, Typeface.Body, 26, held ? Color.black : Colors.Text, TextAnchor.MiddleCenter);
    }
}
