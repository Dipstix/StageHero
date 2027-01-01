using StageHero.Figures;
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
    public void A_light_lies_on_the_lane_and_nowhere_else()
    {
        // Blue on the left half, more than 2 away.
        var floor = MakeFloor((_, _) => (40, 40, 40));
        var (usual, lit) = (Draw(floor), Draw(floor, light: (away, across, line) =>
        {
            for (var i = 0; i < line.Length; i++) line[i] = new Glow(new Paint(20, 40, 200), across[i] < 0 && away > 2 ? 0.5 : 0);
        }));
        var (before, after) = (At(usual, 400, 220), At(lit, 400, 220));
        var expected = new Glow(new Paint(20, 40, 200), 0.5).On(Paint.Grey(40));
        Assert.Equal((40, 40, 40), (before.Red, before.Green, before.Blue));
        Assert.InRange(after.Red, expected.Red - 1, expected.Red + 1);
        Assert.InRange(after.Green, expected.Green - 1, expected.Green + 1);
        Assert.InRange(after.Blue, expected.Blue - 1, expected.Blue + 1);
        Assert.Equal(At(usual, 560, 220), At(lit, 560, 220)); // the right half
        Assert.Equal(At(usual, 400, 20), At(lit, 400, 20)); // nearer
        Assert.Equal(At(usual, 110, 60), At(lit, 110, 60)); // the rail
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

    /// <summary>The game does that with its own notes too.</summary>
    [Fact]
    public void In_the_light_of_Stage_Power_all_notes_have_the_same_colour()
    {
        var asked = new HashSet<int>();
        Draw(light: (_, _, line) => line.Clear(), note: (color, _, _) => { asked.Add(color); return (1, 2, 3); });
        Assert.Equal(new[] { NoteArt.PowerColor }, asked);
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

    private static byte[] Draw(Floor? floor = null, LightLine? light = null, Func<int, double, double, (byte, byte, byte)>? note = null, double seconds = 0)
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
    private int _forgotten;

    public LookWindowTests()
    {
        foreach (var id in new[] { "a", "b" }) _art[id] = new LookArt { Floor = () => { _floors++; return LaneFrameTests.MakeFloor((_, _) => (1, 2, 3)); } };
        _window = new LookWindow(id => _art.GetValueOrDefault(id), _ => _shown++, _errors.Add, new[] { "a", "b" }, () => _forgotten++, Run);
    }

    [Theory]
    [InlineData(LookKind.Lane, "new", "notes", "power")]
    [InlineData(LookKind.Notes, "lane", "new", "power")]
    [InlineData(LookKind.Power, "lane", "notes", "new")]
    [InlineData(LookKind.Fire, "lane", "notes", "power", "new")]
    public void The_selected_look_is_shown_with_what_the_player_wears(LookKind kind, string lane, string notes, string? power, string fire = "fire") =>
        Assert.Equal(new LookScene("new", lane, notes, power, fire), LookScene.For(new Looks.Look("new", kind, "New", ""), new Worn("lane", "notes", "power", "fire")));

    [Fact]
    public void It_moves_at_an_even_pace_and_makes_each_floor_once()
    {
        for (var frame = 0; frame < 120; frame++) _window.Update(Lane("a"), frame / 120.0);
        Assert.Equal((LookWindowState.Shown, 2), (_window.State, _floors)); // the other one is made for later
        Assert.InRange(_shown, 25, 31);
        _window.Update(Lane("b"), 1.1);
        _window.Update(Lane("a"), 1.2);
        Assert.Equal((LookWindowState.Shown, 2), (_window.State, _floors));
    }

    [Fact]
    public void The_picture_before_does_not_stay_for_long()
    {
        _window.Update(Lane("a"), 0);
        _window.Update(Lane("a"), 0.01); // makes the other floor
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
        MakeFloors();
        _isSlow = true;
        _window.Update(Lane("a"), 1);
        _window.Update(Lane("b"), 1.1);
        _window.Update(Lane("b"), 2);
        Assert.Equal((LookWindowState.Loading, 1), (_window.State, _waiting.Count));
        _waiting[0].SetResult();
        _window.Update(Lane("b"), 3);
        Assert.Equal((0, 2), (_shown, _waiting.Count));
    }

    [Fact]
    public void Floors_are_made_one_by_one_with_the_one_that_is_needed_first()
    {
        _isSlow = true;
        _window.Update(Lane("b"), 0);
        _window.Update(Lane("a"), 1); // the player went on
        Assert.Equal((LookWindowState.Loading, 1), (_window.State, _floors));
        _waiting[0].SetResult();
        _window.Update(Lane("a"), 2);
        Assert.Equal((LookWindowState.Loading, 2, 0), (_window.State, _floors, _shown));
        _isSlow = false;
        _waiting[1].SetResult();
        _window.Update(Lane("a"), 3);
        Assert.Equal((LookWindowState.Shown, 2, 1), (_window.State, _floors, _shown));
    }

    [Fact]
    public void The_real_looks_have_art_that_is_the_same_as_on_the_highway()
    {
        var arts = new LookArts(pulses: true, (_, _) => throw new InvalidOperationException());
        Assert.All(LookCatalogue.Ready, look => Assert.True(look.Effects.Count > 0 || arts.Of(look.Id) is not null));
        Assert.Null(arts.Of("notes.unknown"));

        var (floor, whole) = (arts.Of("lane.garage")!.Floor!(), LaneArt.Draw("lane.garage"));
        Assert.InRange(floor.Pixels.Bytes.Length, 1, whole.Bytes.Length * 0.6);
        Assert.InRange(floor.AcrossAt(0), -LaneArt.HalfWidth - 0.1, -LaneArt.HalfWidth);
        Assert.InRange(floor.AcrossAt(floor.Pixels.Width - 1), LaneArt.HalfWidth, LaneArt.HalfWidth + 0.15);
        foreach (var (column, row) in new[] { (0, 0), (100, 700), (floor.Pixels.Width - 1, LaneArt.Height - 1) })
        {
            var inWhole = Enumerable.Range(0, LaneArt.Width).Single(each => Math.Abs(LaneArt.AcrossAt(each) - floor.AcrossAt(column)) < 1e-9);
            Assert.Equal(whole.Bytes.Skip((row * LaneArt.Width + inWhole) * 4).Take(3), floor.Pixels.Bytes.Skip((row * floor.Pixels.Width + column) * 4).Take(3));
        }
    }

    [Fact]
    public void Each_kind_of_notes_has_its_own_picture_in_the_window()
    {
        var arts = new LookArts(pulses: true, (_, _) => throw new InvalidOperationException());
        var points = Enumerable.Range(0, 5 * 21 * 21).Select(i => (Color: i % 5, Right: i / 5 % 21 / 10.0 - 1, Up: i / 105 / 10.0 - 1)).ToList();
        var pictures = NoteArt.Ids.ToDictionary(id => id, id => points.Select(at => arts.Of(id)!.Note!(at.Color, at.Right, at.Up)).ToList());

        Assert.All(NoteArt.Ids, id => Assert.Equal(points.Select(at => NoteArt.FromAbove(id, at.Color, at.Right, at.Up)).Select(paint => ((byte)paint.Red, (byte)paint.Green, (byte)paint.Blue)), pictures[id]));
        Assert.True(pictures["notes.vinyl"].Zip(pictures["notes.picks"]).Count(pair => pair.First != pair.Second) > points.Count / 10);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Every_light_moves_in_the_window_and_begins_again_unless_the_player_does_not_want_that(bool pulses)
    {
        var arts = new LookArts(pulses, (_, _) => throw new InvalidOperationException());
        Assert.All(PowerArt.Ids, id =>
        {
            var times = Enumerable.Range(0, 20 * 30).Select(i => arts.Of(id)!.Light!(1000 + i / 30.0)).ToList();
            var there = times.Where(light => light is not null).ToList();
            Assert.Equal(pulses, there.Count < times.Count); // it is off for a moment
            Assert.InRange(there.Count, times.Count / 2, times.Count);
            Assert.Equal(pulses, there.Select(light => At(light!)).Distinct().Count() > 20);
            Assert.True(there.Max(light => At(light!).Strength) > 0.3);
        });

        static Glow At(LightLine light)
        {
            var line = new Glow[1];
            light(3, new[] { 0.4 }, line);
            return line[0];
        }
    }

    [Fact]
    public void Something_without_a_lane_has_the_whole_picture_and_moves_too()
    {
        var times = new List<double>();
        _art["guitar"] = new LookArt { Whole = (seconds, pixels) => { times.Add(seconds); Assert.Equal(LaneFrame.Width * LaneFrame.Height * 4, pixels.Length); } };
        for (var frame = 0; frame < 10; frame++) _window.Update(new LookScene("guitar", null, null, null), 1 + frame * 0.1);
        Assert.Equal((LookWindowState.Shown, 10, 10), (_window.State, _shown, times.Distinct().Count()));
        _window.Update(Lane("a"), 3);
        _window.Update(new LookScene("guitar", null, null, null), 4);
        Assert.Equal((0, 0), (times[0], times[^1])); // it begins again each time
    }

    [Fact]
    public void A_guitar_is_never_seen_under_the_name_of_another()
    {
        foreach (var id in new[] { "guitar", "other" }) _art[id] = new LookArt { Whole = (_, _) => { } };
        MakeFloors();
        _window.Update(new LookScene("guitar", null, null, null), 1);
        Assert.Equal(LookWindowState.Shown, _window.State);
        _isSlow = true;
        _window.Update(new LookScene("other", null, null, null), 2);
        Assert.Equal(LookWindowState.Loading, _window.State);
        _waiting[0].SetResult();
        _window.Update(new LookScene("other", null, null, null), 2.1);
        Assert.Equal(LookWindowState.Shown, _window.State);
        _window.Update(Lane("a"), 3);
        Assert.Equal(LookWindowState.Loading, _window.State);
    }

    [Fact]
    public void A_lane_is_never_seen_under_the_name_of_a_guitar()
    {
        _art["guitar"] = new LookArt { Whole = (_, _) => { } };
        MakeFloors();
        _window.Update(Lane("a"), 1);
        Assert.Equal(LookWindowState.Shown, _window.State);
        _isSlow = true;
        _window.Update(new LookScene("guitar", null, null, null), 2);
        Assert.Equal(LookWindowState.Loading, _window.State);
    }

    [Fact]
    public void A_guitar_gets_fewer_pictures_because_each_is_more_work()
    {
        _art["guitar"] = new LookArt { Whole = (_, _) => { } };
        for (var frame = 0; frame < 120; frame++) _window.Update(new LookScene("guitar", null, null, null), frame / 120.0);
        Assert.InRange(_shown, 17, 21);
    }

    [Fact]
    public void Each_guitar_has_its_own_picture_and_all_share_the_memory_until_the_shop_closes()
    {
        var opened = new List<(string Boss, GuitarRoom Room)>();
        var place = new System.Numerics.Vector3[] { new(0, 0, 0), new(1, 0, 0), new(0, 1, 0) };
        var dots = PicturePixels.Drawn(4, 4, _ => { });
        var arts = new LookArts(pulses: true, (boss, room) =>
        {
            opened.Add((boss, room));
            return new GuitarFrame(new GuitarShape(place, place, new System.Numerics.Vector2[3], new[] { 0, 1, 2 }), dots, dots, room);
        });
        var (keith, goldie) = (arts.Of("guitar.keith")!.Whole!, arts.Of("guitar.goldie")!.Whole!);
        var pixels = new byte[LaneFrame.Width * LaneFrame.Height * 4];
        foreach (var paint in new[] { keith, keith, goldie, goldie }) paint(0, pixels);
        Assert.Equal(new[] { "keith", "goldie" }, opened.Select(guitar => guitar.Boss));
        Assert.Same(opened[0].Room, opened[1].Room);

        arts.Forget();
        goldie(0, pixels);
        Assert.Equal("goldie", opened[2].Boss);
        Assert.NotSame(opened[0].Room, opened[2].Room);
    }

    [Fact]
    public void What_only_the_open_shop_needs_is_forgotten_once_and_never_during_the_work()
    {
        _window.Update(null, 0);
        Assert.Equal(0, _forgotten); // there was nothing yet
        _isSlow = true;
        _window.Update(Lane("a"), 1);
        _waiting[0].SetResult(); // the floor
        _window.Update(Lane("a"), 2);
        _window.Update(null, 3);
        _window.Update(null, 4);
        Assert.Equal(0, _forgotten); // the picture is still being made
        foreach (var work in _waiting.Skip(1)) work.SetResult();
        _window.Update(null, 5);
        _window.Update(null, 6);
        Assert.Equal((1, 0), (_forgotten, _shown));
    }

    [Fact]
    public void The_shop_can_be_closed_in_the_middle_of_the_work_and_keeps_its_floors()
    {
        _isSlow = true;
        _window.Update(Lane("a"), 0);
        _window.Update(null, 1);
        _waiting[0].SetResult();
        _isSlow = false;
        _window.Update(null, 2);
        Assert.Equal((LookWindowState.Nothing, 0, 1), (_window.State, _shown, _floors));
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

    [Fact]
    public void A_worn_lane_that_fails_is_named_once_and_the_other_looks_are_shown_without_it()
    {
        _art["bad"] = new LookArt { Floor = () => throw new InvalidOperationException("no paint") };
        _art["power"] = new LookArt { Light = _ => null };
        for (var now = 1; now < 5; now++) _window.Update(new LookScene("power", "bad", null, "power"), now);
        Assert.Equal(LookWindowState.Shown, _window.State);
        Assert.Contains("'bad'", _errors.Single());

        _window.Update(Lane("bad"), 6);
        _window.Update(Lane("bad"), 7);
        Assert.Equal(LookWindowState.Nothing, _window.State);
        Assert.Single(_errors);
        for (var now = 8; now < 10; now++) _window.Update(Lane("a"), now);
        Assert.Equal((LookWindowState.Shown, 1), (_window.State, _errors.Count));
    }

    private void MakeFloors()
    {
        for (var now = 0.0; _floors < 2; now += 0.01) _window.Update(Lane("a"), now);
        _shown = 0;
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
