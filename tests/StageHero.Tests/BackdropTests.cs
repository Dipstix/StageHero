using StageHero.Backdrops;
using StageHero.Careers;
using StageHero.Play;
using Xunit;

namespace StageHero.Tests;

public sealed class BackdropTests
{
    private static readonly double[] Screens = { 16 / 9d, 16 / 10d, 21 / 9d, 32 / 9d, 4 / 3d };

    private static IEnumerable<Painting> Paintings => Gallery.Pages.Concat(SceneDirections.All.Select(direction => direction.Painting));

    /// <summary>Beyond its edge there is nothing, and that would show as a smear.</summary>
    [Fact]
    public void The_camera_never_looks_past_the_edge_of_a_painting()
    {
        foreach (var painting in Gallery.Pages)
            for (var age = 0d; age < painting.Seconds * 3; age += 0.5) AssertInside(painting.OnPage(age), painting);
        foreach (var direction in SceneDirections.All)
            foreach (var shot in direction.Shots)
                for (var part = 0d; part <= 1; part += 0.1) AssertInside(View.Between(shot.From, shot.To, part), direction.Painting);

        static void AssertInside(View view, Painting painting)
        {
            var inside = view.Inside();
            Assert.InRange(Math.Abs(view.X - inside.X) + Math.Abs(view.Y - inside.Y) + Math.Abs(view.Size - inside.Size), 0, 1e-9);
            foreach (var screen in Screens)
                foreach (var depth in new[] { 0, 0.5, 1 })
                {
                    var (x, y, width, height) = view.At(depth, painting.Parallax, screen);
                    Assert.InRange(width, 0.3, 1.0001);
                    Assert.True(x - width / 2 >= -1e-4 && x + width / 2 <= 1.0001 && y - height / 2 >= -1e-4 && y + height / 2 <= 1.0001, $"{painting.Name} at depth {depth} on {screen:F2}: {view}");
                }
        }
    }

    [Fact]
    public void Near_things_move_more_than_far_ones()
    {
        var (far, _, farSize, _) = new View(0.53, 0.5, 0.9).At(0, 0.8, Painting.Aspect);
        var (near, _, nearSize, _) = new View(0.53, 0.5, 0.9).At(1, 0.8, Painting.Aspect);
        Assert.Equal((0.518, 0.542), (far, near), new Close());
        Assert.True(farSize > nearSize);
        Assert.Equal((0.5f, 0.5f, 1f, 1f), new View(0.5, 0.5, 1).At(1, 0.8, Painting.Aspect));
    }

    /// <summary>What would tear a painting is how far its parts slide over each other, and tools/pictures only paints that much behind the edges.</summary>
    [Fact]
    public void Things_never_slide_farther_over_each_other_than_there_is_paint_behind_them()
    {
        const double most = 40 * 1.6 / 1280; // REACH in pack.py
        foreach (var painting in Gallery.Pages)
            for (var age = 0d; age < painting.Seconds; age += 0.5) AssertSmall(painting.OnPage(age), painting);
        foreach (var direction in SceneDirections.All)
            foreach (var shot in direction.Shots) { AssertSmall(shot.From, direction.Painting); AssertSmall(shot.To, direction.Painting); }

        static void AssertSmall(View view, Painting painting)
        {
            // At the side of the screen, where a camera that is closer adds to it, and at an edge between things that are half of all depth apart.
            var (far, _, farSize, _) = view.At(0, painting.Parallax, Painting.Aspect);
            var (near, _, nearSize, _) = view.At(1, painting.Parallax, Painting.Aspect);
            Assert.InRange((Math.Abs(near - far) + (farSize - nearSize) / 2) / 2, 0, most);
        }
    }

    [Fact]
    public void The_camera_gets_there_softly_and_at_the_same_time_with_any_frame_rate()
    {
        var (from, to) = (new View(0.5, 0.5, 0.95), new View(0.54, 0.48, 0.85));
        View After(double seconds, double step)
        {
            var camera = new Camera();
            camera.Follow(from, 2, 0);
            for (var now = step; now < seconds + step / 2; now += step) camera.Follow(to, 2, now);
            return camera.Now;
        }

        Assert.Equal(After(1, 1 / 30d).X, After(1, 1 / 240d).X, 4);
        Assert.Equal(to.X, After(5, 1 / 60d).X, 4);
        Assert.InRange(After(0.1, 1 / 100d).X, 0.5, 0.502); // it does not jump off
        Assert.InRange(After(2, 1 / 60d).X, 0.533, 0.54);
        for (var seconds = 0.1; seconds < 4; seconds += 0.1) Assert.InRange(After(seconds, 1 / 60d).Size, 0.85, 0.95); // and never goes too far

        var late = new Camera();
        late.Follow(from, 2, 0);
        Assert.InRange(late.Follow(to, 2, 9).X, 0.5, 0.502); // the game stood still for a while
    }

