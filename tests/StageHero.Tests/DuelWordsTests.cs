using StageHero.Play;
using Xunit;

namespace StageHero.Tests;

public sealed class DuelWordsTests
{
    private static Strike[] Strings(params (int Lane, int Left)[] strings) => strings.Select(each => new Strike(Attack.BrokenString, 0, 1, 100, each.Lane, each.Left)).ToArray();

    [Fact]
    public void The_player_reads_what_to_do()
    {
        Assert.Equal("Tap green: 10 left", DuelWords.Sign(Strings((0, 10)), atPlayer: true, isOn: true));
        Assert.Equal("Tap green 4, blue 10", DuelWords.Sign(Strings((3, 10), (0, 4)), atPlayer: true, isOn: true));
        Assert.Equal("Push whammy: 5 left", DuelWords.Sign(new[] { new Strike(Attack.WhammyBar, 0, 1, 100, Left: 5) }, atPlayer: true, isOn: true));
    }

    [Fact]
    public void At_the_boss_it_only_says_what_it_is()
    {
        Assert.Equal("Broken string", DuelWords.Sign(Strings((0, 10)), atPlayer: false, isOn: true));
        Assert.Equal("2 broken strings", DuelWords.Sign(Strings((0, 10), (2, 3)), atPlayer: false, isOn: true));
    }

    [Fact]
    public void A_string_that_is_about_to_break_says_which()
    {
        var strike = new Strike(Attack.BrokenString, 0, 2, double.PositiveInfinity, Lane: 1, Left: 4);
        Assert.Equal("Dead air: red", DuelWords.Sign(new[] { strike }, atPlayer: true, isOn: false, "Dead air"));
    }

    [Theory]
    [InlineData(Attack.WhammyBar, "Jammed machine", "Jammed machine: get ready to whammy")]
    [InlineData(Attack.LeftyFlip, "Kickflip: frets flipped", "Kickflip: frets will flip")]
    [InlineData(Attack.AmpOverload, "Static: notes flicker", "Static: notes will flicker")]
    public void What_a_boss_sends_says_what_it_will_do(Attack attack, string name, string expected) =>
        Assert.Equal(expected, DuelWords.Sign(new[] { new Strike(attack, 0, 2, 4, Left: 1) }, atPlayer: true, isOn: false, name));

    [Theory]
    [InlineData(false, "Double notes coming")]
    [InlineData(true, "Double notes")]
    public void An_attack_on_its_way_says_so(bool isOn, string expected) =>
        Assert.All(new[] { true, false }, atPlayer => Assert.Equal(expected, DuelWords.Sign(new[] { new Strike(Attack.DoubleNotes, 0, 4, 9) }, atPlayer, isOn)));
}
