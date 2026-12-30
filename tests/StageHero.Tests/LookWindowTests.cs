using StageHero.Look;
using StageHero.Looks;
using StageHero.Shop;
using Xunit;

namespace StageHero.Tests;

public class LaneFrameTests
{
    private static readonly byte[] Usual = Draw();

    [Fact]
    public void There_is_nothing_next_to_the_lane_and_it_fades_out_at_the_far_end()
    {
        Assert.Equal(0, At(Usual, 5, 5).Alpha);
        Assert.Equal(255, At(Usual, LaneFrame.Width / 2, 5).Alpha);
        Assert.Equal(0, At(Usual, LaneFrame.Width / 2, LaneFrame.Height - 1).Alpha);
        Assert.Equal(0, At(Usual, 100, 300).Alpha); // the lane is narrower there
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1.7)]
    [InlineData(3.9)]
    public void Notes_of_at_least_four_colours_are_always_there(double seconds)
    {
        var pixels = Draw(seconds: seconds);
        var frets = new Func<(int R, int G, int B, int A), bool>[]
        {
            c => c.G > 1.8 * c.R && c.G > 1.8 * c.B, c => c.R > 2.5 * c.G && c.R > 2.5 * c.B, c => c.R > 2.5 * c.B && c.G > 0.78 * c.R, c => c.B > 1.7 * c.G && c.B > 2.5 * c.R, c => c.R > 1.4 * c.G && c.G > 2 * c.B,
        };
        var all = Points(pixels).Where(c => c.Alpha > 60 && Math.Max(c.Red, Math.Max(c.Green, c.Blue)) > 100).ToList();
        Assert.InRange(frets.Count(isColor => all.Count(c => isColor(c)) > 200), 4, 5);
    }

    [Fact]
    public void The_lane_is_the_floor_of_the_look_the_right_way_round_and_comes_closer()
    {
        // Red on the left half, and green on the right. In its second half it has no blue any more.
        var floor = MakeFloor((across, along) => ((byte)(across < 0 ? 90 : 10), (byte)(across < 0 ? 10 : 90), (byte)(along < 5 ? 80 : 0)));
        var pixels = Draw(floor);
        var (left, right) = (At(pixels, 400, 20), At(pixels, 560, 20));
        Assert.Equal((90, 10, 80), (left.Red, left.Green, left.Blue));
        Assert.Equal((10, 90, 80), (right.Red, right.Green, right.Blue));
        Assert.Equal(0, At(pixels, 432, 340).Blue); // more than 5 away
        Assert.Equal(0, At(Draw(floor, seconds: 5), 400, 20).Blue); // which is here by now
    }

    [Fact]
    public void A_light_changes_the_lane_and_nothing_outside_it()
    {
        var floor = MakeFloor((_, _) => (40, 40, 40));
        var (usual, lit) = (Draw(floor), Draw(floor, light: (0.5, 1, 3)));
        var (before, after) = (At(usual, 400, 20), At(lit, 400, 20));
        Assert.True(after.Red < before.Red && after.Green == before.Green && after.Blue > before.Blue);
        Assert.Equal(0, At(lit, 5, 5).Alpha);
    }

    [Fact]
    public void Notes_can_have_a_top_of_their_own()
    {
        var pixels = Draw(note: (fret, x, y) =>
        {
            Assert.InRange(fret, 0, 4);
            Assert.InRange(x * x + y * y, 0, 1.2);
            return (255, 0, 255);
        });
        Assert.InRange(Points(pixels).Count(c => c is { Red: 255, Green: 0, Blue: 255 }), 5000, 50000);
        Assert.DoesNotContain(Points(Usual), c => c is { Red: 255, Green: 0, Blue: 255 });
    }

    internal static Floor MakeFloor(Func<double, double, (byte, byte, byte)> colorAt)
    {
        const int width = 64, height = 128;
        const double length = 10;
        double AcrossAt(int column) => (column + 0.5 - width / 2.0) / 10;
        var bytes = new byte[width * height * 4];
        for (var i = 0; i < width * height; i++) (bytes[i * 4], bytes[i * 4 + 1], bytes[i * 4 + 2]) = colorAt(AcrossAt(i % width), (i / width + 0.5) / height * length);
        return new Floor(new PicturePixels(width, height, bytes, 1), length, AcrossAt);
    }

    private static byte[] Draw(Floor? floor = null, (double, double, double)? light = null, Func<int, double, double, (byte, byte, byte)>? note = null, double seconds = 0)
    {
        var pixels = new byte[LaneFrame.Width * LaneFrame.Height * 4];
        LaneFrame.Draw(floor, light, note, seconds, pixels);
        return pixels;
    }

    private static (int Red, int Green, int Blue, int Alpha) At(byte[] pixels, int column, int row)
    {
        var at = (row * LaneFrame.Width + column) * 4;
        return (pixels[at], pixels[at + 1], pixels[at + 2], pixels[at + 3]);
    }

    private static IEnumerable<(int Red, int Green, int Blue, int Alpha)> Points(byte[] pixels) => Enumerable.Range(0, pixels.Length / 4).Select(i => At(pixels, i, 0));
}

