using StageHero.Look;

namespace StageHero.Shop;

/// <summary>The floor of a lane, for its picture in the shop.</summary>
/// <param name="Pixels">The same picture as on the highway.</param>
/// <param name="Length">How much of the lane it is, in the game's own measure in which a fret is 1 wide. After that it repeats.</param>
/// <param name="AcrossAt">Which part of the lane is in a column of the picture. 0 is the middle.</param>
public sealed record Floor(PicturePixels Pixels, double Length, Func<int, double> AcrossAt);

/// <summary>What a look has to show of itself in the shop. All of it is used on another thread, so none of it may ask the game for anything.</summary>
public sealed record LookArt
{
    /// <summary>For a lane. It is asked once each time that the shop is open, and may take a moment.</summary>
    public Func<Floor>? Floor { get; init; }

    /// <summary>For Stage Power: the light on the lane after some seconds, where 1 of each colour is as it always is.</summary>
    public Func<double, (double Red, double Green, double Blue)>? Light { get; init; }

    /// <summary>For notes: the colour of a point on top of one. It gets the fret, where 0 is green, and how far the point is from the middle, to the right and up, where 1 is the edge.</summary>
    public Func<int, double, double, (byte Red, byte Green, byte Blue)>? Note { get; init; }
}

/// <summary>The only place where the shop asks the looks for their art.</summary>
public static class LookArts
{
    /// <summary>What there is to show of a look, by its Id, or null if there is nothing yet.</summary>
    public static LookArt? Of(string id) => null;
}
