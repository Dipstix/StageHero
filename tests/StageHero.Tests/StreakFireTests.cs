using StageHero.Looks;
using Xunit;

namespace StageHero.Tests;

public class StreakFireTests
{
    private const double Frame = 1 / 60.0;
    private const int Green = 2, Yellow = 8; // as the game counts frets

    private readonly StreakFire _fire = new(isCalm: false);

    [Theory]
    [InlineData(0, 0)]
    [InlineData(24, 0)]
    [InlineData(25, 1)]
    [InlineData(59, 1)]
    [InlineData(60, 2)]
    [InlineData(119, 2)]
    [InlineData(120, 3)]
    [InlineData(2000, 3)]
    public void It_is_orange_then_red_and_then_blue(int streak, int color)
    {
        Run(6, streak);
        Assert.Equal((color, color), (StreakFire.ColorOf(streak), (int)_fire.Heat));
        Assert.InRange(_fire.Heat - color, 0, 0.41); // never half-way between two colours
    }

    [Fact]
    public void It_only_gets_hotter_during_a_streak()
    {
        var last = 0.0;
        for (var streak = 0; streak < 300; streak++)
        {
            Assert.True(StreakFire.HeatOf(streak) >= last);
            Run(0.1, streak);
            Assert.InRange(_fire.Heat, last - 1e-9, StreakFire.HeatOf(streak) + 1e-9);
            last = _fire.Heat;
        }

        Assert.InRange(last, 3.3, 3.5);
    }

    [Fact]
    public void After_a_miss_it_goes_out_at_once_in_the_colour_that_it_had()
    {
        Run(6, 130, Green);
        var (hot, seconds) = (_fire.Heat, 0.0);
        for (; _fire.Fingers[0] > 0; seconds += Frame)
        {
            Assert.Equal(hot, _fire.Heat);
            _fire.Update(0, Green, Frame);
        }

        Assert.InRange(seconds, 0.1, 0.5);
        Assert.Equal(0, _fire.Heat);
        Run(1, 24, Green);
        Assert.Equal((0, 0), (_fire.Heat, _fire.Fingers[0]));
        Run(1, 25, Green);
        Assert.InRange(_fire.Heat, 1, 1.1);
    }

    [Fact]
    public void Only_fingers_that_hold_a_fret_burn()
    {
        Run(2, 30, Green | Yellow);
        Assert.Equal(new[] { 1f, 0f, 1f, 0f, 0f }, Burning());
        Run(0.05, 30, Yellow);
        Assert.InRange(Burning()[0], 0.3f, 0.95f); // it does not go out at once, or quick notes would flicker
        Run(2, 30, Yellow);
        Assert.Equal(new[] { 0f, 0f, 1f, 0f, 0f }, Burning());
    }

    [Fact]
    public void An_open_note_burns_nobody()
    {
        Run(2, 30, 1);
        Assert.All(Burning(), burning => Assert.Equal(0, burning));
    }

    [Fact]
    public void A_hit_flares_up_and_lights_a_finger_that_has_left()
    {
        Run(2, 30);
        _fire.Hit(3);
        Assert.Equal((1f, 1f), (_fire.Fingers[12], _fire.Fingers[13]));
        Run(0.5, 30);
        Assert.InRange(_fire.Fingers[13], 0, 0.1f);

        var cold = new StreakFire(isCalm: false);
        cold.Hit(3);
        Assert.Equal(0, cold.Fingers[12]); // there is no streak yet
    }

    [Fact]
    public void It_comes_slowly_and_a_new_colour_lights_no_other_fret()
    {
        Run(2, 24, Green);
        Run(0.3, 25, Green);
        Assert.InRange(Burning()[0], 0.05f, 0.3f);
        foreach (var (streak, color) in new[] { (25, 1), (60, 2), (120, 3) })
        {
            var last = _fire.Heat;
            for (var time = 0.0; time < 3; time += Frame)
            {
                _fire.Update(streak, Green, Frame);
                Assert.InRange(_fire.Heat - last, 0, Frame / 2 + 1e-9);
                Assert.Equal(0, _fire.Flare);
                Assert.All(Burning().Skip(1), burning => Assert.Equal(0, burning));
                last = _fire.Heat;
            }

            Assert.Equal(color, (int)last);
        }
    }

