namespace StageHero.Looks;

/// <summary>Light in one place, over whatever is there.</summary>
/// <param name="Strength">From 0 for nothing to 1 for only this colour.</param>
public readonly record struct Glow(Paint Color, double Strength)
{
    /// <summary>What a floor looks like under it. It is mixed as light, like the game does it.</summary>
    public Paint On(Paint floor)
    {
        var (color, part) = (Color, Strength);
        return new Paint(Mix(floor.Red, color.Red), Mix(floor.Green, color.Green), Mix(floor.Blue, color.Blue));

        double Mix(double under, double over) => LaneArt.FromLight(LaneArt.ToLight(under) * (1 - part) + LaneArt.ToLight(over) * part);
    }
}

/// <summary>Draws one line across the lane.</summary>
/// <param name="ahead">How far in front of the frets it is. Behind them, on the player's side, it is less than 0.</param>
/// <param name="across">The places on it, where 0 is the middle of the lane.</param>
/// <param name="line">The light in each of those places.</param>
internal delegate void PowerLine(double ahead, PowerMoment moment, ReadOnlySpan<double> across, Span<Glow> line);

/// <summary>
/// What our Stage Power looks put on the lane: moving light that lies over the floor and under the notes. All measures are those of the highway,
/// where a fret is 1 wide. It stays where it is while the lane moves on under it.
/// </summary>
public static class PowerArt
{
    /// <summary>The size of the picture. It is small, because it is drawn again for every frame.</summary>
    public const int Width = 128, Height = 512;

    /// <summary>The part of the lane that it covers: from below the screen to where the lane fades away.</summary>
    public const double From = -4, To = 30;

    public const double HalfWidth = 2.5;

    /// <summary>How far the frets reach, to the front and to the back.</summary>
    public const double FretRow = 0.5;

    private static readonly Dictionary<string, PowerLine> Lines = new()
    {
        ["power.signal"] = SignalBars.Draw,
        ["power.bluefire"] = StaticFire.Draw,
        ["power.feedback"] = FeedbackWave.Draw,
    };

    private static readonly double[] Across = Places(Width);

    /// <summary>The looks that have one.</summary>
    public static IEnumerable<string> Ids => Lines.Keys;

    /// <summary>The picture for the highway, as red, green, blue and alpha, with the line that is nearest to the player first. This can be done on any thread.</summary>
    /// <param name="pixels">Of <see cref="Width"/> by <see cref="Height"/>.</param>
    /// <param name="sparesFrets">Leaves out the row of the frets, for when nothing else keeps the light off them. The player reads their colours.</param>
    public static void Draw(string id, PowerMoment moment, byte[] pixels, bool sparesFrets = false)
    {
        Span<Glow> line = new Glow[Width];
        for (var (row, at) = (0, 0); row < Height; row++)
        {
            var ahead = From + (row + 0.5) / Height * (To - From);
            var part = sparesFrets ? Roughness.Step(FretRow, FretRow + 0.45, Math.Abs(ahead)) : 1;
            Lines[id](ahead, moment, Across, line);
            foreach (var glow in line)
            {
                (pixels[at], pixels[at + 1], pixels[at + 2], pixels[at + 3]) = (Byte(glow.Color.Red), Byte(glow.Color.Green), Byte(glow.Color.Blue), Byte(255 * glow.Strength * part));
                at += 4;
            }
        }
    }

    /// <summary>The light in all places of a line across the lane, which is a lot quicker than one by one.</summary>
    /// <param name="across">0 is the middle of the lane.</param>
    public static void DrawLine(string id, double ahead, PowerMoment moment, ReadOnlySpan<double> across, Span<Glow> line) => Lines[id](ahead, moment, across, line);

    /// <summary>The light in one place.</summary>
    public static Glow At(string id, double across, double ahead, PowerMoment moment)
    {
        Span<Glow> one = stackalloc Glow[1];
        Lines[id](ahead, moment, stackalloc[] { across }, one);
        return one[0];
    }

    /// <summary>
    /// A small picture to show in a list, that goes over one of <see cref="LaneArt.DrawSmall"/> in the same size: as seen from above, with the frets
    /// near its lower end, and see-through where there is no light.
    /// </summary>
    public static byte[] DrawSmall(string id, PowerMoment moment, int width = 128, int height = 512)
    {
        var (across, line, pixels) = (Places(width), new Glow[width], new byte[width * height * 4]);
        for (var (row, at) = (0, 0); row < height; row++)
        {
            Lines[id]((row + 0.5) * 2 * LaneArt.HalfWidth / width - 1, moment, across, line);
            foreach (var glow in line)
            {
                (pixels[at], pixels[at + 1], pixels[at + 2], pixels[at + 3]) = (Byte(glow.Color.Red), Byte(glow.Color.Green), Byte(glow.Color.Blue), Byte(255 * glow.Strength));
                at += 4;
            }
        }

        return pixels;
    }

    private static double[] Places(int count) => Enumerable.Range(0, count).Select(i => ((i + 0.5) / count * 2 - 1) * HalfWidth).ToArray();

    private static byte Byte(double value) => (byte)Math.Clamp(Math.Round(value), 0, 255);
}
