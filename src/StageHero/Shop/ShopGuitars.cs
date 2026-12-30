using StageHero.Figures;
using StageHero.Look;

namespace StageHero.Shop;

/// <summary>The files behind the guitars in the shop.</summary>
internal static class ShopGuitars
{
    /// <summary>Those that this build has.</summary>
    public static IEnumerable<ShopItem> Ready => ShopCatalogue.Guitars.Where(guitar => BossFiles.Has(guitar.Boss!));

    /// <summary>Reads the guitar of a boss for its picture, on any thread.</summary>
    public static GuitarFrame Open(string boss)
    {
        var files = BossFiles.Read(boss, unpacks: false);
        return new GuitarFrame(GuitarShape.Of(files.Model), Picture("color.jpg"), Picture("glow.jpg"));

        PicturePixels Picture(string kind) => PicturePixels.Unpack(files.Textures.Single(texture => texture.Kind == kind).File);
    }
}
