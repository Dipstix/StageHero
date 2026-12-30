using System.IO.Compression;
using System.Numerics;
using System.Text;

namespace StageHero.Figures;

/// <summary>How much one bone moves a point, and how that point lies from it.</summary>
/// <param name="Bone">Its number in <see cref="FigureModel.Bones"/>.</param>
/// <param name="Place">In the axes of the bone, in metres.</param>
/// <param name="Normal">Which way the surface looks there, in the axes of the bone.</param>
public readonly record struct Hold(int Bone, float Weight, (float X, float Y, float Z) Place, (float X, float Y, float Z) Normal);

/// <summary>
/// The shape of a boss, as tools/characters/export.py writes it. Every point is stored by how it lies from the bones that
/// move it, and not by where it is. So one model fits all the bodies that the game has, whatever their size.
/// </summary>
public sealed class FigureModel
{
    /// <summary>What a model calls the instrument that a performer holds. For us that is one more bone.</summary>
    public const string Guitar = "Guitar";

    private const string Kind = "SHF2";

    private FigureModel(IReadOnlyList<string> bones, IReadOnlyList<Matrix4x4> rests, IReadOnlyList<(float U, float V)> places, IReadOnlyList<Hold[]> points, int[] corners)
    {
        Bones = bones;
        Rests = rests;
        TexturePlaces = places;
        Points = points;
        Corners = corners;
    }

    /// <summary>The names of the bones that it needs.</summary>
    public IReadOnlyList<string> Bones { get; }

    /// <summary>Where each of them was when the model was made: from the axes of the bone to those of the model.</summary>
    public IReadOnlyList<Matrix4x4> Rests { get; }

    public IReadOnlyList<(float U, float V)> TexturePlaces { get; }

    /// <summary>One to four bones for every point, with the most important one first. Their weights add up to one.</summary>
    public IReadOnlyList<Hold[]> Points { get; }

    /// <summary>The numbers of the points of each triangle.</summary>
    public int[] Corners { get; }

    /// <param name="packed">The whole file, which is packed with gzip.</param>
    public static FigureModel Read(Stream packed)
    {
        using var file = new BinaryReader(new BufferedStream(new GZipStream(packed, CompressionMode.Decompress), 1 << 16), Encoding.UTF8);
        if (Encoding.ASCII.GetString(file.ReadBytes(4)) != Kind) throw new InvalidDataException("This is not a figure, or one of another version.");
        var bones = new string[file.ReadInt32()];
        var points = new Hold[file.ReadInt32()][];
        var corners = new int[file.ReadInt32()];
        var rests = new Matrix4x4[bones.Length];
        for (var i = 0; i < bones.Length; i++)
        {
            bones[i] = file.ReadString();
            var (x, y, z) = (ReadRow(), ReadRow(), ReadRow());
            rests[i] = new Matrix4x4(x.X, y.X, z.X, 0, x.Y, y.Y, z.Y, 0, x.Z, y.Z, z.Z, 0, x.W, y.W, z.W, 1);
        }

        var places = new (float, float)[points.Length];
        for (var i = 0; i < points.Length; i++)
        {
            places[i] = (file.ReadSingle(), file.ReadSingle());
            points[i] = new Hold[file.ReadByte()];
            for (var k = 0; k < points[i].Length; k++) points[i][k] = new Hold(file.ReadByte(), file.ReadSingle(), ReadVector(), ReadVector());
        }

        var isSmall = points.Length <= ushort.MaxValue;
        for (var i = 0; i < corners.Length; i++) corners[i] = isSmall ? file.ReadUInt16() : file.ReadInt32();
        return new FigureModel(bones, rests, places, points, corners);

        Vector4 ReadRow() => new(file.ReadSingle(), file.ReadSingle(), file.ReadSingle(), file.ReadSingle());
        (float, float, float) ReadVector() => (file.ReadSingle(), file.ReadSingle(), file.ReadSingle());
    }
}
