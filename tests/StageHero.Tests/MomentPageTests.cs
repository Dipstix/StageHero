using System.Text.RegularExpressions;
using StageHero.Audio;
using StageHero.Careers;
using StageHero.Play;
using StageHero.Shop;
using StageHero.Songs;
using Xunit;

namespace StageHero.Tests;

public sealed class MomentPageTests : IDisposable
{
    private readonly string _folder = Path.Combine(Path.GetTempPath(), $"StageHero tests {Guid.NewGuid()}");
    private readonly Silent _notice = new();

    public void Dispose()
    {
        if (Directory.Exists(_folder)) Directory.Delete(_folder, true);
    }

    [Fact]
    public void The_trophy_of_a_boss_comes_step_by_step_in_about_six_seconds()
    {
        var (shop, career) = (Shop(), Career());
        shop.Open(new[] { career });
        Assert.Null(shop.NewTrophies);
        Beat(shop, career, 4);

        var page = TrophyPage.For(shop.NewTrophies!, canPlay: true, now: 100);
        Assert.Equal(("The Foreman left you", "The shovel", "Play it tonight", true), (page.Label, page.Title, page.Green, page.IsOne));
        Assert.Equal(new TrophyBox[] { new("Also yours: a lane", "Building site"), new("New character", "Play as The Foreman"), new("In the tip jar", "+$25,600") }, page.Boxes);
        Assert.Equal(new[] { 0f, 0f }, new[] { page.Shown(TrophyPage.Light, 100.4), page.Shown(TrophyPage.Name, 101.5) });
        Assert.Equal(new[] { 1f, 0f }, new[] { page.Shown(TrophyPage.Name, 102.2), page.Shown(TrophyPage.FirstBox, 103) });
        Assert.False(page.IsAllThere(105));
        Assert.True(page.IsAllThere(106));

        var heard = new List<MomentEffect>();
        for (var i = 0; i < 700; i++) heard.AddRange(page.Sounds(100 + i / 100.0));
        Assert.Equal(new[] { MomentEffect.Light, MomentEffect.Trophy, MomentEffect.Row, MomentEffect.Row, MomentEffect.Coins }, heard);
    }

    [Fact]
    public void Green_shows_all_of_it_first_and_then_puts_it_on()
    {
        var (shop, career) = (Shop(), Career());
        Beat(shop, career, 4);
        var page = TrophyPage.For(shop.NewTrophies!, canPlay: false, now: 0);
        Assert.Equal(PagePress.Nothing, page.Press(MenuButton.Green, MenuPhase.Hold, 1));
        Assert.Equal(PagePress.Nothing, page.Press(MenuButton.Yellow, MenuPhase.Press, 1));
        Assert.Equal(new[] { MomentEffect.Light }, page.Sounds(1));
        Assert.Equal(PagePress.ShowedAll, page.Press(MenuButton.Green, MenuPhase.Press, 1));
        Assert.True(page.IsAllThere(1));
        Assert.Empty(page.Sounds(9)); // what was skipped stays silent
        Assert.Equal(PagePress.Green, page.Press(MenuButton.Green, MenuPhase.Press, 2));

        shop.TrophiesSeen(page.Best);
        Assert.Equal(("foreman", null), (shop.Guitar!.Boss, shop.NewTrophies));
        Assert.Null(shop.Looks.Lane); // that one waits in the shop
        Assert.Equal("foreman", Shop().Guitar!.Boss);
    }

    [Fact]
    public void Red_leaves_at_any_time_and_puts_nothing_on()
    {
        var (shop, career) = (Shop(), Career());
        Beat(shop, career, 1);
        Assert.Equal(PagePress.Red, TrophyPage.For(shop.NewTrophies!, true, 0).Press(MenuButton.Red, MenuPhase.Press, 0.5));
        shop.TrophiesSeen(null);
        Assert.Equal((null, null), (shop.Guitar, shop.NewTrophies));
        Beat(shop, career, 1); // once more, but not for the first time
        Assert.Null(shop.NewTrophies);
    }

    [Fact]
    public void Bosses_from_before_there_was_a_shop_share_one_page()
    {
        var career = Career();
        for (var stage = 1; stage <= 7; stage++) Beat(null, career, stage);
        var shop = Shop();
        shop.Open(new[] { career });
        var page = TrophyPage.For(shop.NewTrophies!, canPlay: true, now: 0);
        Assert.Equal(("From 7 bosses", "10 trophies", "Go on", false, 7), (page.Label, page.Title, page.Green, page.IsOne, page.Boxes.Count));
        Assert.Equal(new TrophyBox("Noise-Complaint Keith", "Ear defenders"), page.Boxes[0]);
        Assert.Equal(new TrophyBox("The Foreman", "The shovel, Building site"), page.Boxes[3]);
        Assert.Equal("Satellite dish", page.Best.Name);
        Assert.True(page.IsAllThere(6));

        Assert.Null(Shop().NewTrophies); // they are saved, so they do not come again
    }

    [Fact]
    public void Without_guitars_it_is_about_the_lane()
    {
        var (shop, career) = (Shop(guitars: false), Career());
        Beat(shop, career, 1);
        Assert.Null(shop.NewTrophies);
        Beat(shop, career, 4);
        var page = TrophyPage.For(shop.NewTrophies!, canPlay: false, now: 0);
        Assert.Equal(("Building site", "Put it on", 1), (page.Title, page.Green, page.Boxes.Count));
        shop.TrophiesSeen(page.Best);
        Assert.Equal("lane.site", shop.Looks.Lane);
    }

