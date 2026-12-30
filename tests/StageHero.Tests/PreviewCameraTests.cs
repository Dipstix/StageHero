using System.Numerics;
using StageHero.Characters;
using Xunit;

namespace StageHero.Tests;

public class PreviewCameraTests
{
    private const float Wide = 520f / 788f;
    private const float Frame = 1 / 60f;

    /// <summary>The head, both hands, the hips, the feet and the head of the guitar.</summary>
    private static readonly Vector3[] Bones = { new(0, 1.55f, 0.05f), new(-0.45f, 1.2f, 0.35f), new(0.15f, 1, 0.35f), new(0, 0.95f, 0), new(-0.2f, 0.08f, 0), new(0.2f, 0.08f, 0), new(-0.85f, 1.45f, 0.33f) };

    private static readonly Dictionary<string, Vector3[]> People = new()
    {
        ["someone small"] = Someone(1.61f, new Vector3(0.36f, 1, 0.2f)),
        ["someone tall"] = Someone(1.95f, new Vector3(0.36f, 1.1f, 0.2f)),
        ["organ pipes"] = Someone(1.75f, new Vector3(-0.36f, 1.7f, -0.35f), new Vector3(0.36f, 1.7f, -0.35f), new Vector3(0, 1.86f, -0.3f)),
        ["a cape"] = Someone(1.75f, new Vector3(-0.35f, 0.4f, -0.15f), new Vector3(0.4f, 0.4f, -0.15f)),
        ["a crown"] = Someone(1.7f, new Vector3(0, 2.02f, 0), new Vector3(-0.95f, 1.6f, 0.37f)),
    };

    public static TheoryData<string, double> AllMoments()
    {
        var all = new TheoryData<string, double>();
        foreach (var name in People.Keys) foreach (var start in new[] { 0, 1.1, 2.3, 3.9, 5.2, 7.7 }) all.Add(name, start);
        return all;
    }

    [Theory]
    [MemberData(nameof(AllMoments))]
    public void Someone_stays_as_big_as_they_were_and_inside_while_they_lean(string name, double start)
    {
        var (camera, height) = (new PreviewCamera(Wide), 0f);
        var (before, speed) = (0f, 0f);
        for (var i = 0; i < 40 / Frame; i++)
        {
            var seconds = i * Frame;
            var now = Moved(People[name], start + seconds);
            if (i == 0)
            {
                camera.Begin(PreviewCamera.Sides.Select(side => Look(now, side)).ToList());
                height = camera.Lens.Height;
            }

            camera.Turn(seconds);
            var guide = Look(Moved(Bones, start + seconds), camera.Lens);
            if (i % 30 == 0) camera.Learn(Look(now, camera.Lens), guide);
            camera.Follow(guide, Frame);

            Assert.Equal(height, camera.Lens.Height);
            var (left, right, top) = camera.InPicture(Look(now, camera.Lens));
            Assert.InRange(left, 0.005f, 0.5f);
            Assert.InRange(right, 0.5f, 0.995f);
            Assert.InRange(top, 0f, 0.985f);
            Assert.InRange((top - PreviewLens.Floor) * height / People[name].Max(point => point.Y), 0.97f, 1.04f);
            if (i > 0)
            {
                var moved = (camera.Lens.Middle - before) / Frame;
                Assert.InRange(Math.Abs(moved), 0, PreviewCamera.Fastest);
                if (i > 1) Assert.InRange(Math.Abs(moved - speed), 0, 0.12f); // no jerks
                speed = moved;
            }

            before = camera.Lens.Middle;
        }

        Assert.InRange(camera.Nearest, 0.005f, 0.2f);
        Assert.InRange(People[name].Max(point => point.Y) / height, 0.76f, 0.91f);
    }

    [Fact]
    public void Small_people_still_look_smaller()
    {
        var before = 0f;
        foreach (var top in new[] { 1.45f, 1.6f, 1.77f, 2f, 2.4f })
        {
            var part = top / HeightFor(new PreviewFrame(-0.5f, 0.5f, top));
            Assert.InRange(part, 0.78f, 0.901f);
            Assert.True(part > before);
            before = part - 0.001f;
        }
    }

    [Fact]
    public void The_window_shows_more_for_a_long_guitar_but_not_without_end()
    {
        Assert.True(HeightFor(new PreviewFrame(-0.6f, 0.9f, 1.8f)) * Wide > 1.55f);
        Assert.InRange(HeightFor(new PreviewFrame(-30f, 40f, 90f)), 2f, 3f);
        Assert.InRange(HeightFor(new PreviewFrame(0f, 0f, 0f)), 0.9f, 2f);
    }

    [Fact]
    public void Someone_who_does_not_fit_is_in_the_middle()
    {
        var camera = Watch(new PreviewFrame(-3f, 1f, 1.8f));
        Assert.Equal(-1f, camera.Lens.Middle, 3);
        camera.Follow(new PreviewFrame(-2.9f, 1.1f, 1.8f), Frame);
        Assert.Equal(-0.9f, camera.Lens.Middle, 3);
    }

    [Fact]
    public void Someone_who_jumps_aside_faster_than_the_camera_goes_stays_inside()
    {
        var camera = Watch(new PreviewFrame(-0.6f, 0.6f, 1.5f));
        for (var i = 1; i <= 30; i++)
        {
            var jump = Math.Min(0.4f, 2f * i * Frame);
            var now = new PreviewFrame(-0.6f + jump, 0.6f + jump, 1.5f);
            camera.Follow(now, Frame);
            var (left, right, _) = camera.InPicture(now);
            Assert.InRange(left, 0.015f, 0.5f);
            Assert.InRange(right, 0.5f, 0.985f);
        }
    }

