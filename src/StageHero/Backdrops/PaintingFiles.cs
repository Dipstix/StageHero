using StageHero.Look;

namespace StageHero.Backdrops;

/// <summary>The pictures of a painting, unpacked. Nothing in here is of the game, so they can be read on any thread.</summary>
/// <param name="Color">The painting itself.</param>
/// <param name="Behind">The same without what is near, for what comes out from behind that when the camera moves.</param>
/// <param name="Cut">How much of what is near there is at each place. That is the layer in front.</param>
/// <param name="Depth">Red has how near everything in front is, green the same for what is behind it, and blue where <paramref name="Behind"/> is needed.</param>
/// <param name="Mask">Red are lamps, green is haze and blue the light of the signal.</param>
public sealed record PaintingFiles(PicturePixels Color, PicturePixels Behind, PicturePixels Cut, PicturePixels Depth, PicturePixels Mask)
{
    /// <summary>What comes after the name of the painting, in the order of the pictures above.</summary>
    public static readonly IReadOnlyList<string> Endings = new[] { "color.jpg", "behind.jpg", "cut.png", "depth.png", "mask.jpg" };

    /// <summary>This build has the painting.</summary>
    public static bool Has(string name) => Endings.All(ending => typeof(PaintingFiles).Assembly.GetManifestResourceInfo(PathOf(name, ending)) is not null);

    public static PaintingFiles Read(string name)
    {
        var pictures = Endings.AsParallel().AsOrdered().Select(ending => PicturePixels.Unpack(ReadFile(name, ending))).ToList();
        return new PaintingFiles(pictures[0], pictures[1], pictures[2], pictures[3], pictures[4]);
    }

    private static byte[] ReadFile(string name, string ending)
    {
        using var file = typeof(PaintingFiles).Assembly.GetManifestResourceStream(PathOf(name, ending)) ?? throw new FileNotFoundException($"This build has no '{ending}' for '{name}'.");
        var bytes = new byte[file.Length];
        for (var done = 0; done < bytes.Length;)
        {
            var read = file.Read(bytes, done, bytes.Length - done);
            if (read == 0) throw new EndOfStreamException();
            done += read;
        }

        return bytes;
    }

    private static string PathOf(string name, string ending) => $"StageHero.Paintings.{name}.{ending}";
}
