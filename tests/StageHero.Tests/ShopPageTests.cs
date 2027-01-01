using StageHero.Careers;
using StageHero.Characters;
using StageHero.Figures;
using StageHero.Looks;
using StageHero.Play;
using StageHero.Shop;
using StageHero.Songs;
using Xunit;

namespace StageHero.Tests;

public sealed class ShopPageTests : IDisposable
{
    private const string Lane = "lane", Notes = "notes", Power = "power";

    private static readonly IReadOnlyList<ShopKind> Kinds = new[] { new ShopKind(Lane, "Lanes", "the usual lane"), new ShopKind(Notes, "Notes", "the usual notes"), new ShopKind(Power, "Stage Power", "the usual power") };

    private static readonly IReadOnlyList<ShopItem> Items = new[]
    {
        new ShopItem("garage", Lane, "Garage", "Old", 200), new ShopItem("bar", Lane, "Bar", "Wood", 600), new ShopItem("bell", Lane, "Bell", "Loud", 0, "keith"),
        new ShopItem("elsewhere", Lane, "Elsewhere", "Far", 0, "nobody"), new ShopItem("vinyl", Notes, "Vinyl", "Round", 300),
    };

    private readonly string _folder = Path.Combine(Path.GetTempPath(), $"StageHero tests {Guid.NewGuid()}");
    private readonly ShopBook _book;

    public ShopPageTests()
    {
        _book = new ShopBook(_folder, _ => { });
        _book.Earn("career", 500);
    }

    public void Dispose()
    {
        if (Directory.Exists(_folder)) Directory.Delete(_folder, recursive: true);
    }

    [Fact]
    public void Buying_takes_a_second_green_and_puts_it_on()
    {
        var page = Page();
        Assert.Equal((ShopStep.Asked, true, 500), (page.Take(), page.IsAsking, _book.Money));
        Assert.Contains("Buy Garage for $20,000?", ShopTexts.Hint(page, venuesAreOff: false));
        Assert.Equal((ShopStep.Bought, false, 300), (page.Take(), page.IsAsking, _book.Money));
        Assert.Equal((ItemState.Worn, page.Item), (page.StateOf(page.Item), page.WornOf(page.Kind)));
        Assert.Equal((ShopStep.TookOff, ItemState.Owned), (page.Take(), page.StateOf(page.Item)));
        Assert.Equal((ShopStep.PutOn, 300), (page.Take(), _book.Money));
    }

    [Theory]
    [InlineData(MenuButton.Down)]
    [InlineData(MenuButton.Up)]
    [InlineData(MenuButton.Blue)]
    public void Going_on_forgets_the_question(MenuButton button)
    {
        var page = Page();
        page.Take();
        Assert.True(page.Press(button, MenuPhase.Press));
        Assert.False(page.IsAsking);
        while (page.Item.Id != "garage" ) page.Press(page.Kind.Id == Lane ? MenuButton.Down : MenuButton.Blue, MenuPhase.Press);
        Assert.Equal((ShopStep.Asked, 500), (page.Take(), _book.Money));
    }

    /// <summary>Or the second green would buy something that nobody asked about.</summary>
    [Fact]
    public void A_strum_bar_that_is_held_also_forgets_the_question()
    {
        var page = Page();
        page.Take();
        Assert.True(page.Press(MenuButton.Down, MenuPhase.Repeat));
        Assert.NotEqual("garage", page.Item.Id);
        Assert.False(page.IsAsking);
    }

    /// <summary>There is nothing to go to with a strum.</summary>
    [Theory]
    [InlineData(MenuButton.Down)]
    [InlineData(MenuButton.Yellow)]
    [InlineData(MenuButton.Orange)]
    public void Any_other_button_ends_the_question_also_if_there_is_only_one_thing(MenuButton button)
    {
        var page = new ShopPage(_book, Kinds, Items.Take(1), Array.Empty<StageBoss>());
        page.Take();
        Assert.False(page.Press(MenuButton.Green, MenuPhase.Hold)); // still down from the first time
        Assert.False(page.Press(button, MenuPhase.Release));
        Assert.True(page.IsAsking);
        Assert.True(page.Press(button, MenuPhase.Press));
        Assert.Equal((ShopStep.Asked, 500), (page.Take(), _book.Money));
    }

