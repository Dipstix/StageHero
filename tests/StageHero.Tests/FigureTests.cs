using System.Numerics;
using StageHero.Careers;
using StageHero.Figures;
using StageHero.Look;
using Xunit;

namespace StageHero.Tests;

public class FigureTests
{
    // The game gives a mesh no more than this many bones to each point, and its people have no other bones than these.
    private const int MostHolds = 4;
    private static readonly string[] Ends = { "_M", "_L", "_R" };

    [Theory]
    [MemberData(nameof(Figures))]
    public void Every_figure_can_be_put_on_a_performer(string name)
    {
        var model = FigureModel.Read(File(name, "figure"));

        Assert.Contains("Guitar", model.Bones);
        Assert.All(model.Bones.Where(bone => bone != "Guitar"), bone => Assert.Contains(bone[^2..], Ends));
        Assert.Equal(model.Bones.Count, model.Bones.Distinct().Count());
        Assert.Contains("Head_M", model.Bones);
        Check(model, 10_000);
    }

    /// <summary>The axes of a set are those of the place where the boss starts, with the crowd at +Z.</summary>
    [Theory]
    [MemberData(nameof(Figures))]
    public void Every_figure_has_a_set_that_stands_behind_it(string name)
    {
        var model = FigureModel.Read(File(name + "-set", "figure"));

        Assert.Equal(new[] { "Stage" }, model.Bones);
        Check(model, 2_000);
        var places = model.Points.Select(holds => holds[0].Place).ToList();
        Assert.All(places, place => Assert.True(place.Z < -0.6, $"{place} is where the boss walks"));
        Assert.InRange(places.Min(place => place.Y), -0.1, 0.1);
    }

    private static void Check(FigureModel model, int leastTriangles)
    {
        Assert.Equal(model.Bones.Count, model.Rests.Count);
        Assert.Equal(model.Points.Count, model.TexturePlaces.Count);
        Assert.InRange(model.Corners.Length / 3, leastTriangles, 80_000);
        Assert.Equal(0, model.Corners.Length % 3);
        Assert.InRange(model.Corners.Max(), 0, model.Points.Count - 1);
        Assert.All(model.TexturePlaces, place => Assert.True(place is { U: >= 0 and <= 1, V: >= 0 and <= 1 }));
        Assert.All(model.Points, holds =>
        {
            Assert.InRange(holds.Length, 1, MostHolds);
            Assert.Equal(1, holds.Sum(hold => hold.Weight), 3);
            Assert.All(holds, hold => Assert.InRange(hold.Bone, 0, model.Bones.Count - 1));
            Assert.Equal(holds.Max(hold => hold.Weight), holds[0].Weight);

            // All bones agree on where the point is.
            var places = holds.Select(hold => Vector3.Transform(new Vector3(hold.Place.X, hold.Place.Y, hold.Place.Z), model.Rests[hold.Bone])).ToList();
            Assert.All(places, place => Assert.InRange(Vector3.Distance(place, places[0]), 0, 0.001f));
        });
    }

    [Theory]
    [MemberData(nameof(Figures))]
    public void Every_figure_and_set_has_all_its_pictures(string name) =>
        Assert.All(new[] { "color.jpg", "normal.jpg", "mask.jpg", "kinds.png", "glow.jpg" }, kind => Assert.All(new[] { name, name + "-set" }, thing => Assert.True(File(thing, kind).Length > 200)));

    /// <summary>On a body with the same bones as the model, every point is where the model has it.</summary>
    [Theory]
    [MemberData(nameof(Figures))]
    public void A_figure_is_fitted_to_a_body(string name)
    {
        var model = FigureModel.Read(File(name, "figure"));
        var shape = FigureShape.Of(model, model.Rests.Select(Skeleton.Inverse).ToList());
        for (var i = 0; i < model.Points.Count; i++)
        {
            var holds = model.Points[i];
            var (first, all) = (holds[0], shape.Holds[i]);
            Assert.InRange(Vector3.Distance(Vector3.Transform(new Vector3(first.Place.X, first.Place.Y, first.Place.Z), model.Rests[first.Bone]), shape.Places[i]), 0, 0.002f);
            Assert.True(shape.Normals[i].Length() is 0 or > 0.99f and < 1.01f); // a few points at sharp edges have none
            var normal = Vector3.TransformNormal(new Vector3(first.Normal.X, first.Normal.Y, first.Normal.Z), model.Rests[first.Bone]);
            if (shape.Normals[i] != Vector3.Zero) Assert.InRange(Vector3.Dot(shape.Normals[i], Vector3.Normalize(normal)), 0.98f, 1.01f);
            Assert.Equal((first.Bone, first.Weight), (all.Bone0, all.Weight0));
            Assert.Equal(1, all.Weight0 + all.Weight1 + all.Weight2 + all.Weight3, 3);
        }
    }

