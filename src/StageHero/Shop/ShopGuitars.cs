using StageHero.Figures;
using StageHero.Look;

namespace StageHero.Shop;

/// <summary>The files behind the guitars in the shop.</summary>
internal static class ShopGuitars
{
    /// <summary>Those that this build has.</summary>
    public static IEnumerable<ShopItem> Ready => ShopCatalogue.Guitars.Where(guitar => BossFiles.Has(guitar.Boss!));

    /// <summary>Reads the guitar of a boss for its picture, on any thread.</summary>
    public static GuitarFrame Open(string boss, GuitarRoom room)
    {
        var color = PicturePixels.UnpackHalf(BossFiles.ReadPicture(boss, "color.jpg"), room.Color);
        var glow = PicturePixels.UnpackHalf(BossFiles.ReadPicture(boss, "glow.jpg"), room.Glow);
        (room.Color, room.Glow) = (color.Bytes, glow.Bytes);
        return new GuitarFrame(GuitarShape.Of(BossFiles.ReadModel(boss)), color, glow, room);
    }
}
