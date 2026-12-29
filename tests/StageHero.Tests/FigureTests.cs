using System.Numerics;
using StageHero.Careers;
using StageHero.Figures;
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
