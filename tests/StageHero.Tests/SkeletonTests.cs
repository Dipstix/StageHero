using System.Numerics;
using StageHero.Figures;
using Xunit;

namespace StageHero.Tests;

public class SkeletonTests
{
    private static readonly string[] Names = { "Root", "Ankle", "Toes", "Head" };

    // Where the bones are, in the axes of the model. Each is turned in a way of its own.
    private static readonly Matrix4x4[] Model =
    {
        At(0, 1, 0, 0.3f), At(0.2f, 0.1f, 0, 1.2f), At(0.2f, 0, 0.15f, -0.7f), At(0, 1.7f, 0, 2.5f),
    };

    // The body lies in other axes than the model, and its second piece in others again.
    private static readonly Matrix4x4 FirstPiece = At(3, -2, 1, 0.9f);
    private static readonly Matrix4x4 SecondPiece = Matrix4x4.CreateRotationX(1.1f) * At(-1, 5, 2, -2.2f);

    [Fact]
    public void A_whole_body_keeps_its_own_rest()
    {
        var body = Piece(FirstPiece, 0, 1, 2, 3);
        var rests = Skeleton.AtRest(Names, Model, new[] { body });
        for (var i = 0; i < Names.Length; i++) Same(body[Names[i]], rests[i]);
    }

    [Fact]
    public void A_bone_of_another_piece_is_in_the_axes_of_the_first() => LiesAsInTheModel(Piece(FirstPiece, 0, 1, 2), Piece(SecondPiece, 0, 3));

    [Fact]
    public void A_body_without_toes_has_them_where_the_model_has_them() => LiesAsInTheModel(Piece(FirstPiece, 0, 1), Piece(SecondPiece, 1, 3));

    [Fact]
    public void A_piece_that_shares_no_bone_is_left_out() => LiesAsInTheModel(Piece(FirstPiece, 0, 1, 2), Piece(SecondPiece, 3));

    [Fact]
    public void A_taller_body_keeps_its_own_ankle_under_the_toes_of_the_model()
    {
        var ankle = At(0.3f, 0.1f, 0.2f, 0.4f);
        var rests = Skeleton.AtRest(Names, Model, new[] { new Dictionary<string, Matrix4x4> { ["Root"] = Inverse(Model[0]), ["Ankle"] = Inverse(ankle) } });
        Same(Inverse(Model[2] * Inverse(Model[1]) * ankle), rests[2]);
    }

    [Fact]
    public void A_body_with_none_of_the_bones_is_an_error() =>
        Assert.Throws<InvalidOperationException>(() => Skeleton.AtRest(Names, Model, new[] { new Dictionary<string, Matrix4x4> { ["Wheel"] = Matrix4x4.Identity } }));

    private static void LiesAsInTheModel(params IReadOnlyDictionary<string, Matrix4x4>[] pieces)
    {
        var rests = Skeleton.AtRest(Names, Model, pieces);
        for (var i = 0; i < Names.Length; i++) Same(Inverse(Model[i] * FirstPiece), rests[i]);
    }

    private static IReadOnlyDictionary<string, Matrix4x4> Piece(Matrix4x4 axes, params int[] bones) => bones.ToDictionary(i => Names[i], i => Inverse(Model[i] * axes));

    private static Matrix4x4 At(float x, float y, float z, float angle) => Matrix4x4.CreateFromYawPitchRoll(angle, angle / 2, -angle) * Matrix4x4.CreateTranslation(x, y, z);

    private static Matrix4x4 Inverse(Matrix4x4 matrix) => Matrix4x4.Invert(matrix, out var inverse) ? inverse : throw new InvalidOperationException();

    private static void Same(Matrix4x4 expected, Matrix4x4 actual)
    {
        foreach (var point in new[] { Vector3.Zero, Vector3.UnitX, Vector3.UnitY, Vector3.UnitZ }) Assert.InRange(Vector3.Distance(Vector3.Transform(point, expected), Vector3.Transform(point, actual)), 0, 0.0001f);
    }
}
