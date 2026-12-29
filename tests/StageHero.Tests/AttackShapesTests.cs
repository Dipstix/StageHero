using StageHero.Look;
using StageHero.Play;
using Xunit;

namespace StageHero.Tests;

public sealed class AttackShapesTests
{
    private static float[] Draw(Attack attack) =>
        Enumerable.Range(0, AttackShapes.Size * AttackShapes.Size).Select(i => AttackShapes.At(attack, i % AttackShapes.Size + 0.5f, i / AttackShapes.Size + 0.5f)).ToArray();

    [Theory]
    [InlineData(Attack.AmpOverload)]
    [InlineData(Attack.DoubleNotes)]
    [InlineData(Attack.LeftyFlip)]
    [InlineData(Attack.BrokenString)]
    [InlineData(Attack.WhammyBar)]
    [InlineData(Attack.DifficultyUp)]
    [InlineData(Attack.DeathDrain)]
    public void Every_attack_has_a_picture_of_its_own(Attack attack)
    {
        var picture = Draw(attack);
        Assert.InRange(picture.Average(), 0.08, 0.6); // neither nearly nothing nor nearly a full square
        foreach (var other in Enum.GetValues<Attack>().Where(other => other != attack)) Assert.True(picture.Zip(Draw(other), (a, b) => Math.Abs(a - b)).Average() > 0.08, $"It looks too much like {other}.");
    }

    [Fact]
    public void No_picture_is_cut_off_at_the_edge()
    {
        foreach (var attack in Enum.GetValues<Attack>())
        {
            var picture = Draw(attack);
            const int Last = AttackShapes.Size - 1;
            for (var i = 0; i <= Last; i++) Assert.True(At(0, i) == 0f && At(Last, i) == 0f && At(i, 0) == 0f && At(i, Last) == 0f, $"{attack}");

            float At(int x, int y) => picture[y * AttackShapes.Size + x];
        }
    }
}
