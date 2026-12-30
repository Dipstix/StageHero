using System.Numerics;

namespace StageHero.Figures;

/// <summary>Which bones move a point, and how much. The fields are in the same order as in the game's own type, so that a whole list can be copied at once.</summary>
public struct BoneHolds
{
    public float Weight0, Weight1, Weight2, Weight3;
    public int Bone0, Bone1, Bone2, Bone3;
}

/// <summary>A model that is fitted to one body, in the axes of that body. This is all plain numbers, because asking the game for each sum takes a hundred times as long.</summary>
public sealed class FigureShape
{
    private FigureShape(int points) => (Places, Normals, Holds) = (new Vector3[points], new Vector3[points], new BoneHolds[points]);

    public Vector3[] Places { get; }

    public Vector3[] Normals { get; }

    public BoneHolds[] Holds { get; }

    /// <param name="atRest">For each bone of the model, from the axes of the body to those of the bone, as <see cref="Skeleton"/> gives them.</param>
    public static FigureShape Of(FigureModel model, IReadOnlyList<Matrix4x4> atRest)
    {
        var fromBones = atRest.Select(Skeleton.Inverse).ToArray();
        var shape = new FigureShape(model.Points.Count);
        for (var i = 0; i < shape.Places.Length; i++)
        {
            var holds = model.Points[i];
            var (place, normal) = (Vector3.Zero, Vector3.Zero);
            foreach (var hold in holds)
            {
                place += Vector3.Transform(new Vector3(hold.Place.X, hold.Place.Y, hold.Place.Z), fromBones[hold.Bone]) * hold.Weight;
                normal += Vector3.TransformNormal(new Vector3(hold.Normal.X, hold.Normal.Y, hold.Normal.Z), fromBones[hold.Bone]) * hold.Weight;
            }

            shape.Places[i] = place;
            shape.Normals[i] = normal.Length() > 1e-5f ? Vector3.Normalize(normal) : Vector3.Zero;
            var all = new BoneHolds { Bone0 = holds[0].Bone, Weight0 = holds[0].Weight };
            if (holds.Length > 1) (all.Bone1, all.Weight1) = (holds[1].Bone, holds[1].Weight);
            if (holds.Length > 2) (all.Bone2, all.Weight2) = (holds[2].Bone, holds[2].Weight);
            if (holds.Length > 3) (all.Bone3, all.Weight3) = (holds[3].Bone, holds[3].Weight);
            shape.Holds[i] = all;
        }

        return shape;
    }
}