    [Fact]
    public void Red_says_no_first_and_then_leaves()
    {
        var page = Page();
        page.Take();
        Assert.True(page.Refuse());
        Assert.False(page.Refuse());
        Assert.Equal((ShopStep.Asked, 500), (page.Take(), _book.Money));
    }

    [Fact]
    public void What_costs_too_much_or_is_locked_does_not_even_ask()
    {
        var page = Page();
        page.Press(MenuButton.Down, MenuPhase.Press);
        Assert.Equal((ItemState.TooDear, ShopStep.Nothing, false), (page.StateOf(page.Item), page.Take(), page.IsAsking));
        Assert.Contains("$10,000 more", ShopTexts.About(page, _book.Money));
        page.Press(MenuButton.Down, MenuPhase.Press);
        Assert.Equal((ItemState.Locked, ShopStep.Nothing, "Beat Keith"), (page.StateOf(page.Item), page.Take(), ShopTexts.Tag(page, page.Item)));
        Assert.Contains("Beat Keith in Tour, on any difficulty", ShopTexts.About(page, _book.Money));

        _book.Win("bell");
        Assert.Equal((ShopStep.PutOn, "bell"), (page.Take(), _book.Worn(Lane)));
    }

    /// <summary>Such as the boss of a career that is only in the other version of the mod.</summary>
    [Fact]
    public void A_trophy_of_a_boss_who_is_not_there_only_shows_for_who_has_it()
    {
        Assert.DoesNotContain(Page().Lines, item => item.Id == "elsewhere");
        _book.Win("elsewhere");
        var page = Page();
        page.Press(MenuButton.JumpEnd, MenuPhase.Press);
        Assert.Equal(("elsewhere", "Trophy"), (page.Item.Id, ShopTexts.Tag(page, page.Item)));
        Assert.StartsWith("This trophy is yours", ShopTexts.About(page, 0));
    }

    [Fact]
    public void Each_kind_keeps_its_place_and_an_empty_one_is_not_there()
    {
        var page = Page();
        Assert.Equal(new[] { Lane, Notes }, page.Kinds.Select(kind => kind.Id));
        page.Press(MenuButton.Down, MenuPhase.Press);
        page.Press(MenuButton.Blue, MenuPhase.Press);
        Assert.Equal((Notes, "vinyl"), (page.Kind.Id, page.Item.Id));
        page.Press(MenuButton.Right, MenuPhase.Press);
        Assert.Equal((Lane, "bar"), (page.Kind.Id, page.Item.Id));
        page.Press(MenuButton.Left, MenuPhase.Press);
        Assert.Equal(Notes, page.Kind.Id);
        Assert.False(page.Press(MenuButton.Blue, MenuPhase.Repeat));
        Assert.False(page.Press(MenuButton.Yellow, MenuPhase.Press));
        Assert.False(page.Press(MenuButton.Down, MenuPhase.Release));
    }

    [Fact]
    public void Something_from_a_newer_version_counts_as_nothing_on_stage()
    {
        _book.Win("hologram");
        _book.Wear(Lane, "hologram");
        Assert.Null(Page().WornOf(Kinds[0]));
    }

    [Fact]
    public void The_page_says_how_the_guitars_go_together_with_the_characters()
    {
        var page = new ShopPage(_book, ShopCatalogue.Kinds, ShopCatalogue.Guitars.Take(1), new[] { new StageBoss("keith", "Keith", "", "Tour", IsBeaten: true) });
        Assert.Equal((ShopTexts.HowGuitarsWork, CharacterTexts.VenuesAreOff), (ShopTexts.Hint(page, venuesAreOff: false), ShopTexts.Hint(page, venuesAreOff: true)));
        Assert.Equal(ShopTexts.OnlyCareers, ShopTexts.Hint(Page(), venuesAreOff: true)); // the lanes are there without venues
        Assert.DoesNotContain("You play", ShopTexts.HowGuitarsWork); // it is also there for a guitar that is locked
    }

    /// <summary>Some names are more than one thing, such as "Ear defenders".</summary>
    [Fact]
    public void What_green_did_is_said_without_counting_the_things()
    {
        var item = ShopCatalogue.Guitars[0];
        var kind = ShopCatalogue.Kinds.Single(kind => kind.Id == item.Kind);
        Assert.Equal($"On stage from your next career song: {item.Name}.", ShopTexts.After(ShopStep.PutOn, item, kind));
        Assert.Equal($"{item.Name} is yours.", ShopTexts.After(ShopStep.Bought, item, kind));
    }

