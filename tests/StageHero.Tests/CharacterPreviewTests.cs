using System.Numerics;
using StageHero.Characters;
using Xunit;

namespace StageHero.Tests;

public class CharacterPreviewTests
{
    private const double Frame = 0.02;
    private const float Wide = 0.66f;

    private static readonly Pick Ada = new("ada", null), AdaWithRed = new("ada", "red"), Bo = new("bo", null), Usual = new(null, null), Keith = new(null, null, "keith");

    private readonly Stage _stage = new();
    private readonly List<string> _log = new();
    private readonly List<string> _errors = new();
    private readonly Preview _preview;
    private double _now = 100;

    public CharacterPreviewTests() => _preview = new Preview(_stage, _log.Add, _errors.Add);

    [Fact]
    public void Nobody_is_loaded_while_the_page_is_closed()
    {
        Run(null, 5);
        Assert.Empty(_stage.Loads);
        Assert.Equal(0, _stage.Releases);
        Assert.Empty(_log);
    }

    [Fact]
    public void Someone_is_loaded_after_a_rest_and_shown_once_everything_has_settled()
    {
        Run(Ada, Preview.Rest - 0.05);
        Assert.Empty(_stage.Loads);
        Run(Ada, 0.1);
        Assert.Equal(new[] { Ada }, _stage.Loads);

        _stage.Next = PreviewLoad.Ready;
        Run(Ada, Preview.Settle - 0.05);
        Assert.Equal((PreviewState.Loading, 0), (_preview.State, _stage.Filmed));
        Run(Ada, 0.2);
        Assert.Equal(PreviewState.Shown, _preview.State);
        Assert.True(_stage.Filmed > 0);
        Assert.Single(_stage.Loads);
    }

    [Fact]
    public void The_first_row_shows_the_usual_character()
    {
        Show(Usual);
        Assert.Equal(Usual, _stage.There);
        Assert.Contains(_log, line => line.Contains("the usual character"));
    }

    [Fact]
    public void Nobody_is_loaded_while_the_player_strums_past()
    {
        foreach (var pick in new[] { Ada, Bo, Usual, AdaWithRed, Ada, Bo }) Run(pick, 0.1);
        Assert.Empty(_stage.Loads);
        Run(Bo, 0.3);
        Assert.Equal(new[] { Bo }, _stage.Loads);
    }

    [Theory]
    [InlineData("bo", null)]
    [InlineData("ada", "red")]
    public void The_next_one_comes_when_the_one_before_is_gone(string character, string? guitar)
    {
        var next = new Pick(character, guitar);
        Show(Ada);
        Run(next, Frame);
        Assert.Equal(PreviewState.Loading, _preview.State); // the text is already about someone else
        Show(next);
        Assert.Equal(next, _stage.There);
        Assert.Equal(1, _stage.Most);
    }

    [Fact]
    public void Coming_straight_back_does_not_load_anyone_again()
    {
        Show(Ada);
        Run(Bo, 0.1);
        Run(Ada, Frame);
        Assert.Equal(PreviewState.Shown, _preview.State);
        Run(Ada, 1);
        Assert.Single(_stage.Loads);
        Assert.Equal(0, _stage.Clears);
    }

    [Fact]
    public void A_load_that_is_not_wanted_any_more_is_stopped_and_waited_for()
    {
        Run(Ada, 0.5);
        Run(Bo, 1);
        Assert.Equal((1, 1), (_stage.Loads.Count, _stage.Stops));

        _stage.Next = PreviewLoad.Stopped;
        Run(Bo, 2 * Frame);
        Assert.Equal(new[] { Ada, Bo }, _stage.Loads);
        Assert.Equal(1, _stage.Most);
    }

    [Fact]
    public void Someone_who_is_ready_too_late_is_never_shown()
    {
        Run(Ada, 0.5);
        Run(Bo, Frame);
        _stage.Next = PreviewLoad.Ready;
        Run(Bo, Frame);
        Assert.Equal(1, _stage.Clears);
        _stage.Next = PreviewLoad.Running;
        Run(Bo, 0.5);
        Assert.Equal((Bo, PreviewState.Loading, 1), (_stage.There, _preview.State, _stage.Most));
    }

    [Fact]
    public void A_stopped_load_is_begun_again_if_the_player_comes_back()
    {
        Run(Ada, 0.5);
        Run(Bo, 0.1);
        Run(Ada, 0.1);
        _stage.Next = PreviewLoad.Stopped;
        Run(Ada, Frame);
        Show(Ada);
        Assert.Equal(new[] { Ada, Ada }, _stage.Loads);
    }

    [Fact]
    public void Everything_goes_when_the_page_closes()
    {
        Show(Ada);
        Run(null, Frame);
        Assert.Null(_stage.There);
        Run(null, 1);
        Assert.Equal((1, 1), (_stage.Clears, _stage.Releases));
        Assert.Contains("closed, with 0 left", _log[^1]);

        Show(Ada); // and it comes again
        Assert.Equal(2, _stage.Loads.Count);
    }

