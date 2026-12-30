using StageHero.Looks;

namespace StageHero.Shop;

/// <summary>
/// Paints a piece of a highway as the player sees it, with notes of all five colours coming closer. It is worked out point by point
/// and not by the game, so it can be done on any thread, and the art of the looks is all that it needs.
/// </summary>
public static class LaneFrame
{
    public const int Width = 960;
    public const int Height = 384;

    /// <summary>The usual lane. The game's own picture of that is not ours to show, so this is only as dark as that.</summary>
    private const int Plain = 30;

    // In the measure of the highway, in which a fret is 1 wide.
    private const double HalfLane = LaneArt.HalfWidth;
    private const double HalfRail = 2.65;
    private const double NoteSize = 0.44; // from its middle to its edge
    private const double NoteHeight = 0.17;
    private const double Speed = 1.1; // a second

    // The lane has straight sides. At the far end it is half as wide as at the near one, so the eye is as far away as the piece is long.
    private const double Near = 0.86 * Width / (2 * HalfLane); // how many points a fret is wide
    private const double Far = Near / 2;
    private const double Long = 7;

    private const double FadesFrom = 0.72, IsGoneAt = 0.94;

    /// <summary>How far along each note is. They come round again after the length of the piece.</summary>
    private static readonly (int Fret, double Along)[] Notes = { (0, 0.6), (2, 1.8), (4, 3), (1, 4.2), (3, 5.4) };

    private static readonly (byte, byte, byte)[] Frets = { (50, 190, 80), (222, 52, 48), (240, 205, 50), (58, 120, 235), (240, 140, 32) };

    /// <summary>The game gives all notes the same colour while Stage Power is on.</summary>
    private static readonly (byte, byte, byte) InPower = (255, 176, 58);

    private static readonly double[] ToLight = Enumerable.Range(0, 256).Select(value => LaneArt.ToLight(value)).ToArray();
    private static readonly byte[] FromLight = Enumerable.Range(0, 1 << 14).Select(light => (byte)Math.Round(LaneArt.FromLight(light / (double)((1 << 14) - 1)))).ToArray();

    /// <param name="light">The light of Stage Power on the lane, or null while it is off.</param>
    /// <param name="note">See <see cref="LookArt.Note"/>. Null is the usual note.</param>
    /// <param name="pixels">Gets red, green, blue and alpha of each point, with the lowest row first.</param>
    public static void Draw(Floor? floor, LightLine? light, Func<int, double, double, (byte Red, byte Green, byte Blue)>? note, double seconds, byte[] pixels)
    {
        var moved = seconds * Speed;
        for (var row = 0; row < Height; row++) DrawRow(floor, light, moved, row, pixels);
        foreach (var (fret, away) in Notes.Select(each => (each.Fret, Away: Around(each.Along - moved + 0.7, Long) - 0.7)).OrderByDescending(each => each.Away))
        {
            var color = light is null ? Frets[fret] : InPower;
            var number = light is null ? fret : NoteArt.PowerColor;
            DrawNote(fret, away, (x, y) => note?.Invoke(number, x, y) ?? UsualNote(color, x, y), pixels);
        }

        for (var (row, at) = (0, 3); row < Height; row++)
        {
            var strength = Math.Clamp((IsGoneAt - (row + 0.5) / Height) / (IsGoneAt - FadesFrom), 0, 1);
            for (var column = 0; column < Width; column++, at += 4) pixels[at] = (byte)(pixels[at] * strength);
        }
    }

    /// <summary>How many points a fret is wide in a row.</summary>
    private static double ScaleAt(double row) => Near + (Far - Near) * row / Height;

    /// <summary>How far along the lane a row is.</summary>
    private static double AwayAt(double row) => Long * (Near / ScaleAt(row) - 1);

    private static double RowAt(double away) => 2 * Height * away / (Long + away);

    private static void DrawRow(Floor? floor, LightLine? light, double moved, int row, byte[] pixels)
    {
        var scale = ScaleAt(row + 0.5);
        var away = AwayAt(row + 0.5);
        var line = floor is null ? null : new FloorLine(floor, away + moved, AwayAt(row + 1) - AwayAt(row));
        Span<double> places = stackalloc double[Width];
        for (var i = 0; i < Width; i++) places[i] = (i + 0.5 - Width / 2.0) / scale;
        Span<Glow> glows = light is null ? default : new Glow[Width];
        light?.Invoke(away, places, glows);
        for (var (column, at) = (0, row * Width * 4); column < Width; column++, at += 4)
        {
            var across = places[column];
            var side = Math.Abs(across);
            var cover = Math.Clamp((HalfRail - side) * scale + 0.5, 0, 1);
            pixels[at + 3] = (byte)(255 * cover);
            if (cover <= 0) continue;

            if (side > HalfLane) (pixels[at], pixels[at + 1], pixels[at + 2]) = (74, 77, 86);
            else
            {
                var (r, g, b) = line?.At(across) ?? (Plain, Plain, Plain);
                if (light is not null)
                {
                    var (color, part) = glows[column];
                    (r, g, b) = (Lit(r, color.Red, part), Lit(g, color.Green, part), Lit(b, color.Blue, part));
                }

                (pixels[at], pixels[at + 1], pixels[at + 2]) = ((byte)r, (byte)g, (byte)b);
            }

            var toString = Math.Abs(across - Math.Clamp(Math.Round(across), -2, 2));
            if (side <= HalfLane) Cover(pixels, at, (120, 124, 134), 0.4 * Math.Clamp((0.022 - toString) * scale + 0.5, 0, 1));
        }
    }