    private ShopPage Page() => new(_book, Kinds, Items, new[] { new StageBoss("keith", "Keith", "", "Tour", IsBeaten: false) });
}

public class ShopCatalogueTests
{
    /// <summary>One line on the page, at its size.</summary>
    private const int MostLetters = 132;

    private static readonly IReadOnlyList<ShopItem> All = ShopCatalogue.From(LookCatalogue.All).Concat(ShopCatalogue.Guitars).ToList();

    private static readonly int[] Prices = All.Where(item => item.Boss is null).Select(item => item.Price).OrderBy(price => price).ToArray();

    private static IEnumerable<(StageStory Stage, string Career)> Bosses => new[] { (Campaign.TheLastSignal.Stages, Campaign.TheLastSignal.Name), (Gh3Story.Tiers, "Guitar Hero III") }
        .SelectMany(career => career.Item1.Where(stage => stage.Figure is not null).Select(stage => (stage, career.Item2)));

    /// <summary>Its Id is what the player's file has, so it can never change.</summary>
    [Fact]
    public void Every_boss_leaves_their_guitar()
    {
        Assert.Equal(Bosses.Select(boss => (boss.Stage.Figure, $"guitar.{boss.Stage.Figure}")), ShopCatalogue.Guitars.Select(guitar => (guitar.Boss, guitar.Id)));
        Assert.Equal(GuitarFit.All.Select(fit => fit.Boss), ShopCatalogue.Guitars.Select(guitar => guitar.Boss!));
        Assert.All(ShopCatalogue.Guitars, guitar => Assert.InRange(guitar.About.Length, 1, 60));
    }

    /// <summary>In place of a receipt, so there is one for each and it is short.</summary>
    [Fact]
    public void Everything_for_sale_has_a_line_of_its_own_for_when_it_is_bought()
    {
        var lines = All.Where(item => item.Boss is null).Select(item => item.Sold).ToList();
        Assert.All(lines, line => Assert.InRange(line?.Length ?? 0, 1, 50));
        Assert.Distinct(lines);
        Assert.All(All.Where(item => item.Boss is not null), item => Assert.Null(item.Sold));
    }

    [Fact]
    public void Only_looks_that_are_ready_are_in_the_shop()
    {
        Assert.Equal(LookCatalogue.Ready.Select(look => look.Id).OrderBy(id => id), ShopCatalogue.Items.Select(item => item.Id).OrderBy(id => id));
        Assert.All(All, item => Assert.Contains(item.Kind, ShopCatalogue.Kinds.Select(kind => kind.Id)));
    }

    [Fact]
    public void The_cheapest_come_first_and_the_trophies_last() => Assert.All(ShopCatalogue.Kinds, kind =>
    {
        var items = All.Where(item => item.Kind == kind.Id).ToList();
        Assert.Equal(items.OrderBy(item => item.Boss is not null).ThenBy(item => item.Price), items);
    });

    /// <summary>Ten songs with three stars, and no boss yet.</summary>
    [Fact]
    public void The_first_evening_buys_something() => Assert.InRange(Prices[0], 1, Career(3).Take(10).Sum(song => Tips.ForSong(song, 7)));

    /// <summary>So there is something to save for, but nothing is out of reach.</summary>
    [Fact]
    public void The_dearest_needs_about_all_of_The_Last_Signal_and_everything_needs_it_more_than_once()
    {
        var fair = Career(3).Sum(song => Tips.ForSong(song, 7)) + Enumerable.Range(1, 7).Sum(stage => Tips.ForBoss(stage, 7));
        Assert.InRange(Prices[^1], 0.9 * fair, 1.1 * fair);
        Assert.InRange(Prices.Sum(), 3.5 * fair, 5 * fair);
        Assert.InRange(Prices.Count(price => price <= fair / 4), 4, Prices.Length); // and most evenings bring something
    }

