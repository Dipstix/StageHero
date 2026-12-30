using StageHero.Careers;
using StageHero.Looks;
using Xunit;

namespace StageHero.Tests;

public class LookTests
{
    [Fact]
    public void Every_look_has_an_id_of_its_own_that_says_what_it_is()
    {
        Assert.Equal(LookCatalogue.All.Count, LookCatalogue.All.Select(look => look.Id).Distinct().Count());
        Assert.All(LookCatalogue.All, look => Assert.StartsWith($"{look.Kind}.".ToLowerInvariant(), look.Id));
    }

    [Fact]
    public void A_look_is_for_sale_or_a_trophy_and_never_both() =>
        Assert.All(LookCatalogue.All, look => Assert.True(look.Price is > 0 ^ look.TrophyOf is not null, look.Name));

    [Fact]
    public void A_trophy_is_of_a_boss_that_there_is()
    {
        var bosses = Campaign.TheLastSignal.Stages.Select(stage => stage.Figure).ToList();
        Assert.All(LookCatalogue.All.Where(look => look.TrophyOf is not null), look => Assert.Contains(look.TrophyOf, bosses));
    }

    [Fact]
    public void Names_and_lines_fit_on_the_page() => Assert.All(LookCatalogue.All, look =>
    {
        Assert.InRange(look.Name.Length, 3, 20);
        Assert.InRange(look.About.Length, 10, 60);
    });

    [Theory]
    [InlineData(null, LookKind.Lane)]
    [InlineData("lane.from.the.future", LookKind.Lane)]
    [InlineData("lane.garage", LookKind.Power)]
    public void Without_a_look_that_fits_it_is_the_games_own(string? id, LookKind kind) => Assert.Null(LookCatalogue.Find(id, kind));

    [Fact]
    public void A_look_that_is_not_ready_is_never_shown() =>
        Assert.All(LookCatalogue.All, look => Assert.Equal(look.IsReady ? look : null, LookCatalogue.Find(look.Id, look.Kind)));

    [Theory]
    [InlineData(LookKind.Lane)]
    [InlineData(LookKind.Notes)]
    [InlineData(LookKind.Power)]
    public void The_player_can_change_one_thing_and_keep_the_rest(LookKind kind)
    {
        var before = new Worn("a", "b", "c");
        var after = before.With(kind, "new");
        Assert.All(Enum.GetValues<LookKind>(), each => Assert.Equal(each == kind ? "new" : before[each], after[each]));
        Assert.Null(after.With(kind, null)[kind]);
    }
}
