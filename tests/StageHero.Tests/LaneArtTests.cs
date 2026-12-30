using System.Collections.Concurrent;
using StageHero.Look;
using StageHero.Looks;
using Xunit;

namespace StageHero.Tests;

/// <summary>Notes have to stand out on every lane, whatever is drawn on it later.</summary>
public class LaneArtTests
{
    private const int Average = 45, Brightest = 90;

    private static readonly ConcurrentDictionary<string, Lazy<PicturePixels>> Drawn = new();

    public static IEnumerable<object[]> Lanes => LaneArt.Ids.Select(id => new object[] { id });

    [Fact]
    public void Every_lane_that_is_ready_has_a_picture() =>
        Assert.Equal(LookCatalogue.Ready.Where(look => look.Kind == LookKind.Lane).Select(look => look.Id).OrderBy(id => id), LaneArt.Ids.OrderBy(id => id));

    [Theory]
    [MemberData(nameof(Lanes))]
    public void It_is_dark(string id) => CheckDark(OnLane(Draw(id)));

    [Theory]
    [MemberData(nameof(Lanes))]
    public void It_is_still_dark_at_the_top_of_a_pulse(string id) => CheckDark(OnLane(LaneArt.Lit(Draw(id), SignalPulse.Top)));

    [Theory]
    [MemberData(nameof(Lanes))]
    public void The_game_does_not_make_it_darker(string id)
    {
        var bytes = Draw(id).Bytes;
        for (var at = 3; at < bytes.Length; at += 4) if (bytes[at] != 0) Assert.Fail("The game takes the alpha for a shadow on the lane, so it has to be 0.");
    }

    [Theory]
    [MemberData(nameof(Lanes))]
    public void Nothing_on_it_is_as_colourful_as_a_note(string id) =>
        Assert.InRange(OnLane(Draw(id)).Max(pixel => Math.Max(pixel.Red, Math.Max(pixel.Green, pixel.Blue)) - Math.Min(pixel.Red, Math.Min(pixel.Green, pixel.Blue))), 0, 26);

    /// <summary>A spot as big as a note would be taken for one, and a bright line across for a beat.</summary>
    [Theory]
    [MemberData(nameof(Lanes))]
    public void Nothing_as_big_as_a_note_is_bright_on_it(string id)
    {
        var picture = Draw(id);
        var average = OnLane(picture).Average(Light);
        Assert.All(Blocks(picture, 0.8, 0.5), light => Assert.InRange(light, 0, average + 14));
        Assert.All(Blocks(picture, 2 * LaneArt.HalfWidth, 0.12), light => Assert.InRange(light, 0, average + 8));
    }

    /// <summary>Light along an edge says something in a battle.</summary>
    [Theory]
    [MemberData(nameof(Lanes))]
    public void Its_edges_do_not_glow(string id)
    {
        var picture = Draw(id);
        var lane = OnLane(picture).Average(Light);
        foreach (var isLeft in new[] { true, false })
        {
            var edge = Pixels(picture, column => LaneArt.AcrossAt(column) is var across && Math.Abs(across) <= LaneArt.HalfWidth && (isLeft ? across < -2.1 : across > 2.1), _ => true).Average(Light);
            Assert.InRange(edge, 0, lane + 5);
        }
    }

    [Theory]
    [MemberData(nameof(Lanes))]
    public void Its_end_joins_its_start(string id)
    {
        var picture = Draw(id);
        var steps = Enumerable.Range(0, LaneArt.Height).Select(row => Step(row, (row + 1) % LaneArt.Height)).ToList();
        Assert.InRange(steps[^1], 0, steps.Average() * 1.5);

        double Step(int from, int to) => Enumerable.Range(0, LaneArt.Width).Where(IsLane).Average(column => Math.Abs(Light(Pixel(picture, column, from)) - Light(Pixel(picture, column, to))));
    }

    [Fact]
    public void It_is_the_same_every_time() => Assert.Equal(LaneArt.Draw("lane.garage").Bytes, Draw("lane.garage").Bytes);

    [Fact]
    public void The_game_has_smaller_copies_for_further_away()
    {
        var picture = Draw("lane.garage");
        Assert.Equal(12, picture.Copies);
        Assert.Equal(Enumerable.Range(0, picture.Copies).Sum(i => Math.Max(1, LaneArt.Width >> i) * Math.Max(1, LaneArt.Height >> i) * 4), picture.Bytes.Length);
        Assert.InRange(picture.Bytes[^4], 20, Average); // the last one is a single pixel with the average of all
    }

    [Theory]
    [InlineData(0)]
    [InlineData(10)]
    [InlineData(128)]
    [InlineData(255)]
    public void Light_can_be_turned_back_into_a_colour(int value) => Assert.Equal(value, LaneArt.FromLight(LaneArt.ToLight(value)), 6);

    private static void CheckDark(IReadOnlyList<Paint> pixels)
    {
        Assert.InRange(pixels.Average(Light), 15, Average);
        Assert.InRange(pixels.Max(pixel => Math.Max(pixel.Red, Math.Max(pixel.Green, pixel.Blue))), 0, Brightest);
    }

    private static PicturePixels Draw(string id) => Drawn.GetOrAdd(id, _ => new Lazy<PicturePixels>(() => LaneArt.Draw(id))).Value;

    private static double Light(Paint pixel) => (pixel.Red + pixel.Green + pixel.Blue) / 3;

    private static bool IsLane(int column) => Math.Abs(LaneArt.AcrossAt(column)) <= LaneArt.HalfWidth;

    private static List<Paint> OnLane(PicturePixels picture) => Pixels(picture, IsLane, _ => true).ToList();

    private static IEnumerable<Paint> Pixels(PicturePixels picture, Func<int, bool> column, Func<int, bool> row)
    {
        var columns = Enumerable.Range(0, LaneArt.Width).Where(column).ToList();
        return Enumerable.Range(0, LaneArt.Height).Where(row).SelectMany(y => columns.Select(x => Pixel(picture, x, y)));
    }

    private static Paint Pixel(PicturePixels picture, int column, int row)
    {
        var at = (row * LaneArt.Width + column) * 4;
        return new Paint(picture.Bytes[at], picture.Bytes[at + 1], picture.Bytes[at + 2]);
    }

    /// <summary>How light each piece of the lane is, in pieces of this size in the measure of the highway.</summary>
    private static IEnumerable<double> Blocks(PicturePixels picture, double wide, double @long) =>
        from row in Enumerable.Range(0, LaneArt.Height)
        from column in Enumerable.Range(0, LaneArt.Width).Where(IsLane)
        group Light(Pixel(picture, column, row)) by ((int)((LaneArt.AcrossAt(column) + LaneArt.HalfWidth) / wide), (int)((double)row / LaneArt.Height * LaneArt.Length / @long)) into block
        select block.Average();
}