    /// <summary>For everything in the catalogue, in each state that it can be in.</summary>
    [Fact]
    public void What_is_under_the_picture_fits_on_two_lines()
    {
        const int mostLetters = 92;
        var folder = Path.Combine(Path.GetTempPath(), $"StageHero tests {Guid.NewGuid()}");
        try
        {
            var book = new ShopBook(folder, _ => { });
            var bosses = Bosses.Select(boss => new StageBoss(boss.Stage.Figure!, boss.Stage.BossName!, "", boss.Career, false)).ToList();
            foreach (var item in All)
            {
                var page = new ShopPage(book, ShopCatalogue.Kinds, new[] { item }, bosses);
                Check(page, 0);
                Check(page, 12500);
                book.Win(item.Id);
                Check(page, 0);
                page.Take();
                Check(page, 0);
            }
        }
        finally { if (Directory.Exists(folder)) Directory.Delete(folder, recursive: true); }

        static void Check(ShopPage page, int money) => Assert.InRange(ShopTexts.About(page, money).Length, 1, mostLetters);
    }

    [Fact]
    public void The_texts_fit_on_one_line()
    {
        var texts = All.SelectMany(item => new[] { ShopStep.Bought, ShopStep.PutOn, ShopStep.TookOff }.Select(step => ShopTexts.After(step, item, ShopCatalogue.Kinds.Single(kind => kind.Id == item.Kind))!))
            .Concat(new[] { ShopTexts.OnlyCareers, ShopTexts.HowGuitarsWork, ShopTexts.Closed, ShopTexts.Empty, ShopTexts.Welcome(12500), ShopTexts.PaidUp(3000) });
        Assert.All(texts, text => Assert.InRange(text.Length, 1, MostLetters));
    }

    /// <summary>All 95 songs of The Last Signal, about as they are divided.</summary>
    private static IEnumerable<PaidSong> Career(int stars) => Enumerable.Range(0, 95).Select(i => new PaidSong($"song {i}", stars, i * 7 / 95 + 1, SlotKind.Song));
}

public sealed class ShopKeeperTests : IDisposable
{
    private static readonly IReadOnlyList<ShopKind> Kinds = ShopCatalogue.Kinds;

    private static readonly IReadOnlyList<ShopItem> Items = new[] { new ShopItem("garage", "lane", "Garage", "Old", 30), new ShopItem("bell", "lane", "Bell", "Loud", 0, Campaign.TheLastSignal.Stages[0].Figure) };

    private readonly string _folder = Path.Combine(Path.GetTempPath(), $"StageHero tests {Guid.NewGuid()}");
    private readonly Messages _messages = new();
    private readonly List<string> _errors = new();
    private readonly CareerBook _career;
    private ShopKeeper _shop;

    public ShopKeeperTests()
    {
        _career = Career();
        _shop = Shop();
    }

    public void Dispose()
    {
        if (Directory.Exists(_folder)) Directory.Delete(_folder, recursive: true);
    }

    [Fact]
    public void What_was_played_before_there_was_a_shop_counts_once()
    {
        Play(_career, 0, 4);
        _shop.Open(new[] { _career });
        Assert.Equal((46, "Tip jar: $4,600"), (_shop.Money, _shop.TipJar));
        Assert.Contains("have put $4,600 in it", _messages.Text);

        _messages.Clear();
        _shop = Shop();
        _shop.Open(new[] { Career() });
        Assert.Equal((46, ""), (_shop.Money, _messages.Text));
    }

    /// <summary>The songs that were played since then are counted at once, and that is saved. It must not hide the message.</summary>
    [Fact]
    public void The_player_hears_that_the_backup_is_used()
    {
        Play(_career, 0, 3);
        _shop.Open(new[] { _career });
        _shop.SongEnded(Play(_career, 1, 3), _career);
        File.WriteAllText(Path.Combine(_folder, "shop.json"), "oops");
        _shop = Shop();
        _shop.Open(new[] { _career });
        Assert.Contains("backup is used", _messages.Text);
        Assert.Equal(67, _shop.Money);
    }

    [Fact]
    public void Nobody_is_sent_to_a_shop_with_nothing_in_it()
    {
        Play(_career, 0, 3);
        _shop = Shop(Array.Empty<ShopItem>());
        _shop.Open(new[] { _career });
        Assert.Equal((33, ""), (_shop.Money, _messages.Text));
    }