    [Fact]
    public void Every_scene_has_a_painting_and_a_camera_that_fit_its_lines()
    {
        Assert.Equal(LastSignalScenes.All.Count, SceneDirections.All.Count);
        for (var i = 0; i < LastSignalScenes.All.Count; i++)
        {
            var (scene, direction) = (LastSignalScenes.All[i], SceneDirections.All[i]);
            Assert.Equal(($"story-{i}", direction), (direction.Painting.Name, SceneDirections.Of(scene)));
            var last = scene.Lines.Count + 2;
            Assert.Equal(0, direction.Shots[0].Moment);
            Assert.Equal(direction.Shots.Select(shot => shot.Moment).Distinct().OrderBy(moment => moment), direction.Shots.Select(shot => shot.Moment));
            Assert.All(direction.Shots, shot => Assert.InRange(shot.Moment, 0, last));
        }

        Assert.Null(SceneDirections.Of(LastSignalScenes.All[0] with { Title = "Another story" }));
        Assert.Equal(Paintings.Count(), Paintings.Select(painting => painting.Name).Distinct().Count());
    }

    [Fact]
    public void The_camera_moves_all_the_time_without_a_jump_that_is_too_big()
    {
        foreach (var (scene, i) in LastSignalScenes.All.Select((scene, i) => (scene, i)))
        {
            var run = new SceneRun(new[] { new ScenePage(scene, null, null, i, 7) }, 0);
            var direction = SceneDirections.All[i];
            var before = direction.LookAt(run, 0);
            Assert.Equal(direction.Shots[0].From.Inside(), before);
            for (var now = 0.1; now < 40; now += 0.1)
            {
                var look = direction.LookAt(run, now);
                Assert.InRange(Math.Abs(look.X - before.X), 0, 0.05);
                Assert.InRange(Math.Abs(look.Size - before.Size), 0, 0.13);
                before = look;
            }

            Assert.Equal(direction.Shots[^1].To.Inside(), before);
        }
    }

    [Fact]
    public void A_campaign_can_have_its_own_picture_behind_its_songs_and_the_others_share_one()
    {
        Assert.Equal("last-signal", Gallery.For(ModPage.Campaign, Campaign.TheLastSignal.Key).Name);
        Assert.Equal(new[] { "guitar-hero-1", "guitar-hero-2", "guitar-hero-3", "backstage", "backstage", "backstage", "backstage", "backstage" }, GhCareer.All.Select(career => Gallery.For(ModPage.Campaign, Path.GetFileNameWithoutExtension(career.FileName)).Name));
        Assert.Equal("backstage", Gallery.For(ModPage.Campaign, "another-one").Name);
        foreach (var page in Enum.GetValues<ModPage>().Where(page => page != ModPage.Campaign)) Assert.Equal("backstage", Gallery.For(page, "career").Name);
    }

    /// <summary>A build without them still works, so nothing else would tell that a file has a wrong name.</summary>
    [Fact]
    public void All_files_of_paintings_belong_to_one_and_are_complete()
    {
        var files = typeof(PaintingFiles).Assembly.GetManifestResourceNames().Where(name => name.StartsWith("StageHero.Paintings.")).ToList();
        var known = Paintings.Where(painting => PaintingFiles.Has(painting.Name)).Select(painting => painting.Name).ToList();
        Assert.Equal(files.OrderBy(name => name), known.SelectMany(name => PaintingFiles.Endings.Select(ending => $"StageHero.Paintings.{name}.{ending}")).OrderBy(name => name));
        foreach (var name in known)
        {
            var painting = PaintingFiles.Read(name);
            Assert.InRange(painting.Color.Width, 1920, 2560);
            Assert.All(new[] { painting.Color, painting.Behind, painting.Cut, painting.Depth, painting.Mask }, picture => Assert.Equal(Painting.Aspect, picture.Width / (double)picture.Height, 2));
        }

        Assert.False(PaintingFiles.Has("nothing"));
    }

    private sealed class Close : IEqualityComparer<(double, double)>
    {
        public bool Equals((double, double) a, (double, double) b) => Math.Abs(a.Item1 - b.Item1) < 1e-4 && Math.Abs(a.Item2 - b.Item2) < 1e-4;

        public int GetHashCode((double, double) pair) => 0;
    }
}
