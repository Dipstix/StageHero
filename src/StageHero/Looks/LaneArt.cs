using StageHero.Look;

namespace StageHero.Looks;

/// <summary>
/// Draws our own floors for the highway. Notes have to stand out on them, so they are dark: at most 65 of 255 on average, where the game's
/// own floor has about 35. They have nothing on them that is round, bright or as colourful as a note, no line across that looks like a beat,
/// and no light along the edges.
/// </summary>
/// <remarks>
/// The game shows its lane with a part of one picture, and the rest of that is for the metal around it. Ours takes the place of the
/// picture for the lane only, so the rest is just more floor. The alpha of the picture is not how solid it is: the game makes the
/// lane darker by it, and black at 255. So it is 0 here.
/// </remarks>
public static class LaneArt
{
    public const int Width = 512;
    public const int Height = 2048;

    /// <summary>The lane repeats after this much of it, in the game's own measure in which a fret is 1 wide.</summary>
    public const double Length = 36.28;

    /// <summary>From the middle to the edge.</summary>
    public const double HalfWidth = 2.52;

    // Where the lane is in the picture: its middle, and how much of the picture is 1 of the game's measure.
    private const double Middle = 0.3;
    private const double PerMeasure = 0.105;

    // The game needs the rest of the processor while a song loads.
    private static readonly ParallelOptions Some = new() { MaxDegreeOfParallelism = 4 };

    private static readonly Dictionary<string, (Func<double, double, Paint> At, double BestFrom)> Floors = new()
    {
        ["lane.garage"] = (GarageFloor.At, 1.6),
        ["lane.static"] = (DeadChannel.At, 1.5),
        ["lane.bar"] = (BarBoards.At, 1),
        ["lane.site"] = (BuildingSite.At, 8),
        ["lane.glass"] = (StainedGlass.At, 0),
        ["lane.gold"] = (GoldRecord.At, 0),
    };

    /// <summary>The looks that have a picture.</summary>
    public static IEnumerable<string> Ids => Floors.Keys;

    /// <summary>The picture for the highway. It takes a moment, but can be done on any thread.</summary>
    public static PicturePixels Draw(string id)
    {
        var floor = Floors[id].At;
        return PicturePixels.Drawn(Width, Height, pixels => Parallel.For(0, Height, Some, row =>
        {
            var along = (row + 0.5) / Height * Length;
            var (left, right) = (floor(-HalfWidth, along), floor(HalfWidth, along)); // past an edge there is only what is right at it
            for (var (column, at) = (0, row * Width * 4); column < Width; column++, at += 4)
            {
                var across = AcrossAt(column);
                var paint = across < -HalfWidth ? left : across > HalfWidth ? right : floor(across, along);
                Put(pixels, at, paint.Lighter((Roughness.Chance(column, row, 7) - 0.5) * 3), alpha: 0);
            }
        }));
    }

    /// <summary>
    /// A small picture of a lane to show in a list: only the lane, as seen from above with the far end on top, and solid. It is a piece of
    /// it as long as the picture is high, with the best of the lane on it. This is much quicker than <see cref="Draw"/>.
    /// </summary>
    public static PicturePixels DrawSmall(string id, int width = 128, int height = 512)
    {
        var (floor, from) = Floors[id];
        var measure = 2 * HalfWidth / width;
        return PicturePixels.Drawn(width, height, pixels => Parallel.For(0, height, Some, row =>
        {
            for (var (column, at) = (0, row * width * 4); column < width; column++, at += 4)
            {
                var paint = new Paint();
                for (var i = 0; i < 4; i++)
                {
                    var (across, along) = ((column + 0.25 + 0.5 * (i % 2)) * measure - HalfWidth, from + (row + 0.25 + 0.5 * (i / 2)) * measure);
                    paint = paint.Under(floor(across, along % Length), 1.0 / (i + 1)); // the average of four
                }

                Put(pixels, at, paint, alpha: 255);
            }
        }));
    }

    /// <summary>The same picture in another light, for a game in which the light cannot be changed by itself.</summary>
    /// <param name="light">How much light of each colour, where 1 is as it was.</param>
    public static PicturePixels Lit(PicturePixels picture, Paint light)
    {
        var (red, green, blue) = (Table(light.Red), Table(light.Green), Table(light.Blue));
        var pixels = (byte[])picture.Bytes.Clone();
        for (var at = 0; at < pixels.Length; at += 4) (pixels[at], pixels[at + 1], pixels[at + 2]) = (red[pixels[at]], green[pixels[at + 1]], blue[pixels[at + 2]]);
        return picture with { Bytes = pixels };

        static byte[] Table(double light) => Enumerable.Range(0, 256).Select(value => Byte(FromLight(ToLight(value) * light))).ToArray();
    }

    /// <summary>Which part of the lane is in a column of the picture. 0 is the middle.</summary>
    public static double AcrossAt(int column) => ((column + 0.5) / Width - Middle) / PerMeasure;

    /// <summary>How much light there really is in a colour of a picture, from 0 to 1.</summary>
    public static double ToLight(double value) => value / 255 is var part && part <= 0.04045 ? part / 12.92 : Math.Pow((part + 0.055) / 1.055, 2.4);

    public static double FromLight(double light) => 255 * (light <= 0.0031308 ? light * 12.92 : 1.055 * Math.Pow(light, 1 / 2.4) - 0.055);

    private static void Put(byte[] pixels, int at, Paint paint, byte alpha) =>
        (pixels[at], pixels[at + 1], pixels[at + 2], pixels[at + 3]) = (Byte(paint.Red), Byte(paint.Green), Byte(paint.Blue), alpha);

    private static byte Byte(double value) => (byte)Math.Clamp(Math.Round(value), 0, 255);
}
