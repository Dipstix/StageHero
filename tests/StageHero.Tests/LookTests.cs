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
    public void Every_lane_has_a_world_of_its_own_below_it()
    {
        var worlds = LookCatalogue.All.Where(look => look.Kind == LookKind.Lane).Select(look => Assert.Single(look.Effects)).ToList();
        Assert.All(worlds, world => Assert.StartsWith("Lanes/", world));
        Assert.Equal(worlds.Count, worlds.Distinct().Count());
    }

    [Fact]
    public void A_look_that_is_not_ready_is_never_shown() =>
        Assert.All(LookCatalogue.All, look => Assert.Equal(look.IsReady ? look : null, LookCatalogue.Find(look.Id, look.Kind)));

    [Theory]
    [InlineData(LookKind.Lane)]
    [InlineData(LookKind.Notes)]
    [InlineData(LookKind.Power)]
    [InlineData(LookKind.Fire)]
    public void The_player_can_change_one_thing_and_keep_the_rest(LookKind kind)
    {
        var before = new Worn("a", "b", "c", "d");
        var after = before.With(kind, "new");
        Assert.All(Enum.GetValues<LookKind>(), each => Assert.Equal(each == kind ? "new" : before[each], after[each]));
        Assert.Null(after.With(kind, null)[kind]);
    }
}

public class LanePlanTests
{
    [Fact]
    public void The_player_has_what_they_wear_and_the_Foreman_brings_concrete()
    {
        var plan = LanePlan.For(new Worn("lane.garage", null, "power.signal"), "foreman", isOnline: false);
        Assert.Equal(("lane.garage", "lane.site", "power.signal"), (plan.Player?.Id, plan.Boss?.Id, plan.Power?.Id));
        Assert.Equal(new[] { "lane.garage", "lane.site" }, plan.Pictures);
    }

    [Fact]
    public void Nothing_is_changed_for_someone_who_wears_nothing() => Assert.True(LanePlan.For(Worn.Nothing, null, isOnline: false).IsEmpty);

    [Fact]
    public void Nothing_burns_until_the_player_wears_a_fire_from_the_shop()
    {
        Assert.Null(LanePlan.For(new Worn("lane.garage", null, null), null, isOnline: false).Fire);
        Assert.Null(LanePlan.For(new Worn(null, null, null, "fire.from.the.future"), null, isOnline: false).Fire);
        var plan = LanePlan.For(new Worn(null, null, null, "fire.own"), null, isOnline: false);
        Assert.Equal(new[] { "Fire/Own" }, plan.Effects);
        Assert.Empty(plan.Pictures);
        Assert.Equal("fire.own", LookCatalogue.Ready.Where(look => look.Kind == LookKind.Fire).MinBy(look => look.Price)?.Id); // the plain one is the first to buy
        Assert.All(LookCatalogue.Ready.Where(look => look.Kind == LookKind.Fire), look => Assert.True(look.Price > 0));
    }

    [Fact]
    public void Nothing_is_changed_online() => Assert.True(LanePlan.For(new Worn("lane.garage", null, "power.signal"), "foreman", isOnline: true).IsEmpty);

    [Theory]
    [InlineData("keith")]
    [InlineData("headliner")]
    [InlineData("somebody new")]
    public void Other_bosses_play_on_the_games_own_lane(string boss) => Assert.Null(LanePlan.For(Worn.Nothing, boss, isOnline: false).Boss);

    [Fact]
    public void One_picture_is_enough_for_two_who_wear_the_same() =>
        Assert.Single(LanePlan.For(new Worn("lane.site", null, null), "foreman", isOnline: false).Pictures);
}