    [Fact]
    public void A_new_player_hears_nothing_about_an_empty_jar()
    {
        _shop.Open(new[] { _career });
        Assert.Equal((0, ""), (_shop.Money, _messages.Text));
    }

    [Fact]
    public void The_moment_on_stage_says_what_a_song_brought()
    {
        _shop.Open(new[] { _career });
        var first = _shop.SongEnded(Play(_career, 0, 3), _career)!;
        Assert.Equal(("+$3,300 in the tip jar", 33), (first.Extra, first.Tips));
        Assert.Null(_shop.SongEnded(Play(_career, 0, 3), _career)!.Extra);
        Assert.Equal("+$2,900 in the tip jar", _shop.SongEnded(Play(_career, 0, 5), _career)!.Extra);
        Assert.Equal("Tip jar: $6,200 (+$6,200)", _shop.TipJar);
        Assert.True(_shop.Enter(new[] { _career }));
        Assert.Equal("Tip jar: $6,200", _shop.TipJar); // it is not news in the shop, or after that
        Assert.Equal("+$3,400 in the tip jar", _shop.SongEnded(Play(_career, 1, 3), _career)!.Extra);
        Assert.Equal("Tip jar: $9,600 (+$3,400)", _shop.TipJar);
        _shop.SongStarts();
        Assert.Equal("Tip jar: $9,600", _shop.TipJar);
        Assert.Null(_shop.SongEnded(null, _career));

        var failed = _career.SongEnded(_career[Level.Hard].Slots.First().Song, Level.Hard, End(3) with { Failed = true });
        Assert.Same(failed, _shop.SongEnded(failed, _career));
    }

    [Fact]
    public void A_beaten_boss_leaves_a_trophy()
    {
        _shop.Open(new[] { _career });
        var boss = _career[Level.Hard].Slots.First(slot => slot.Kind == SlotKind.Boss).Song;
        Assert.Equal("+$13,300 in the tip jar  |  New trophy: Bell", _shop.SongEnded(_career.SongEnded(boss, Level.Hard, End(3)), _career)!.Extra);

        Assert.True(_shop.Enter(new[] { _career }));
        _shop.Press(MenuButton.Down, MenuPhase.Press);
        Assert.Equal((ShopStep.PutOn, "bell"), (_shop.Take(), _shop.Looks.Lane));
        Assert.Equal(new Worn("bell", null, null), Shop().Looks);
    }

    [Fact]
    public void The_guitar_of_a_boss_is_on_stage_until_it_is_taken_off_and_only_if_this_version_has_it()
    {
        _shop = Shop(ShopCatalogue.Guitars.Take(1).ToList());
        _shop.Open(new[] { _career });
        var boss = _career[Level.Hard].Slots.First(slot => slot.Kind == SlotKind.Boss).Song;
        _shop.SongEnded(_career.SongEnded(boss, Level.Hard, End(3)), _career);
        Assert.Null(_shop.Guitar);
        Assert.True(_shop.Enter(new[] { _career }));
        Assert.Equal((ShopStep.PutOn, "keith"), (_shop.Take(), _shop.Guitar!.Boss));
        Assert.Null(Shop().Guitar);
        Assert.Equal(ShopStep.TookOff, _shop.Take());
        Assert.Null(_shop.Guitar);
    }

    /// <summary>Its file cannot be read, so it forgets the songs. The shop should not pay for those.</summary>
    [Fact]
    public void A_career_that_is_not_saved_pays_nothing()
    {
        Directory.CreateDirectory(_folder);
        File.WriteAllText(Path.Combine(_folder, "career.json"), "{ \"Version\": 99 }");
        var career = Career();
        _shop.Open(new[] { career });
        Assert.Null(_shop.SongEnded(Play(career, 0, 3), career)!.Extra);
        Assert.Equal(0, _shop.Money);
    }

