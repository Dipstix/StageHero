using StageHero.Look;

namespace StageHero.Shop;

using StageHero.Looks; // in here because there is a namespace called Look, which would win over the type

/// <summary>The floor of a lane, for its picture in the shop.</summary>
/// <param name="Pixels">The same picture as on the highway, or the part of it that has the lane.</param>
/// <param name="Length">How much of the lane it is, in the game's own measure in which a fret is 1 wide. After that it repeats.</param>
/// <param name="AcrossAt">Which part of the lane is in a column of the picture. 0 is the middle.</param>
public sealed record Floor(PicturePixels Pixels, double Length, Func<int, double> AcrossAt);

/// <summary>Gives the light of Stage Power on a line across the lane.</summary>
/// <param name="away">How far away the line is.</param>
/// <param name="across">The places on it. 0 is the middle.</param>
/// <param name="line">Gets the light in each of them.</param>
public delegate void LightLine(double away, ReadOnlySpan<double> across, Span<Glow> line);

/// <summary>What a look has to show of itself in the shop. All of it is used on another thread, so none of it may ask the game for anything.</summary>
public sealed record LookArt
{
    /// <summary>For a lane. It may take a moment.</summary>
    public Func<Floor>? Floor { get; init; }

    /// <summary>For Stage Power: the light on the lane at a time in seconds. Null while Stage Power is off.</summary>
    public Func<double, LightLine?>? Light { get; init; }

    /// <summary>For notes: the colour of a point on top of one. It gets the fret, where 0 is green and 5 is for all of them in Stage Power, and how far the point is from the middle, to the right and up, where 1 is the edge.</summary>
    public Func<int, double, double, (byte Red, byte Green, byte Blue)>? Note { get; init; }

    /// <summary>For something that does not lie on a lane: paints the whole picture for the seconds since it was selected, in the size of a <see cref="LaneFrame"/>. It is only asked for one at a time.</summary>
    public Action<double, byte[]>? Whole { get; init; }
}