    [Theory]
    [InlineData(25, true)]
    [InlineData(60, true)]
    [InlineData(120, false)]
    public void Only_the_frets_that_brought_a_new_colour_show_it(int streak, bool isHitFirst)
    {
        Run(4, streak - 1);
        if (isHitFirst) Hit();
        _fire.Update(streak, 0, Frame);
        if (!isHitFirst) Hit(); // the game may tell of it a little later
        Run(0.05, streak);
        Assert.Equal(new[] { 0f, 1f, 0f, 1f, 0f }, Burning());
        Run(0.3, streak);
        _fire.Hit(4); // the next note is a usual one
        Run(0.9, streak);
        Assert.InRange(Burning()[4], 0, 0.1f);
        Run(1, streak);
        Assert.All(Burning(), burning => Assert.InRange(burning, 0, 0.02f));

        void Hit()
        {
            _fire.Hit(1);
            _fire.Hit(3);
        }
    }

    [Fact]
    public void Nothing_flares_up_for_a_player_who_wants_it_calm()
    {
        var calm = new StreakFire(isCalm: true);
        for (var time = 0.0; time < 3; time += Frame)
        {
            calm.Update(time < 1 ? 20 : 130, Green, Frame);
            calm.Hit(0);
            Assert.All(Enumerable.Range(0, 5), fret => Assert.Equal(0, calm.Fingers[fret * 4 + 1]));
            Assert.Equal(0, calm.Fingers[4]);
        }

        Assert.Equal(1, calm.Fingers[0]);
    }

    [Fact]
    public void Each_press_has_a_flame_of_its_own_and_a_new_song_begins_cold()
    {
        Run(1, 30, Green);
        var first = _fire.Fingers[2];
        Run(1, 30);
        Run(1, 30, Green);
        Assert.NotEqual(first, _fire.Fingers[2]);
        _fire.Reset();
        Assert.Equal(0, _fire.Heat);
        Assert.All(_fire.Fingers, number => Assert.Equal(0, number));
    }

    [Fact]
    public void A_streak_that_falls_to_a_lower_colour_goes_out_and_begins_again_in_that_one()
    {
        Run(6, 130, Green);
        Run(0.2, 30, Green);
        Assert.InRange(_fire.Heat, 3, 3.5); // it goes out in the colour that it had
        Assert.InRange(_fire.Strength, 0.1, 0.9);
        Run(2.5, 30, Green);
        Assert.InRange(_fire.Heat, 1, 1.5);
        Assert.Equal(1, _fire.Strength);
    }

    [Theory]
    [InlineData(4)]
    [InlineData(11)]
    [InlineData(20)]
    public void The_hands_on_stage_flare_up_less_than_twice_a_second_however_fast_the_notes_come(int notesPerSecond)
    {
        Run(3, 30, Green);
        var (flares, before) = (0, _fire.Flare);
        for (var frame = 0; frame < 600; frame++) // ten seconds
        {
            if ((int)(frame * Frame * notesPerSecond) != (int)((frame - 1) * Frame * notesPerSecond)) _fire.Hit(0);
            if (_fire.Flare > before + 0.1) flares++;
            before = _fire.Flare;
            _fire.Update(30, Green, Frame);
        }

        Assert.InRange(flares, 10, 19);
    }

    private float[] Burning() => Enumerable.Range(0, 5).Select(fret => MathF.Round(_fire.Fingers[fret * 4], 3)).ToArray();

    private void Run(double seconds, int streak, int lanes = 0)
    {
        for (var time = 0.0; time < seconds; time += Frame) _fire.Update(streak, lanes, Frame);
    }
}
