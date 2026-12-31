using StageHero.Play;
using Xunit;

namespace StageHero.Tests;

public sealed class MoveEndTests
{
    [Theory]
    [InlineData(0f, false)]
    [InlineData(0.5f, false)]
    [InlineData(0.94f, false)]
    [InlineData(0.943f, true)]
    [InlineData(0.999f, true)]
    [InlineData(1f, false)] // it has started again already
    [InlineData(3.96f, true)]
    public void The_last_moment_of_a_move_of_twelve_seconds_is_near_its_end(float played, bool isNear) => Assert.Equal(isNear, MoveEnd.IsNear(played, 12f));

    [Theory]
    [InlineData(0f)]
    [InlineData(1f)]
    [InlineData(float.NaN)]
    public void A_very_short_move_can_go_round(float length) => Assert.False(MoveEnd.IsNear(0.99f, length));

    [Fact]
    public void There_is_time_to_go_over_into_the_next_move_before_the_last_one_ends()
    {
        const float length = 10f;
        const float frame = 1f / 60f;
        var played = 0f;
        while (!MoveEnd.IsNear(played, length)) played += frame / length;
        Assert.InRange((1f - played) * length, MoveEnd.BlendSeconds + 3f * frame, MoveEnd.BlendSeconds + 0.1f);
    }
}