    /// <summary>A disc that lies on the lane, a little above it.</summary>
    private static void DrawNote(int fret, double away, Func<double, double, (byte Red, byte Green, byte Blue)> top, byte[] pixels)
    {
        var middle = RowAt(away);
        var scale = ScaleAt(middle);
        var wide = NoteSize * scale;
        var high = (RowAt(away + NoteSize) - RowAt(away - NoteSize)) / 2;
        var lift = NoteHeight * scale;
        var center = Width / 2.0 + (fret - 2) * scale;
        for (var row = Math.Max(0, (int)(middle - high - 3)); row < Math.Min(Height, middle + high + lift + 3); row++)
        for (var column = Math.Max(0, (int)(center - wide - 3)); column < Math.Min(Width, center + wide + 3); column++)
        {
            var at = (row * Width + column) * 4;
            var (x, up) = ((column + 0.5 - center) / wide, row + 0.5 - middle);
            var y = (up - lift) / high;
            Cover(pixels, at, (14, 14, 18), Inside(x, (up - Math.Clamp(up, 0, lift)) / high)); // its side, down to the lane
            if (Inside(x, y) is > 0 and var part) Cover(pixels, at, top(x, y), part);
        }

        double Inside(double x, double y)
        {
            var from = Math.Sqrt(x * x + y * y);
            return Math.Clamp((1 - from) * high + 0.5, 0, 1);
        }
    }

    /// <summary>A dark edge, the colour, and a light cap in the middle.</summary>
    private static (byte, byte, byte) UsualNote((byte Red, byte Green, byte Blue) color, double x, double y)
    {
        var from = Math.Sqrt(x * x + y * y);
        var ring = Smooth(0.94, 0.86, from);
        var cap = Smooth(0.46, 0.38, from);
        var shine = 0.82 + 0.22 * y;
        return (Part(color.Red), Part(color.Green), Part(color.Blue));

        byte Part(byte value)
        {
            var body = 24 + (Math.Min(255, value * shine) - 24) * ring;
            return (byte)(body + (236 + 14 * y - body) * cap);
        }
    }

    private static double Smooth(double none, double all, double value) => Math.Clamp((value - none) / (all - none), 0, 1);

    private static void Cover(byte[] pixels, int at, (byte Red, byte Green, byte Blue) color, double part)
    {
        if (part <= 0) return;
        pixels[at] = (byte)(pixels[at] + (color.Red - pixels[at]) * part);
        pixels[at + 1] = (byte)(pixels[at + 1] + (color.Green - pixels[at + 1]) * part);
        pixels[at + 2] = (byte)(pixels[at + 2] + (color.Blue - pixels[at + 2]) * part);
        pixels[at + 3] = (byte)(pixels[at + 3] + (255 - pixels[at + 3]) * part);
    }

    /// <summary>The same as <see cref="Glow.On"/>, but quick enough to do it for every point.</summary>
    private static int Lit(int under, double over, double part) => FromLight[(int)((ToLight[under] * (1 - part) + ToLight[(int)(Math.Clamp(over, 0, 255) + 0.5)] * part) * (FromLight.Length - 1) + 0.5)];

    private static double Around(double value, double length) => value - length * Math.Floor(value / length);

    /// <summary>One line across a floor. Far away, where many rows of its picture fall on one line, it reads a smaller copy.</summary>
    private sealed class FloorLine
    {
        private readonly byte[] _bytes;
        private readonly int _width, _low, _high;
        private readonly double _part, _first, _perMeasure;

        public FloorLine(Floor floor, double along, double tall)
        {
            var (width, height, from) = (floor.Pixels.Width, floor.Pixels.Height, 0);
            var full = floor.Pixels.Width;
            for (var copy = 1; copy < floor.Pixels.Copies && tall / floor.Length * height > 1.5 && width > 1 && height > 1; copy++) (from, width, height) = (from + width * height * 4, width / 2, height / 2);
            var row = Around(along / floor.Length, 1) * height - 0.5;
            var lower = (int)Math.Floor(row);
            _bytes = floor.Pixels.Bytes;
            _width = width;
            _part = row - lower;
            (_low, _high) = (from + (lower + height) % height * width * 4, from + (lower + 1) % height * width * 4);
            _first = floor.AcrossAt(0);
            _perMeasure = (full - 1) / (floor.AcrossAt(full - 1) - _first) * width / full;
        }

        public (int Red, int Green, int Blue) At(double across)
        {
            var place = Math.Clamp((across - _first) * _perMeasure, 0, _width - 1.001);
            var left = (int)place;
            var part = place - left;
            var (low, high) = (_low + left * 4, _high + left * 4);
            return (Mix(0), Mix(1), Mix(2));

            int Mix(int color)
            {
                var below = _bytes[low + color] + (_bytes[low + 4 + color] - _bytes[low + color]) * part;
                var above = _bytes[high + color] + (_bytes[high + 4 + color] - _bytes[high + color]) * part;
                return (int)(below + (above - below) * _part + 0.5);
            }
        }
    }
}