public class LookWindowTests
{
    private readonly List<string> _errors = new();
    private readonly Dictionary<string, LookArt> _art = new();
    private readonly List<TaskCompletionSource> _waiting = new();
    private readonly LookWindow _window;
    private bool _isSlow;
    private int _shown;
    private int _floors;

    public LookWindowTests()
    {
        foreach (var id in new[] { "a", "b" }) _art[id] = new LookArt { Floor = () => { _floors++; return LaneFrameTests.MakeFloor((_, _) => (1, 2, 3)); } };
        _window = new LookWindow(id => _art.GetValueOrDefault(id), _ => _shown++, _errors.Add, Run);
    }

    [Theory]
    [InlineData(LookKind.Lane, "new", "notes", null)]
    [InlineData(LookKind.Notes, "lane", "new", null)]
    [InlineData(LookKind.Power, "lane", "notes", "new")]
    public void The_selected_look_is_shown_with_what_the_player_wears(LookKind kind, string lane, string notes, string? power) =>
        Assert.Equal(new LookScene("new", lane, notes, power), LookScene.For(new Looks.Look("new", kind, "New", ""), new Worn("lane", "notes", "power")));

    [Fact]
    public void It_moves_at_an_even_pace_and_makes_each_floor_once()
    {
        for (var frame = 0; frame < 120; frame++) _window.Update(Lane("a"), frame / 120.0);
        Assert.Equal((LookWindowState.Shown, 1), (_window.State, _floors));
        Assert.InRange(_shown, 25, 31);
        _window.Update(Lane("b"), 1.1);
        _window.Update(Lane("a"), 1.2);
        Assert.Equal((LookWindowState.Shown, 2), (_window.State, _floors));
    }

    [Fact]
    public void The_picture_before_does_not_stay_for_long()
    {
        _window.Update(Lane("a"), 0);
        _isSlow = true;
        _window.Update(Lane("b"), 1);
        Assert.Equal(LookWindowState.Shown, _window.State);
        _window.Update(Lane("b"), 1 + LookWindow.Grace);
        Assert.Equal(LookWindowState.Loading, _window.State);
        _waiting.Single().SetResult();
        _window.Update(Lane("b"), 1.5);
        Assert.Equal((LookWindowState.Shown, 2), (_window.State, _shown));
    }

    [Fact]
    public void Only_one_picture_is_made_at_a_time_and_a_late_one_is_not_shown()
    {
        _isSlow = true;
        _window.Update(Lane("a"), 0);
        _window.Update(Lane("b"), 1);
        _window.Update(Lane("b"), 2);
        Assert.Equal((LookWindowState.Loading, 1), (_window.State, _waiting.Count));
        _waiting[0].SetResult();
        _window.Update(Lane("b"), 3);
        Assert.Equal((0, 2), (_shown, _waiting.Count));
    }

    [Fact]
    public void Closing_the_shop_forgets_the_floors_also_in_the_middle_of_the_work()
    {
        _isSlow = true;
        _window.Update(Lane("a"), 0);
        _window.Update(null, 1);
        _waiting[0].SetResult();
        _isSlow = false;
        _window.Update(null, 2);
        Assert.Equal((LookWindowState.Nothing, 0), (_window.State, _shown));
        _window.Update(Lane("a"), 3);
        _window.Update(Lane("a"), 4);
        Assert.Equal((LookWindowState.Shown, 2), (_window.State, _floors));
    }

    [Fact]
    public void A_look_without_art_shows_nothing_and_one_that_fails_says_so_once()
    {
        _window.Update(Lane("unknown"), 0);
        Assert.Equal((LookWindowState.Nothing, 0), (_window.State, _shown));

        _art["bad"] = new LookArt { Floor = () => throw new InvalidOperationException("no paint") };
        for (var now = 1; now < 5; now++) _window.Update(Lane("bad"), now);
        Assert.Equal(LookWindowState.Nothing, _window.State);
        Assert.Contains("no paint", _errors.Single());
        _window.Update(Lane("a"), 6);
        Assert.Equal(LookWindowState.Shown, _window.State);
    }

    private static LookScene Lane(string id) => new(id, id, null, null);

    private Task Run(Action action)
    {
        try { action(); }
        catch (Exception error) { return Task.FromException(error); }
        if (!_isSlow) return Task.CompletedTask;
        _waiting.Add(new TaskCompletionSource());
        return _waiting[^1].Task;
    }
}
