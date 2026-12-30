using System.Numerics;

namespace StageHero.Figures;

/// <summary>Only the guitar out of the model of a boss, in the axes of the instrument that a performer of the game holds.</summary>
public sealed class GuitarShape
{
    internal GuitarShape(Vector3[] places, Vector3[] normals, Vector2[] texturePlaces, int[] corners) => (Places, Normals, TexturePlaces, Corners) = (places, normals, texturePlaces, corners);

    public Vector3[] Places { get; }

    public Vector3[] Normals { get; }

    public Vector2[] TexturePlaces { get; }

    /// <summary>The numbers of the points of each triangle.</summary>
    public int[] Corners { get; }

    public static GuitarShape Of(FigureModel model)
    {
        var instrument = Enumerable.Range(0, model.Bones.Count).FirstOrDefault(i => model.Bones[i] == FigureModel.Guitar, -1);
        var numbers = new int[model.Points.Count]; // in the guitar, from 1
        var (points, corners) = (new List<int>(), new List<int>());
        for (var i = 0; i < model.Corners.Length; i += 3)
        {
            if (!IsHeld(i) || !IsHeld(i + 1) || !IsHeld(i + 2)) continue;
            for (var k = i; k < i + 3; k++)
            {
                var point = model.Corners[k];
                if (numbers[point] == 0)
                {
                    points.Add(point);
                    numbers[point] = points.Count;
                }

                corners.Add(numbers[point] - 1);
            }
        }

        if (corners.Count == 0) throw new InvalidDataException("This figure has no guitar.");
        return new GuitarShape(
            points.Select(point => Vector(model.Points[point][0].Place)).ToArray(), points.Select(point => Vector(model.Points[point][0].Normal)).ToArray(),
            points.Select(point => new Vector2(model.TexturePlaces[point].U, model.TexturePlaces[point].V)).ToArray(), corners.ToArray());

        bool IsHeld(int corner) => model.Points[model.Corners[corner]] is { Length: 1 } holds && holds[0].Bone == instrument;

        static Vector3 Vector((float X, float Y, float Z) of) => new(of.X, of.Y, of.Z);
    }
}
