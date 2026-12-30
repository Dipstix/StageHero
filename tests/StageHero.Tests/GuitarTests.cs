using StageHero.Figures;
using Xunit;

namespace StageHero.Tests;

public class GuitarTests
{
    public static IEnumerable<object[]> Guitars => GuitarFit.All.Select(fit => new object[] { fit.Boss });

    [Theory]
    [MemberData(nameof(Guitars))]
    public void The_whole_guitar_of_a_boss_comes_off_their_figure(string boss)
    {
        var model = ModelOf(boss);
        var instrument = model.Bones.ToList().IndexOf(FigureModel.Guitar);
        var guitar = GuitarShape.Of(model);

        // No part of it bends with the boss, and nothing of the boss comes along.
        Assert.Equal(model.Corners.Chunk(3).Count(corners => corners.Any(point => model.Points[point].Any(hold => hold.Bone == instrument))), guitar.Corners.Length / 3);
        Assert.InRange(guitar.Corners.Length / 3, 4_000, 10_000);
        Assert.Equal(Enumerable.Range(0, guitar.Places.Length), guitar.Corners.Distinct().OrderBy(point => point));
        Assert.Equal(guitar.Places.Length, guitar.Normals.Length);
        Assert.Equal(guitar.Places.Length, guitar.TexturePlaces.Length);

        // Each corner is where it was, with the same dot of the pictures.
        var kept = model.Corners.Chunk(3).Where(corners => corners.All(point => model.Points[point][0].Bone == instrument)).SelectMany(corners => corners).ToList();
        for (var i = 0; i < kept.Count; i++)
        {
            var (hold, place, dot) = (model.Points[kept[i]][0], guitar.Places[guitar.Corners[i]], guitar.TexturePlaces[guitar.Corners[i]]);
            Assert.Equal(hold.Place, (place.X, place.Y, place.Z));
            Assert.Equal(model.TexturePlaces[kept[i]], (dot.X, dot.Y));
        }
    }

    /// <summary>The hands go to the same places on all of them, so the necks must be in the same place too.</summary>
    [Theory]
    [MemberData(nameof(Guitars))]
    public void All_necks_are_alike(string boss)
    {
        var neck = GuitarShape.Of(ModelOf(boss)).Places.Where(place => place.X is > -0.92f and < -0.4f).ToList();
        Assert.InRange(neck.Min(place => place.Y), -0.045f, -0.025f);
        Assert.InRange(neck.Max(place => place.Y), 0.025f, 0.045f);
        Assert.InRange(neck.Max(place => place.Z), 0.075f, 0.095f);
    }

    [Fact]
    public void A_figure_without_a_guitar_is_not_a_guitar() => Assert.Throws<InvalidDataException>(() => GuitarShape.Of(ModelOf("foreman-set")));

    [Fact]
    public void Every_guitar_is_there_once_and_is_held_like_something()
    {
        Assert.Equal(GuitarFit.All.Count, GuitarFit.All.Select(fit => fit.Boss).Distinct().Count());
        Assert.All(GuitarFit.All, fit => Assert.NotEmpty(fit.HeldLike)); // or the hands would be nowhere
    }

    [Fact]
    public void A_guitar_can_be_tried_out()
    {
        Assert.Equal("kickflip", GuitarFit.Find("Kickflip")!.Boss);
        Assert.Equal(GuitarFit.All.First(fit => fit.Boss == "foreman") with { HeldLike = "SG" }, GuitarFit.Find(" foreman  SG "));
        Assert.All(new[] { null, "", " ", "nobody", "nobody SG" }, text => Assert.Null(GuitarFit.Find(text)));
    }

    private static FigureModel ModelOf(string boss)
    {
        var assembly = typeof(GuitarTests).Assembly;
        var name = assembly.GetManifestResourceNames().Single(name => Path.GetFileName(name) == $"{boss}.figure");
        return FigureModel.Read(assembly.GetManifestResourceStream(name)!);
    }
}
