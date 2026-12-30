using System.Numerics;
using StageHero.Figures;
using StageHero.Look;
using StageHero.Shop;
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

    /// <summary>A string is hardly wider than a dot of the pictures. If the export gives it too little room there, parts of it are black.</summary>
    [Theory]
    [MemberData(nameof(Guitars))]
    public void All_strings_have_a_color_or_shine(string boss)
    {
        var (guitar, color, glow) = (GuitarShape.Of(ModelOf(boss)), PictureOf($"{boss}.color.jpg"), PictureOf($"{boss}.glow.jpg"));
        var strings = guitar.Corners.Chunk(3).Where(IsOnString).ToList();
        Assert.Equal(6 * 2 * 2, strings.Count); // two sides of each can be seen from the front, and each is two triangles
        Assert.Equal(0, strings.Sum(corners => PlacesOn(corners).Count(dot => LightAt(color, dot) + LightAt(glow, dot) < 30)));

        // Long and narrow, over the neck and towards the player.
        bool IsOnString(int[] corners)
        {
            var (a, b, c) = (guitar.Places[corners[0]], guitar.Places[corners[1]], guitar.Places[corners[2]]);
            var length = new[] { a - b, b - c, c - a }.Max(side => side.Length());
            var across = Vector3.Cross(b - a, c - a);
            return length > 0.9f && across.Length() / length < 0.0025f && across.Z > 0.3f * across.Length();
        }

        IEnumerable<Vector2> PlacesOn(int[] corners)
        {
            for (var i = 0; i < 100; i++)
            {
                var (ofB, ofC) = ((i + 0.5f) / 100, i * 0.618f % 1);
                if (ofB + ofC > 1) (ofB, ofC) = (1 - ofB, 1 - ofC);
                yield return guitar.TexturePlaces[corners[0]] * (1 - ofB - ofC) + guitar.TexturePlaces[corners[1]] * ofB + guitar.TexturePlaces[corners[2]] * ofC;
            }
        }

        static int LightAt(PicturePixels picture, Vector2 dot)
        {
            var at = ((int)(dot.Y * picture.Height) * picture.Width + (int)(dot.X * picture.Width)) * 4;
            return Math.Max(picture.Bytes[at], Math.Max(picture.Bytes[at + 1], picture.Bytes[at + 2]));
        }
    }

    /// <summary>All of them have the head on the right, and lie in the middle of the picture for the whole turn.</summary>
    [Theory]
    [MemberData(nameof(Guitars))]
    public void The_picture_in_the_shop_has_the_whole_guitar_from_all_sides(string boss)
    {
        var white = PicturePixels.Drawn(4, 4, pixels => Array.Fill(pixels, (byte)255));
        var black = PicturePixels.Drawn(4, 4, _ => { });
        var frame = new GuitarFrame(GuitarShape.Of(ModelOf(boss)), white, black, new GuitarRoom());
        var pixels = new byte[LaneFrame.Width * LaneFrame.Height * 4];
        var counts = new List<int>();
        foreach (var part in new[] { 0, 1 / 3.0, 1 / 2.0, 2 / 3.0 })
        {
            frame.Draw(part * GuitarFrame.Turn, pixels);
            var there = Enumerable.Range(0, pixels.Length / 4).Where(i => pixels[i * 4 + 3] > 0).Select(i => (Column: i % LaneFrame.Width, Row: i / LaneFrame.Width)).ToList();
            counts.Add(there.Count);
            Assert.InRange(there.Min(at => at.Column), 5, 250);
            Assert.InRange(there.Max(at => at.Column), LaneFrame.Width - 250, LaneFrame.Width - 6);
            Assert.InRange(there.Min(at => at.Row), 3, LaneFrame.Height / 2);
            Assert.InRange(there.Max(at => at.Row), LaneFrame.Height / 2, LaneFrame.Height - 4);
            Assert.True(there.Count(at => at.Column < LaneFrame.Width / 2) > there.Count(at => at.Column >= LaneFrame.Width / 2));
        }

        Assert.True(counts[0] > counts.Max() * 0.95); // it starts from the front
        Assert.True(counts.Min() < counts[0] * 0.9);
    }

    /// <summary>The left half of its colours is red and the right half green, and each triangle has one of them.</summary>
    [Theory]
    [InlineData(0.1f, false)]
    [InlineData(0.1f, true)]
    [InlineData(0, false)] // a part as thin as paper: only one side looks this way
    [InlineData(0, true)]
    public void What_is_nearest_is_seen(float redIsNearer, bool redComesFirst)
    {
        var red = new[] { new Vector3(-0.5f, -0.2f, redIsNearer), new Vector3(0.5f, -0.2f, redIsNearer), new Vector3(0, 0.3f, redIsNearer) };
        var green = redIsNearer > 0 ? red.Select(place => place with { Z = 0 }) : red.Reverse();
        var places = red.Concat(green).ToArray();
        var dots = Enumerable.Range(0, 6).Select(i => new Vector2(i < 3 ? 0.1f : 0.9f, 0.5f)).ToArray();
        var guitar = new GuitarShape(places, Enumerable.Repeat(Vector3.UnitZ, 6).ToArray(), dots, redComesFirst ? new[] { 0, 1, 2, 3, 4, 5 } : new[] { 3, 4, 5, 0, 1, 2 });
        var colors = PicturePixels.Drawn(4, 4, pixels => { for (var i = 0; i < 16; i++) pixels[i * 4 + (i % 4 < 2 ? 0 : 1)] = 150; });
        var frame = new GuitarFrame(guitar, colors, PicturePixels.Drawn(4, 4, _ => { }), new GuitarRoom());
        var pixels = new byte[LaneFrame.Width * LaneFrame.Height * 4];
        Assert.True(IsRed(0));
        if (redIsNearer > 0) Assert.False(IsRed(GuitarFrame.Turn / 2)); // from the back

        bool IsRed(double seconds)
        {
            frame.Draw(seconds, pixels);
            var at = (LaneFrame.Height / 2 * LaneFrame.Width + LaneFrame.Width / 2) * 4;
            Assert.Equal(255, pixels[at + 3]);
            Assert.NotEqual(pixels[at], pixels[at + 1]);
            return pixels[at] > pixels[at + 1];
        }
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

    private static FigureModel ModelOf(string boss) => FigureModel.Read(Open($"{boss}.figure"));

    private static PicturePixels PictureOf(string name)
    {
        using var file = Open(name);
        return PicturePixels.Unpack(new BinaryReader(file).ReadBytes((int)file.Length));
    }

    private static Stream Open(string file)
    {
        var assembly = typeof(GuitarTests).Assembly;
        return assembly.GetManifestResourceStream(assembly.GetManifestResourceNames().Single(name => Path.GetFileName(name) == file))!;
    }
}