    [Fact]
    public void Every_guitar_has_a_line_of_its_own_that_fits()
    {
        var lines = ShopCatalogue.Guitars.Select(guitar => TrophyLines.About(new Trophy(guitar.Boss!, "Somebody", new[] { guitar }))).ToList();
        Assert.Equal(lines.Count, lines.Distinct().Count());
        Assert.Equal(TrophyLines.All.OrderBy(line => line), lines.OrderBy(line => line)); // none is for nobody
        Assert.All(ShopCatalogue.Guitars, guitar => Assert.DoesNotContain(guitar.About, lines));
        Assert.All(lines, line => Assert.InRange(line.Length, 20, 75));
        Assert.All(lines, line => Assert.DoesNotMatch(new Regex(@"\b(he|she|his|her|hers|him)\b", RegexOptions.IgnoreCase), line));
        Assert.Equal("Odd", TrophyLines.About(new Trophy("nobody", "Nobody", new[] { new ShopItem("x", "lane", "Thing", "Odd", 0, "nobody") })));
    }

    [Fact]
    public void The_last_page_only_has_numbers_that_are_saved()
    {
        var career = Career();
        for (var stage = 1; stage <= 7; stage++) Beat(null, career, stage);
        var hard = career[Level.Hard];
        Assert.True(TourNumbers.IsComplete(hard));
        Assert.False(TourNumbers.IsComplete(career[Level.Expert]));

        var tour = TourNumbers.Of(career, Level.Hard, tips: 2170);
        Assert.Equal((70, 95, 210, 7, 7), (tour.Songs, tour.AllSongs, tour.Stars, tour.Bosses, tour.AllBosses));
        var page = new EndingPage(tour, 0);
        Assert.Equal(new[] { "70", "210", "7", "$217,000", "8,000,000,041" }, page.Tiles.Select(tile => tile.Text));
        Assert.Equal(new[] { "95", "475", "7", null, null }, page.Tiles.Select(tile => tile.Of));
        Assert.Equal(("They heard you", "One van. Still only turns left."), (page.Headline, page.Van));
        Assert.Equal(new[] { "25 songs have not heard from you yet.", "On Expert it is the same road, with more notes on it.", "The crowd has requests, and the shop takes coins." }, page.Nexts);
        Assert.Equal(PagePress.ShowedAll, page.Press(MenuButton.Green, MenuPhase.Press, 1));
        Assert.Equal(PagePress.Green, page.Press(MenuButton.Green, MenuPhase.Press, 2));
        Assert.True(new EndingPage(tour, 0).IsAllThere(5));
    }

    [Fact]
    public void A_career_without_a_story_has_no_fans_and_no_van()
    {
        var page = new EndingPage(new TourNumbers("Guitar Hero", Level.Expert, 30, 30, 150, 0, 0, null, null, Array.Empty<Level>()), 0);
        Assert.Equal(new[] { "Songs", "Stars" }, page.Tiles.Select(tile => tile.Label));
        Assert.Equal(("That was your tour", null, 0), (page.Headline, page.Van, page.Nexts.Count));
    }

    [Fact]
    public void Numbers_count_up_and_arrive()
    {
        var tile = new TourTile("Tips", 4470, "$4,470", "Coins");
        Assert.Equal(("$0", "$4,470"), (tile.At(0), tile.At(1)));
        Assert.StartsWith("$3,", tile.At(0.5f));
    }

    [Fact]
    public void The_story_goes_on_to_the_last_page_also_when_it_is_read_again()
    {
        var teller = new StoryTeller(new GreenGuard(), tellsByItself: false);
        var isOver = false;
        var scene = new ScenePage(LastSignalScenes.All[^1], null, null, 7, 7);
        Assert.True(teller.TellAgain(new[] { scene }, 0, () => isOver = true));
        Assert.True(teller.Press(MenuButton.Red, MenuPhase.Press, 5));
        Assert.True(isOver);
    }

    /// <summary>Passes what is needed for a boss, and beats them.</summary>
    private static void Beat(ShopKeeper? shop, CareerBook career, int stage)
    {
        var slots = career[Level.Hard].Stages[stage - 1].Slots;
        foreach (var slot in slots.Where(slot => slot.Kind == SlotKind.Song).Take(9)) career.SongEnded(slot.Song, Level.Hard, Passed);
        shop?.Open(new[] { career }); // so that only the boss pays
        shop?.SongStarts();
        var moment = career.SongEnded(slots.Single(slot => slot.Kind == SlotKind.Boss).Song, Level.Hard, Passed);
        shop?.SongEnded(moment, career);
    }

    private static readonly SongEnd Passed = new(Failed: false, Practice: false, Bot: false, AsChosen: true, SpeedPercentage: 100, Stars: 3);

    private CareerBook Career() => new(Campaign.TheLastSignal, TestSongs.Make(95), Campaign.TheLastSignal.FileIn(_folder), _ => { });

    private ShopKeeper Shop(bool guitars = true) =>
        new(ShopCatalogue.Kinds, guitars ? ShopCatalogue.Items.Concat(ShopCatalogue.Guitars).ToList() : ShopCatalogue.Items, _folder, _notice, _ => { }, error => throw new InvalidOperationException(error));

    private sealed class Silent : INotice
    {
        public void Show(string text, Tone tone, double seconds = 6)
        {
        }

        public void Clear()
        {
        }
    }
}
