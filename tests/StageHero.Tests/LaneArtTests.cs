using System.Collections.Concurrent;
using StageHero.Look;
using StageHero.Looks;
using Xunit;

namespace StageHero.Tests;

/// <summary>Notes have to stand out on every lane, whatever is drawn on it later.</summary>
public class LaneArtTests
{
    // On a screen, the white cap of a note is about 185 to 215 and its colour 165 to 205 at its brightest. The rim is 115 to 125, and the game's own
    // floor about 35. The game adds a little light to a lane, and nothing else.
    private const int Average = 65, Brightest = 135, BrightestShape = 122;

    /// <summary>The colours of the notes, as they are on a screen.</summary>
    private static readonly Paint[] Notes = { new(19, 162, 63), new(185, 25, 35), new(200, 185, 23), new(23, 122, 197), new(193, 80, 22) };

    private static readonly ConcurrentDictionary<string, Lazy<PicturePixels>> Drawn = new();

    public static IEnumerable<object[]> Lanes => LaneArt.Ids.Select(id => new object[] { id });

    [Fact]
    public void Every_lane_that_has_no_effects_has_a_picture() =>
        Assert.Equal(Array.Empty<string>(), LookCatalogue.Ready.Where(look => look.Kind == LookKind.Lane && look.Effects.Count == 0).Select(look => look.Id).Except(LaneArt.Ids));

    [Theory]
    [MemberData(nameof(Lanes))]
    public void It_is_much_darker_than_a_note(string id)
    {
        var pixels = OnLane(Draw(id));
        Assert.InRange(pixels.Average(Light), 30, Average);
        Assert.InRange(pixels.Max(Strongest), 0, Brightest);
        Assert.All(Blocks(Draw(id), 0.4, 0.4), shape => Assert.InRange(Strongest(shape), 0, BrightestShape));
    }

    /// <summary>The colours of the frets and notes are not lit with it, so a lane has to stay behind them also then.</summary>
    [Theory]
    [MemberData(nameof(Lanes))]
    public void It_is_still_darker_than_a_note_at_the_top_of_a_pulse(string id)
    {
        var pixels = OnLane(LaneArt.Lit(Draw(id), SignalPulse.Top));
        Assert.InRange(pixels.Average(Light), 30, 90);
        Assert.InRange(pixels.Max(Light), 0, 160);
    }

    [Theory]
    [MemberData(nameof(Lanes))]
    public void The_game_does_not_make_it_darker(string id)
    {
        var bytes = Draw(id).Bytes;
        for (var at = 3; at < bytes.Length; at += 4) if (bytes[at] != 0) Assert.Fail("The game takes the alpha for a shadow on the lane, so it has to be 0.");
    }

    /// <summary>A lane can have colours, but nothing on it may have the size and the colour of a note at the same time.</summary>
    [Theory]
    [MemberData(nameof(Lanes))]
    public void Nothing_on_it_can_be_taken_for_a_note(string id)
    {
        Assert.InRange(OnLane(Draw(id)).Max(Colour), 0, 95); // a note has 165 or more
        foreach (var block in Blocks(Draw(id), 0.8, 0.5))
        {
            Assert.InRange(Colour(block), 0, 80);
            Assert.All(Notes, note => Assert.InRange(Math.Sqrt(Math.Pow(note.Red - block.Red, 2) + Math.Pow(note.Green - block.Green, 2) + Math.Pow(note.Blue - block.Blue, 2)), 80, 500));
        }
    }

    /// <summary>The beats are thin lines over the whole lane.</summary>
    [Theory]
    [MemberData(nameof(Lanes))]
    public void No_line_across_it_looks_like_a_beat(string id) => Assert.InRange(StrongestLine(Draw(id)), 0, 12);

    [Theory]
    [MemberData(nameof(Lanes))]
    public void A_real_beat_would_be_seen_as_one(string id)
    {
        var picture = Draw(id);
        var bytes = (byte[])picture.Bytes.Clone();
        Array.Clear(bytes, 700 * LaneArt.Width * 4, 6 * LaneArt.Width * 4); // as thick and as dark as the game has them
        Assert.InRange(StrongestLine(picture with { Bytes = bytes }), 20, 255);
    }

    private static double StrongestLine(PicturePixels picture)
    {
        const int Thin = 6, Around = 12; // rows of the picture
        var rows = Enumerable.Range(0, LaneArt.Height).Select(row => Enumerable.Range(0, LaneArt.Width).Where(IsLane).Average(column => Light(Pixel(picture, column, row)))).ToArray();
        return Enumerable.Range(0, rows.Length).Max(row => Math.Abs(Mean(row, Thin) - (Mean(row - Around, Thin) + Mean(row + Around, Thin)) / 2));

        double Mean(int from, int count) => Enumerable.Range(from, count).Average(row => rows[(row + rows.Length) % rows.Length]);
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
        Assert.InRange(picture.Bytes[^4], 20, Average + 5); // the last one is a single pixel with the average of all
    }

    [Theory]
    [InlineData(0)]
    [InlineData(10)]
    [InlineData(128)]
    [InlineData(255)]
    public void Light_can_be_turned_back_into_a_colour(int value) => Assert.Equal(value, LaneArt.FromLight(LaneArt.ToLight(value)), 6);

    private static PicturePixels Draw(string id) => Drawn.GetOrAdd(id, _ => new Lazy<PicturePixels>(() => LaneArt.Draw(id))).Value;

    private static double Strongest(Paint pixel) => Math.Max(pixel.Red, Math.Max(pixel.Green, pixel.Blue));

    /// <summary>0 for a grey.</summary>
    private static double Colour(Paint pixel) => Strongest(pixel) - Math.Min(pixel.Red, Math.Min(pixel.Green, pixel.Blue));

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

    /// <summary>The average of each piece of the lane, in pieces of this size in the measure of the highway.</summary>
    private static List<Paint> Blocks(PicturePixels picture, double wide, double @long)
    {
        var sums = new Dictionary<(int, int), (Paint Sum, int Count)>();
        for (var row = 0; row < LaneArt.Height; row++)
        {
            foreach (var column in Enumerable.Range(0, LaneArt.Width).Where(IsLane))
            {
                var key = ((int)((LaneArt.AcrossAt(column) + LaneArt.HalfWidth) / wide), (int)((double)row / LaneArt.Height * LaneArt.Length / @long));
                var (sum, count) = sums.GetValueOrDefault(key);
                var pixel = Pixel(picture, column, row);
                sums[key] = (new Paint(sum.Red + pixel.Red, sum.Green + pixel.Green, sum.Blue + pixel.Blue), count + 1);
            }
        }

        var full = sums.Values.Max(each => each.Count);
        return sums.Values.Where(each => each.Count > full / 2).Select(each => new Paint(each.Sum.Red / each.Count, each.Sum.Green / each.Count, each.Sum.Blue / each.Count)).ToList();
    }

    [Fact]
    public void A_small_picture_shows_only_the_lane_and_is_solid()
    {
        foreach (var id in LaneArt.Ids)
        {
            var small = LaneArt.DrawSmall(id);
            Assert.Equal((128, 512), (small.Width, small.Height));
            Assert.All(Enumerable.Range(0, 128 * 512), i => Assert.Equal(255, small.Bytes[i * 4 + 3]));
            Assert.InRange(Enumerable.Range(0, 128 * 512).Average(i => small.Bytes[i * 4 + 1]), 20, 75);
        }
    }
}