    [Theory]
    [MemberData(nameof(Figures))]
    public void All_pictures_of_a_figure_can_be_unpacked(string name)
    {
        foreach (var (kind, sizes) in new[] { ("color.jpg", new[] { 2048 }), ("normal.jpg", new[] { 2048 }), ("mask.jpg", new[] { 1024 }), ("kinds.png", new[] { 256, 512 }), ("glow.jpg", new[] { 1024 }) })
        {
            var bytes = new MemoryStream();
            File(name, kind).CopyTo(bytes);
            var picture = PicturePixels.Unpack(bytes.ToArray());
            var size = picture.Width;
            Assert.Contains(size, sizes);
            Assert.Equal(size, picture.Height);
            Assert.Equal((size * size * 4 * 4 - 4) / 3, picture.Bytes.Length);
            Assert.Equal(size, 1 << picture.Copies - 1);
        }
    }

    [Fact]
    public void A_picture_has_its_lowest_row_first_and_smaller_copies_after_it()
    {
        // Two by two: red and green in the highest row, blue and white in the lowest. This kind of file has the lowest row first, and blue before red.
        var file = new byte[54 + 16];
        (file[0], file[1], file[2], file[10], file[14], file[18], file[22], file[26], file[28]) = ((byte)'B', (byte)'M', 70, 54, 40, 2, 2, 1, 24);
        new byte[] { 255, 0, 0, 255, 255, 255 }.CopyTo(file, 54);
        new byte[] { 0, 0, 255, 0, 255, 0 }.CopyTo(file, 62);
        var picture = PicturePixels.Unpack(file);
        Assert.Equal(2, picture.Copies);
        Assert.Equal(new byte[] { 0, 0, 255, 255, 255, 255, 255, 255, 255, 0, 0, 255, 0, 255, 0, 255, 128, 128, 128, 255 }, picture.Bytes);
    }

    /// <summary>The same as the first smaller copy of the whole one, also in a room that is too big.</summary>
    [Theory]
    [InlineData("keith.color.jpg")]
    [InlineData("keith.kinds.png")]
    public void A_picture_can_be_unpacked_at_half_its_size(string name)
    {
        var assembly = typeof(FigureTests).Assembly;
        using var file = assembly.GetManifestResourceStream(assembly.GetManifestResourceNames().Single(each => each.EndsWith(name, StringComparison.Ordinal)))!;
        var bytes = new BinaryReader(file).ReadBytes((int)file.Length);
        var whole = PicturePixels.Unpack(bytes);
        var length = whole.Width / 2 * (whole.Height / 2) * 4;
        var room = new byte[length + 10];
        var half = PicturePixels.UnpackHalf(bytes, room);
        Assert.Same(room, half.Bytes);
        Assert.Equal((whole.Width / 2, whole.Height / 2, 1), (half.Width, half.Height, half.Copies));
        Assert.True(whole.Bytes.AsSpan(whole.Width * whole.Height * 4, length).SequenceEqual(room.AsSpan(0, length)));
        Assert.Equal(length, PicturePixels.UnpackHalf(bytes, new byte[10]).Bytes.Length);
    }

    [Fact]
    public void Another_file_is_not_a_picture() => Assert.Throws<InvalidDataException>(() => PicturePixels.Unpack(new byte[100]));

    [Fact]
    public void Only_bosses_have_a_figure_and_each_has_one_of_their_own()
    {
        var stages = Story.TheLastSignal.Concat(GhCareer.All.SelectMany(career => career.Tiers)).ToList();
        Assert.All(stages, stage => Assert.Equal(stage.BossName is null, stage.Figure is null));
        Assert.Equal(10, stages.Select(stage => stage.Figure).OfType<string>().Distinct().Count());
    }

    /// <summary>The core mod leaves out the folder of the others.</summary>
    [Fact]
    public void The_last_signal_has_its_figures_in_the_core_folder() =>
        Assert.All(Story.TheLastSignal, stage => Assert.NotNull(typeof(FigureTests).Assembly.GetManifestResourceStream($"Core\\{stage.Figure}.figure")));

    [Fact]
    public void Another_file_is_not_a_figure() => Assert.ThrowsAny<InvalidDataException>(() => FigureModel.Read(File("keith", "color.jpg")));

    public static IEnumerable<object[]> Figures() => Names().Where(name => !name.EndsWith("-set")).Select(name => new object[] { name });

    private static IEnumerable<string> Names() => typeof(FigureTests).Assembly.GetManifestResourceNames().Where(name => name.EndsWith(".figure")).Select(Path.GetFileNameWithoutExtension).OfType<string>().Select(name => name.Split('\\')[^1]);

    private static Stream File(string name, string kind) =>
        typeof(FigureTests).Assembly.GetManifestResourceStream(typeof(FigureTests).Assembly.GetManifestResourceNames().Single(file => file.EndsWith($"\\{name}.{kind}")))!;
}
