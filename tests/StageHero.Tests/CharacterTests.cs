using StageHero.Characters;
using Xunit;

namespace StageHero.Tests;

public class CastingTests
{
    private static readonly IntPtr Player = new(1), Boss = new(2);

    private readonly Casting _casting = new();

    public CastingTests() => _casting.Begin(Player);

    [Fact]
    public void Only_the_player_becomes_the_character_they_picked()
    {
        Assert.Equal(Role.Picked, _casting.RoleOf(Player, "Usual", "Pick"));
        Assert.Equal(Role.AsAlways, _casting.RoleOf(Boss, "A", "Pick"));
        Assert.Equal(Role.AsAlways, _casting.RoleOf(null, "B", "Pick"));
    }

    [Fact]
    public void The_player_can_come_after_the_boss()
    {
        Assert.Equal(Role.AsAlways, _casting.RoleOf(Boss, "A", "Pick"));
        Assert.Equal(Role.Picked, _casting.RoleOf(Player, "A", "Pick"));
    }

    [Fact]
    public void Someone_who_would_be_the_same_person_as_the_player_makes_way_for_the_usual_character()
    {
        Assert.Equal(Role.StandIn, _casting.RoleOf(null, "Pick", "Pick"));
        Assert.Equal(0, _casting.StandIn(new[] { "Usual", "A", "B" }, "Pick", 0.9));
        Assert.Equal(Role.StandIn, _casting.RoleOf(null, "Usual", "Pick")); // now they are taken too
    }

    [Theory]
    [InlineData(0, 3)]
    [InlineData(0.99, 4)]
    [InlineData(1, 4)]
    public void Someone_else_comes_if_the_usual_character_is_taken(double chance, int expected)
    {
        _casting.RoleOf(null, "A", "Pick");
        Assert.Equal(expected, _casting.StandIn(new[] { "Pick", "Pick", "A", "B", "C" }, "Pick", chance)); // the player picked another look of their usual character
    }

    [Fact]
    public void Nobody_comes_if_nobody_is_free()
    {
        _casting.RoleOf(null, "A", "Pick");
        Assert.Null(_casting.StandIn(new[] { "Pick", "A" }, "Pick", 0));
    }

    [Fact]
    public void Each_song_begins_with_an_empty_stage()
    {
        _casting.RoleOf(null, "A", "Pick");
        _casting.Begin(Player);
        Assert.Equal(Role.AsAlways, _casting.RoleOf(null, "A", "Pick"));
    }
}