    [Fact]
    public void The_shop_says_what_happened_and_asks_first()
    {
        Play(_career, 0, 5);
        _shop.Open(new[] { _career });
        Assert.Null(_shop.Scene);
        Assert.True(_shop.Enter(new[] { _career }));
        Assert.Equal(new LookScene("garage", null, null, null), _shop.Scene); // it is not a look, so nothing is around it
        Assert.Equal((ShopStep.Asked, ""), (_shop.Take(), _messages.Text));
        Assert.True(_shop.Refuse());
        Assert.False(_shop.Refuse());
        _shop.Take();
        Assert.Equal((ShopStep.Bought, 32), (_shop.Take(), _shop.Money));
        Assert.Equal("Garage is yours.", _messages.Text);
        _shop.Take();
        Assert.Equal("Back to Stage Tour's own lane.", _messages.Text);
        Assert.True(_shop.Press(MenuButton.Down, MenuPhase.Press));
        Assert.Equal("", _messages.Text); // it was about the one before
        _shop.Leave();
        Assert.Equal((null, ShopStep.Nothing, false), (_shop.Page, _shop.Take(), _shop.Press(MenuButton.Down, MenuPhase.Press)));
    }

    /// <summary>Once for each thing, also after a restart and after the money was spent on something else.</summary>
    [Fact]
    public void The_player_hears_once_that_there_is_enough_for_something()
    {
        var items = new[] { new ShopItem("a", "lane", "Cheap", "", 20), new ShopItem("b", "lane", "Dear", "", 30), new ShopItem("c", "lane", "Dearest", "", 50), Items[1] };
        _shop = Shop(items);
        _shop.Open(new[] { _career });
        Assert.Null(_shop.TakeWithinReach());
        _shop.SongEnded(Play(_career, 0, 3), _career);
        Assert.Equal("Enough in the jar for Dear!", _shop.TakeWithinReach()); // so also for the cheap one
        Assert.Null(_shop.TakeWithinReach());
        _shop.SongEnded(Play(_career, 1, 3), _career);
        _shop = Shop(items);
        _shop.Open(new[] { _career });
        Assert.Equal("Enough in the jar for Dearest!", _shop.TakeWithinReach());
        Assert.Null(_shop.TakeWithinReach());
    }

    [Fact]
    public void Nobody_has_to_say_what_the_player_has_seen_in_the_shop()
    {
        Play(_career, 0, 5);
        _shop.Open(new[] { _career });
        _shop.Enter(new[] { _career });
        _shop.Leave();
        Assert.Null(_shop.TakeWithinReach());
    }

    /// <summary>Files from before the shop said it have nothing about it, and stay good.</summary>
    [Fact]
    public void An_older_file_can_still_be_read()
    {
        Directory.CreateDirectory(_folder);
        File.WriteAllText(Path.Combine(_folder, "shop.json"), "{ \"Version\": 1, \"Earned\": { \"career\": 50 }, \"Owned\": {}, \"Worn\": {} }");
        _shop = Shop();
        _shop.Open(new[] { _career });
        Assert.Equal((50, "Enough in the jar for Garage!"), (_shop.Money, _shop.TakeWithinReach()));
        Assert.Empty(_errors);
    }

    [Fact]
    public void An_empty_shop_and_one_that_cannot_be_read_say_why()
    {
        Assert.False(Shop(Array.Empty<ShopItem>()).Enter(new[] { _career }));
        Assert.Equal(ShopTexts.Empty, _messages.Text);

        Directory.CreateDirectory(_folder);
        File.WriteAllText(Path.Combine(_folder, "shop.json"), "{ \"Version\": 99 }");
        var closed = Shop();
        Assert.False(closed.Enter(new[] { _career }));
        Assert.Contains("could not be read", _messages.Text);
        Assert.Equal((null, Worn.Nothing), (closed.TipJar, closed.Looks));
    }

    [Fact]
    public void If_the_page_cannot_be_drawn_the_shop_is_off_and_the_songs_go_on()
    {
        _shop.Open(new[] { _career });
        _shop.Enter(new[] { _career });
        Assert.True(_shop.Show((_, _) => { }));
        Assert.False(_shop.Show((_, _) => throw new InvalidOperationException("no picture")));
        Assert.Contains("no picture", _errors.Single());
        Assert.Equal((ShopTexts.Closed, false, null), (_messages.Text, _shop.Enter(new[] { _career }), _shop.TipJar));
        var moment = Play(_career, 0, 3);
        Assert.Same(moment, _shop.SongEnded(moment, _career));

        _shop = Shop(); // after a restart that song is counted
        _shop.Open(new[] { Career() });
        Assert.Equal(33, _shop.Money);
    }