    [Fact]
    public void Closing_the_page_during_a_load_takes_everything_away_after_it()
    {
        Run(Ada, 0.5);
        Run(null, 0.5);
        Assert.Equal((1, 0), (_stage.Stops, _stage.Releases));
        _stage.Next = PreviewLoad.Stopped;
        Run(null, 1);
        Assert.Equal((null, 1), (_stage.There, _stage.Releases));
    }

    [Theory]
    [InlineData(nameof(IPreviewStage.Load))]
    [InlineData(nameof(IPreviewStage.Check))]
    [InlineData(nameof(IPreviewStage.Film))]
    [InlineData(nameof(IPreviewStage.Clear))]
    public void It_is_off_for_good_if_something_fails(string broken)
    {
        _stage.Broken = broken;
        _stage.Next = PreviewLoad.Ready;
        Run(Ada, 1);
        Run(Bo, 1);
        Assert.Equal(PreviewState.Off, _preview.State);
        Assert.Equal(1, _stage.Releases);
        Assert.Contains("broken", _errors.Single());
        Run(null, 1);
        Run(Ada, 1);
        Assert.Equal((1, 1, 1), (_stage.Loads.Count, _stage.Releases, _errors.Count));
    }

    [Fact]
    public void It_says_so_if_it_cannot_be_taken_away()
    {
        _stage.Broken = nameof(IPreviewStage.Release);
        _preview.Release();
        Assert.Contains("broken", _errors.Single());
    }

    [Fact]
    public void Each_step_is_in_the_log_once()
    {
        Show(AdaWithRed);
        Run(AdaWithRed, 5);
        Assert.Collection(_log, line => Assert.Equal("Preview: loading 'ada' with 'red'.", line), line => Assert.Matches("^Preview: 'ada' with 'red' was ready after [0-9]+[.][0-9]{2} s [(]slowest frame 20 ms[)], with 1 in the window[.]$", line));
    }

    [Fact]
    public void People_fill_the_window_and_small_ones_still_look_smaller()
    {
        var before = 0f;
        foreach (var top in new[] { 1.45f, 1.6f, 1.77f, 2f, 2.4f })
        {
            var height = new PreviewFrame(-0.4f, 0.6f, top).Height(Wide);
            var middle = PreviewFrame.MiddleHeight(height);
            Assert.InRange(0f, middle - height / 2f + 0.05f, middle); // with some floor before their feet
            Assert.True(top < middle + height / 2f);
            Assert.InRange(top / height, 0.78f, 0.91f);
            Assert.True(top / height > before);
            before = top / height - 0.001f;
        }
    }

    [Fact]
    public void The_window_shows_more_for_a_long_guitar_but_not_without_end()
    {
        var frame = new PreviewFrame(-0.6f, 0.9f, 1.8f);
        Assert.Equal(0.15f, frame.Middle, 3);
        Assert.True(frame.Height(Wide) * Wide > 1.5f);
        Assert.InRange(new PreviewFrame(-30f, 40f, 90f).Height(Wide), 2f, 3f);
        Assert.InRange(new PreviewFrame(0f, 0f, 0f).Height(Wide), 0.9f, 2f);
    }

    [Fact]
    public void The_window_has_room_for_all_that_someone_does() =>
        Assert.Equal(new PreviewFrame(-0.5f, 0.7f, 1.9f), new PreviewFrame(-0.5f, 0.4f, 1.8f).With(new PreviewFrame(-0.2f, 0.7f, 1.9f)));

    [Theory]
    [InlineData(-9)]
    [InlineData(0)]
    [InlineData(9)]
    public void Nothing_is_cut_off_while_the_camera_goes_around(double degrees)
    {
        // A guitar in front of the body, and organ pipes behind it.
        var points = new Vector3[] { new(-0.85f, 1.4f, 0.4f), new(0.36f, 1.7f, -0.45f), new(0.1f, 1.8f, 0f) };
        var frame = PreviewFrame.Of(points, Matrix4x4.Identity, 9);
        Assert.Equal(1.8f, frame.Top);
        var height = frame.Height(Wide);
        var far = height / 2 / Math.Tan(9 * Math.PI / 180);
        var (sin, cos) = (Math.Sin(degrees * Math.PI / 180), Math.Cos(degrees * Math.PI / 180));
        foreach (var point in points)
        {
            var aside = ((point.X - frame.Middle) * cos - point.Z * sin) * far / (far - point.Z * cos);
            Assert.InRange(Math.Abs(aside), 0, height * Wide / 2 - 0.01);
        }
    }

    [Fact]
    public void Points_are_measured_from_the_feet()
    {
        var frame = PreviewFrame.Of(new Vector3[] { new(0, 0, 0), new(0, 1, 0) }, Matrix4x4.CreateScale(2) * Matrix4x4.CreateTranslation(0.5f, -0.1f, 0), 9);
        Assert.Equal((0f, 0.5f, 1.9f), (frame.Left, frame.Right, frame.Top));
    }

