using StageHero.Look;

namespace StageHero.Looks;

/// <summary>
/// Draws our own floors for the highway. Notes have to stand out on them, so they are as dark as the game's own floor, and have
/// nothing on them that is round, bright or as colourful as a note, no line across that looks like a beat, and no light along the edges.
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

    private static readonly Dictionary<string, Func<double, double, Paint>> Floors = new()
    {
        ["lane.garage"] = GarageFloor.At,
        ["lane.site"] = BuildingSite.At,
    };

    /// <summary>The looks that have a picture.</summary>
    public static IEnumerable<string> Ids => Floors.Keys;

    /// <summary>It takes a moment, but can be done on any thread.</summary>
    public static PicturePixels Draw(string id)
    {
        var floor = Floors[id];
        return PicturePixels.Drawn(Width, Height, pixels =>
        {
            for (var (row, at) = (0, 0); row < Height; row++)
            {
                var along = (row + 0.5) / Height * Length;
                // Past an edge there is only what is right at it.
                var (left, right) = (floor(-HalfWidth, along), floor(HalfWidth, along));
                for (var column = 0; column < Width; column++, at += 4)
                {
                    var across = AcrossAt(column);
                    var paint = across < -HalfWidth ? left : across > HalfWidth ? right : floor(across, along);
                    var grain = (Roughness.Chance(column, row, 7) - 0.5) * 3;
                    (pixels[at], pixels[at + 1], pixels[at + 2]) = (Byte(paint.Red + grain), Byte(paint.Green + grain), Byte(paint.Blue + grain));
                }
            }
        });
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

    private static byte Byte(double value) => (byte)Math.Clamp(Math.Round(value), 0, 255);
}