    [Fact]
    public void Random_comes_with_the_second_thing_of_a_kind_and_brings_another_one_in_every_song()
    {
        _shop = Shop(new[] { new ShopItem("garage", "lane", "Garage", "", 1), new ShopItem("bar", "lane", "Bar", "", 1) });
        Play(_career, 0, 5);
        _shop.Open(new[] { _career });
        _shop.Enter(new[] { _career });
        var page = _shop.Page!;
        Buy();
        Assert.Equal(2, page.Lines.Count);
        _shop.Press(MenuButton.Down, MenuPhase.Press);
        Buy();
        Assert.Equal((3, "bar", true), (page.Lines.Count, page.Item.Id, page.Lines[0].IsRandom)); // the selected one is still what was bought

        _shop.Press(MenuButton.JumpStart, MenuPhase.Press);
        Assert.Equal(ItemState.Owned, page.StateOf(page.Item));
        Assert.Equal((ShopStep.PutOn, "Random"), (_shop.Take(), page.WornOf(page.Kind)!.Name));
        Assert.Equal(new[] { "garage", "bar", "garage" }, new[] { 0, 5, 10 }.Select(seconds => _shop.SceneAt(seconds)!.Selected));

        var played = Enumerable.Range(0, 8).Select(_ =>
        {
            _shop.SongStarts();
            var lane = _shop.Looks.Lane;
            Assert.Equal(lane, _shop.Looks.Lane); // also when the song starts again from the stage
            return lane;
        }).ToList();
        Assert.Equal(new[] { "bar", "garage" }, played.Distinct().OrderBy(id => id));
        Assert.All(played.Zip(played.Skip(1)), pair => Assert.NotEqual(pair.First, pair.Second));
        Assert.Contains(Shop().Looks.Lane, new[] { "bar", "garage" }); // it is saved

        Assert.Equal((ShopStep.TookOff, null), (_shop.Take(), _shop.Looks.Lane));

        void Buy()
        {
            _shop.Take();
            Assert.Equal(ShopStep.Bought, _shop.Take());
        }
    }

    [Fact]
    public void A_random_guitar_has_no_name_before_the_song()
    {
        var guitars = ShopCatalogue.Guitars.Take(1).ToList();
        Directory.CreateDirectory(_folder);
        File.WriteAllText(Path.Combine(_folder, "shop.json"), $"{{ \"Version\": 1, \"Earned\": {{}}, \"Owned\": {{ \"{guitars[0].Id}\": 0 }}, \"Worn\": {{ \"{ShopCatalogue.Guitar}\": \"random.{ShopCatalogue.Guitar}\" }} }}");
        _shop = Shop(guitars);
        _shop.Open(new[] { _career });
        Assert.Equal(("Random", "keith"), (_shop.GuitarName, _shop.Guitar!.Boss));
    }

    [Fact]
    public void Random_goes_through_all_of_them_before_one_comes_again()
    {
        var picks = new RandomPicks(new System.Random(7).Next);
        var yours = new[] { "a", "b", "c", "d" };
        for (var round = 0; round < 20; round++) Assert.Equal(yours, Enumerable.Range(0, 4).Select(_ => picks.Next("lane", yours)!).OrderBy(id => id));
        Assert.Equal(("z", "z", "z"), (picks.Next("notes", new[] { "z" }), picks.Next("notes", new[] { "z" }), picks.Now("notes")));
        Assert.Null(picks.Next("notes", Array.Empty<string>()));
        Assert.Null(picks.Now("notes"));
    }

    private EndMoment? Play(CareerBook career, int place, int stars) => career.SongEnded(career[Level.Hard].Slots.ElementAt(place).Song, Level.Hard, End(stars));

    private static SongEnd End(int stars) => new(Failed: false, Practice: false, Bot: false, AsChosen: true, SpeedPercentage: 100, Stars: stars);

    private CareerBook Career() => new(Campaign.TheLastSignal, TestSongs.Make(95), Campaign.TheLastSignal.FileIn(_folder), _ => { });

    private ShopKeeper Shop(IReadOnlyList<ShopItem>? items = null) => new(Kinds, items ?? Items, _folder, _messages, _ => { }, _errors.Add);

    private sealed class Messages : INotice
    {
        public string Text { get; private set; } = "";

        public void Show(string text, Tone tone, double seconds = 6) => Text = text;

        public void Clear() => Text = "";
    }
}