    [Fact]
    public void The_camera_does_not_hurry_while_nobody_is_near_the_edge()
    {
        var camera = Watch(new PreviewFrame(-0.3f, 0.3f, 1.8f));
        for (var i = 0; i < 60; i++)
        {
            var before = camera.Lens.Middle;
            camera.Follow(new PreviewFrame(-0.05f, 0.55f, 1.8f), Frame);
            Assert.InRange(Math.Abs(camera.Lens.Middle - before), 0, PreviewCamera.Fastest * Frame + 0.0001f);
        }
    }

    [Fact]
    public void The_first_picture_knows_how_much_further_someone_goes_than_their_guide()
    {
        var camera = new PreviewCamera(Wide);
        var (all, guide) = (new PreviewFrame(-0.7f, 0.5f, 1.8f), new PreviewFrame(-0.3f, 0.4f, 1.6f));
        camera.Begin(new[] { all });
        camera.Learn(all, guide);
        camera.Follow(guide, Frame);
        Assert.Equal(-0.1f, camera.Lens.Middle, 3);
    }

    [Fact]
    public void The_camera_comes_to_rest_where_someone_stands_still_again()
    {
        var camera = Watch(new PreviewFrame(-0.4f, 0.4f, 1.8f));
        for (var i = 0; i < 120; i++)
        {
            camera.Follow(new PreviewFrame(-0.3f, 0.5f, 1.8f), Frame);
            Assert.InRange(camera.Lens.Middle, 0f, 0.105f);
        }

        Assert.Equal(0.1f, camera.Lens.Middle, 3);
    }

    [Fact]
    public void A_long_frame_or_none_at_all_does_no_harm()
    {
        var camera = Watch(new PreviewFrame(-0.4f, 0.4f, 1.8f));
        camera.Follow(new PreviewFrame(-0.3f, 0.5f, 1.8f), 0);
        Assert.Equal(0, camera.Lens.Middle);
        camera.Follow(new PreviewFrame(-0.3f, 0.5f, 1.8f), 3);
        Assert.Equal(0.1f, camera.Lens.Middle, 3);
    }

    [Fact]
    public void Points_are_measured_from_the_feet()
    {
        var frame = PreviewFrame.Of(new Vector3[] { new(0, 0, 0), new(0, 1, 0) }, Matrix4x4.CreateScale(2) * Matrix4x4.CreateTranslation(0.5f, -0.1f, 0), new PreviewLens(0, 0, 2));
        Assert.InRange(frame.Left, 0.49f, 0.5f);
        Assert.InRange(frame.Right, 0.5f, 0.52f);
        Assert.InRange(frame.Top, 1.88f, 1.93f);
    }

    /// <summary>The camera is 6.314 m away, 0.1 m aside, and looks 6 degrees down at 0.86 m above the feet.</summary>
    [Fact]
    public void A_point_in_front_of_the_body_looks_bigger()
    {
        var frame = Look(new Vector3[] { new(0.3f, 1, 0.4f) }, new PreviewLens(0, 0.1f, 2));
        Assert.Equal((0.314, 0.314, 0.9642), (Math.Round(frame.Left, 4), Math.Round(frame.Right, 4), Math.Round(frame.Top, 4)));
    }

    /// <summary>The neck of the guitar is on the side of -X, and in front of the body.</summary>
    [Fact]
    public void The_neck_takes_less_room_when_it_comes_towards_the_camera()
    {
        var neck = new Vector3[] { new(-0.9f, 1.5f, 0.35f) };
        Assert.True(Look(neck, new PreviewLens(PreviewCamera.Turned, 0, 2)).Left > Look(neck, new PreviewLens(0, 0, 2)).Left + 0.1f);
        Assert.True(PreviewLensDepth(PreviewCamera.Turned) > PreviewLensDepth(0));

        float PreviewLensDepth(float turn) => Vector3.Transform(neck[0], new PreviewLens(turn, 0, 2).From(Matrix4x4.Identity)).Z;
    }

    private static Vector3[] Someone(float top, params Vector3[] more) =>
        new Vector3[] { new(0, top, 0.03f), new(-0.48f * top, 0.84f * top, 0.35f), new(0.33f, 0.85f, 0.25f), new(0.36f, 1.1f, 0), new(-0.25f, 0, 0.1f), new(0.25f, 0, 0.1f) }.Concat(more).ToArray();

    /// <summary>The feet stay, and what is above them leans 0.15 m to each side and turns.</summary>
    private static Vector3[] Moved(Vector3[] points, double seconds)
    {
        var lean = 0.15f * (float)Math.Sin(seconds * 2 * Math.PI / 4.3);
        var turn = 5f * MathF.PI / 180f * (float)Math.Sin(seconds * 2 * Math.PI / 6.1);
        return points.Select(point =>
        {
            var part = Math.Min(1f, point.Y / 1.2f);
            return Vector3.Transform(point, Matrix4x4.CreateRotationY(turn * part)) + new Vector3(lean * part, 0, 0);
        }).ToArray();
    }

    private static PreviewFrame Look(Vector3[] points, PreviewLens lens) => PreviewFrame.Of(points, Matrix4x4.Identity, lens);

    private static float HeightFor(PreviewFrame frame)
    {
        var camera = new PreviewCamera(Wide);
        camera.Begin(new[] { frame });
        return camera.Lens.Height;
    }

    /// <summary>With everything of them in view from the start.</summary>
    private static PreviewCamera Watch(PreviewFrame frame)
    {
        var camera = new PreviewCamera(Wide);
        camera.Begin(new[] { frame });
        camera.Learn(frame, frame);
        camera.Follow(frame, Frame);
        return camera;
    }
}
