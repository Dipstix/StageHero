using StageHero.Guitar;
using Xunit;

namespace StageHero.Tests;

public class SeatKeeperTests
{
    private const long Ann = 100, Bo = 200;

    private static readonly Gear Guitar = new(1, "guitar", "GameInput"), Half = new(2, "pad", "XInput");

    private readonly SeatKeeper _keeper = new(4);

    [Fact]
    public void A_guitar_that_comes_back_gets_its_player_back_without_a_press()
    {
        Look(0, new[] { new Seat(Ann, Guitar) }, Half);
        Assert.Empty(Look(1, new[] { new Seat(Ann, null) }));
        var back = Guitar with { Id = 7 };
        Assert.Equal((0, back), Assert.Single(Look(2, new[] { new Seat(Ann, null) }, Half with { Id = 8 }, back)));
    }

    [Fact]
    public void Each_of_two_players_gets_their_own_kind_back_in_any_order()
    {
        var drum = new Gear(3, "drums", "GameInput");
        var gone = new[] { new Seat(Ann, null), new Seat(Bo, null) };
        Look(0, new[] { new Seat(Ann, Guitar), new Seat(Bo, drum) });
        Look(1, gone);
        Assert.Equal((1, drum with { Id = 9 }), Assert.Single(Look(2, gone, drum with { Id = 9 })));
    }

    [Fact]
    public void Two_guitars_of_the_same_make_are_not_given_twice()
    {
        var gone = new[] { new Seat(Ann, null), new Seat(Bo, null) };
        Look(0, new[] { new Seat(Ann, Guitar), new Seat(Bo, Guitar with { Id = 5 }) });
        Look(1, gone);
        Assert.Single(Look(2, gone, Guitar with { Id = 6 }));
        Assert.Equal(new[] { 0, 1 }, Look(3, gone, Guitar with { Id = 7 }, Guitar with { Id = 8 }).Select(give => give.Place));
    }

    [Fact]
    public void A_spare_guitar_that_lay_there_all_along_is_not_taken()
    {
        var spare = Guitar with { Id = 4 };
        Look(0, new[] { new Seat(Ann, Guitar) }, spare);
        Assert.Empty(Look(1, new[] { new Seat(Ann, null) }, spare));
        Assert.Equal(9, Assert.Single(Look(2, new[] { new Seat(Ann, null) }, spare, Guitar with { Id = 9 })).Gear.Id);
    }

    [Fact]
    public void The_boss_never_gets_a_guitar_because_they_never_had_one()
    {
        Look(0, new[] { new Seat(Ann, Guitar), new Seat(Bo, null) });
        Assert.Empty(Look(1, new[] { new Seat(Ann, Guitar), new Seat(Bo, null) }, Guitar with { Id = 9 }));
    }

    [Fact]
    public void A_new_player_in_the_same_place_does_not_get_what_the_last_one_had()
    {
        Look(0, new[] { new Seat(Ann, Guitar) });
        Look(1, new[] { new Seat(Ann, null) });
        Assert.Empty(Look(2, new[] { new Seat(Bo, null) }, Guitar with { Id = 9 }));
    }

    [Theory]
    [InlineData(SeatKeeper.SwapSeconds - 1, true)]
    [InlineData(SeatKeeper.SwapSeconds + 1, false)]
    public void If_the_wrong_half_was_first_the_right_one_takes_over_but_only_for_a_while(double later, bool takes)
    {
        Look(0, new[] { new Seat(Ann, Guitar) });
        Look(1, new[] { new Seat(Ann, null) });
        Look(2, new[] { new Seat(Ann, Half) });
        Assert.Equal(takes, Look(2 + later, new[] { new Seat(Ann, Half) }, Guitar with { Id = 9 }).Count == 1);
    }

    [Fact]
    public void A_player_who_picks_up_something_else_keeps_that()
    {
        Look(0, new[] { new Seat(Ann, Guitar) });
        Assert.Empty(Look(1, new[] { new Seat(Ann, Half) }, Guitar));
        Assert.Empty(Look(2, new[] { new Seat(Ann, Half) }, Guitar with { Id = 9 }));
    }

    [Fact]
    public void The_other_half_with_the_same_press_is_no_new_player()
    {
        Assert.Equal(JoinAnswer.No, Ask(Half, JoinButtons.Start, 0, (Guitar, JoinButtons.Start)));
        Assert.False(_keeper.IsAsked);
    }

    [Fact]
    public void Two_players_who_once_pressed_together_can_still_both_join()
    {
        Assert.Equal(JoinAnswer.No, Ask(Half, JoinButtons.Start, 0, (Guitar, JoinButtons.Start)));
        Assert.Equal(JoinAnswer.Wait, Ask(Half, JoinButtons.Start, 60, (Guitar, JoinButtons.None)));
        Assert.Equal(Half, _keeper.Settle(new[] { (Guitar, JoinButtons.None) }, 60.01 + SeatKeeper.TwinSeconds));
    }

    [Fact]
    public void The_other_half_can_also_be_the_first_to_press()
    {
        Assert.Equal(JoinAnswer.Wait, Ask(Half, JoinButtons.Start, 0, (Guitar, JoinButtons.None)));
        Assert.Null(_keeper.Settle(new[] { (Guitar, JoinButtons.None) }, 0.02));
        Assert.True(_keeper.IsAsked);
        Assert.Null(_keeper.Settle(new[] { (Guitar, JoinButtons.Start) }, 0.04));
        Assert.False(_keeper.IsAsked);
    }

    [Fact]
    public void A_real_second_player_joins_after_a_moment_even_if_the_first_holds_a_fret()
    {
        Assert.Equal(JoinAnswer.Wait, Ask(Half, JoinButtons.Start, 0, (Guitar, JoinButtons.Green)));
        Assert.Null(_keeper.Settle(new[] { (Guitar, JoinButtons.Green) }, 0.1));
        Assert.Equal(Half, _keeper.Settle(new[] { (Guitar, JoinButtons.Green) }, SeatKeeper.TwinSeconds));
        Assert.False(_keeper.IsAsked);
    }

    [Fact]
    public void Two_guitars_through_the_same_part_of_Windows_are_two_players_at_once() =>
        Assert.Equal(JoinAnswer.Yes, Ask(Guitar with { Id = 5 }, JoinButtons.Start, 0, (Guitar, JoinButtons.Start)));

    [Fact]
    public void A_keyboard_and_the_first_player_are_left_to_the_game()
    {
        Assert.Equal(JoinAnswer.Yes, Ask(new Gear(8, "keys", "RawInput"), JoinButtons.None, 0, (Guitar, JoinButtons.Start)));
        Assert.Equal(JoinAnswer.Yes, Ask(Guitar, JoinButtons.Start, 0));
    }

    private IReadOnlyList<(int Place, Gear Gear)> Look(double now, Seat[] seats, params Gear[] free) => _keeper.Look(seats, free, now);

    private JoinAnswer Ask(Gear gear, JoinButtons held, double now, params (Gear, JoinButtons)[] seated) => _keeper.Ask(gear, held, seated, now);
}
