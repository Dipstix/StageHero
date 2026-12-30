using StageHero.Look;

namespace StageHero.Figures;

/// <param name="Property">What the game's shader calls it.</param>
/// <param name="IsColor">False if it holds numbers, such as normals.</param>
/// <param name="Pixels">What is in the file, or null if that is still to be unpacked.</param>
public sealed record BossTexture(string Property, string Kind, bool IsColor, byte[] File, PicturePixels? Pixels);

/// <summary>The files of a boss or of their set, as plain data. Nothing in here is of the game, so they can be read on any thread.</summary>
public sealed class BossFiles
{
    private static readonly (string Property, string Kind, bool IsColor)[] Kinds =
    {
        ("_Base_C", "color.jpg", true), ("_Normal", "normal.jpg", false), ("_Mask", "mask.jpg", false), ("_IDS_Mask", "kinds.png", true), ("_Emissive", "glow.jpg", true),
    };

    private BossFiles(string name, FigureModel model, IReadOnlyList<BossTexture> textures, Timings times) => (Name, Model, Textures, Times) = (name, model, textures, times);

    public string Name { get; }

    public FigureModel Model { get; }

    public IReadOnlyList<BossTexture> Textures { get; }

    public Timings Times { get; }

    /// <summary>This build has the files of this boss.</summary>
    public static bool Has(string name) => typeof(BossFiles).Assembly.GetManifestResourceInfo(PathOf(name, "figure")) is not null;

    /// <param name="unpacks">Also unpacks the pictures. The game can do that itself, but only on its main thread, where it takes longer than a frame.</param>
    /// <param name="stop">Looked at between the files.</param>
    public static BossFiles Read(string name, bool unpacks, CancellationToken stop = default)
    {
        var times = new Timings();
        var model = times.Of("model", () => ReadModel(name));
        var textures = new List<BossTexture>();
        foreach (var (property, kind, isColor) in Kinds)
        {
            stop.ThrowIfCancellationRequested();
            textures.Add(ReadTexture(name, property, kind, isColor, unpacks, times));
        }

        return new BossFiles(name, model, textures, times);
    }

    public static FigureModel ReadModel(string name)
    {
        using var file = Open(name, "figure");
        return FigureModel.Read(file);
    }

    /// <summary>One of the pictures, as it is in the file.</summary>
    public static byte[] ReadPicture(string name, string kind)
    {
        using var file = Open(name, kind);
        return new BinaryReader(file).ReadBytes((int)file.Length);
    }

    private static BossTexture ReadTexture(string name, string property, string kind, bool isColor, bool unpacks, Timings times)
    {
        var packed = ReadPicture(name, kind);
        PicturePixels? pixels = null;
        if (unpacks)
        {
            try { pixels = times.Of(kind, () => PicturePixels.Unpack(packed)); }
            catch (Exception error) { times.Note($"the game has to unpack it: {error.Message}"); }
        }

        return new BossTexture(property, kind, isColor, packed, pixels);
    }

    private static Stream Open(string name, string kind) => typeof(BossFiles).Assembly.GetManifestResourceStream(PathOf(name, kind)) ?? throw new FileNotFoundException($"This build has no '{kind}' for '{name}'.");

    private static string PathOf(string name, string kind) => $"StageHero.Figures.{name}.{kind}";
}
