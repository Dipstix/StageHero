using StageHero.Achievements;
using Xunit;

namespace StageHero.Tests;

public sealed class ToastTests
{
    private const double Frame = 1 / 60.0;

    private readonly AchievementToasts _toasts = new();

    [Fact]
    public void They_come_one_after_another()
    {
        _toasts.Add(Some(2));
        Assert.True(_toasts.Update(Frame, mayCome: true));
        Assert.Equal(("Name 0", 0.0), (_toasts.Now!.Name, _toasts.Shown));
        Run(0.5);
        Assert.Equal(1, _toasts.Shown);
        var shown = All();
        Assert.Equal(new[] { "Name 1" }, shown);
        Assert.True(_toasts.IsEmpty);
    }

    /// <summary>More than that would take longer than anyone wants to look.</summary>
    [Fact]
    public void The_last_one_sums_up_what_is_too_much()
    {
        _toasts.Add(Some(3));
        Assert.Equal(new[] { "Name 0", "Name 1", "Name 2" }, All());
        _toasts.Add(Some(11));
        Assert.Equal(new[] { "Name 0", "Name 1", "And 9 more" }, All());
    }

    [Fact]
    public void They_wait_while_the_player_is_busy_but_do_not_go_in_the_middle()
    {
        _toasts.Add(Some(2));
        for (var i = 0; i < 1000; i++) Assert.False(_toasts.Update(Frame, mayCome: false));
        Assert.Null(_toasts.Now);
        Assert.True(_toasts.Update(Frame, mayCome: true));
        Run(1, mayCome: false);
        Assert.Equal("Name 0", _toasts.Now!.Name);
        Run(10, mayCome: false);
        Assert.Null(_toasts.Now);
        Assert.False(_toasts.IsEmpty);
    }

    /// <summary>A loading screen must not eat one.</summary>
    [Fact]
    public void A_frame_that_takes_seconds_counts_as_a_short_one()
    {
        _toasts.Add(Some(1));
        _toasts.Update(Frame, mayCome: true);
        _toasts.Update(20, mayCome: true);
        Assert.InRange(_toasts.Age, 0, 0.1);
        Assert.NotNull(_toasts.Now);
    }

    /// <summary>It never jumps, also if more are added while one is there.</summary>
    [Fact]
    public void Each_slides_in_and_out()
    {
        _toasts.Add(Some(1));
        _toasts.Update(Frame, mayCome: true);
        var before = 0.0;
        for (var i = 0; _toasts.Now is not null; i++)
        {
            if (i == 220) _toasts.Add(Some(2));
            Assert.InRange(Math.Abs(_toasts.Shown - before), 0, 1.01 * Frame / AchievementToasts.SlideSeconds);
            before = _toasts.Shown;
            _toasts.Update(Frame, mayCome: true);
        }

        Assert.InRange(before, 0, 0.06);
    }

    private void Run(double seconds, bool mayCome = true)
    {
        for (var passed = 0.0; passed < seconds; passed += Frame) _toasts.Update(Frame, mayCome);
    }

    /// <summary>The names of all that still come.</summary>
    private List<string> All()
    {
        var names = new List<string>();
        for (var i = 0; i < 10_000 && !_toasts.IsEmpty; i++) if (_toasts.Update(Frame, mayCome: true)) names.Add(_toasts.Now!.Name);
        return names;
    }

    private static IReadOnlyList<Achievement> Some(int count) => Enumerable.Range(0, count).Select(i => AchievementList.ForAll[i] with { Name = $"Name {i}" }).ToList();
}