    /// <summary>A boss is only put on in <see cref="IPreviewStage.Check"/>, so without it the player would see someone else.</summary>
    [Fact]
    public void The_next_one_is_not_ready_because_the_one_before_was()
    {
        Show(Ada);
        _stage.Next = PreviewLoad.Running;
        Run(Keith, 2);
        Assert.Equal((Keith, PreviewState.Loading), (_stage.There, _preview.State));
        Assert.True(_stage.Checks > 10);
        _stage.Next = PreviewLoad.Ready;
        Run(Keith, 0.1);
        Assert.Equal(PreviewState.Loading, _preview.State);
        Show(Keith);
    }

    [Fact]
    public void A_locked_boss_only_empties_the_window()
    {
        Show(Ada);
        Run(null, 2, isOpen: true);
        Assert.Equal((null, PreviewState.Loading, 0), (_stage.There, _preview.State, _stage.Releases));
        Assert.DoesNotContain(_log, line => line.Contains("closed"));
        Show(Bo);
        Run(null, 1, isOpen: true);
        Run(null, 1);
        Assert.Equal(1, _stage.Releases);
    }

    [Theory]
    [InlineData(nameof(IPreviewStage.Load))]
    [InlineData(nameof(IPreviewStage.Check))]
    [InlineData(nameof(IPreviewStage.Film))]
    public void A_boss_who_cannot_be_made_is_the_only_one_without_a_picture(string broken)
    {
        Show(Ada);
        Run(null, 1, isOpen: true);
        _stage.Broken = broken;
        Run(Keith, 2);
        Assert.Equal((null, PreviewState.Loading), (_stage.There, _preview.State));
        Assert.Contains("no picture of the boss 'keith'", _errors.Single());
        _stage.Broken = null;
        Show(Bo);
        Run(Keith, 2); // not tried again
        Assert.Equal(new[] { Ada, Keith, Bo }, _stage.Loads);
        Assert.Equal((1, 1), (_errors.Count, _stage.Most));
    }

    /// <summary>What is done in a frame only shows in how late the next one comes.</summary>
    [Fact]
    public void The_slowest_frame_counts_all_the_work_up_to_the_first_picture()
    {
        _stage.Next = PreviewLoad.Running;
        Run(Ada, 0.5);
        _stage.Next = PreviewLoad.Ready;
        Run(Ada, Frame);
        _now += 0.3; // the last part of the work
        Show(Ada);
        Assert.Contains("(slowest frame 320 ms)", _log[^1]);

        Show(Bo);
        Assert.Contains("(slowest frame 20 ms)", _log[^1]);
    }

    private void Show(Pick pick)
    {
        _stage.Next = PreviewLoad.Ready;
        Run(pick, 1);
        Assert.Equal(PreviewState.Shown, _preview.State);
    }

    private void Run(Pick? wanted, double seconds) => Run(wanted, seconds, wanted is not null);

    private void Run(Pick? wanted, double seconds, bool isOpen)
    {
        for (var end = _now + seconds; _now < end; _now += Frame)
        {
            _stage.NextFrame();
            _preview.Update(isOpen, wanted, _now);
        }
    }

    /// <summary>Like Unity, it only takes someone away at the end of a frame.</summary>
    private sealed class Stage : IPreviewStage
    {
        private bool _isLeaving;

        public PreviewLoad Next { get; set; }

        public string? Broken { get; set; }

        public Pick? There { get; private set; }

        public List<Pick> Loads { get; } = new();

        public int Checks { get; private set; }

        public int Stops { get; private set; }

        public int Filmed { get; private set; }

        public int Clears { get; private set; }

        public int Releases { get; private set; }

        public int Most { get; private set; }

        public int Count { get; private set; }

        public void NextFrame()
        {
            if (_isLeaving) Count--;
            _isLeaving = false;
        }

        public void Load(Pick pick)
        {
            Loads.Add(pick);
            Checks = 0;
            There = pick;
            Most = Math.Max(Most, ++Count);
            Try(nameof(Load));
        }

        public void Stop() => Stops++;

        public PreviewLoad Check()
        {
            Checks++;
            Assert.NotNull(There);
            Try(nameof(Check));
            if (Next == PreviewLoad.Stopped) Leave();
            return Next;
        }

        public void Film(double now)
        {
            Assert.NotNull(There);
            Try(nameof(Film));
            Filmed++;
        }

        public void Clear()
        {
            Assert.NotNull(There);
            Try(nameof(Clear));
            Clears++;
            Leave();
        }

        public void Release()
        {
            Releases++;
            Try(nameof(Release));
        }

        private void Leave() => (There, _isLeaving) = (null, true);

        private void Try(string step)
        {
            if (Broken == step) throw new InvalidOperationException("broken");
        }
    }
}
