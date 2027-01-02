using StageHero.Careers;
using StageHero.Looks;
using StageHero.Play;
using StageHero.Shop;
using StageHero.Songs;
using Xunit;

namespace StageHero.Tests;

/// <summary>For tests that need only one thing of it.</summary>
internal static class ShopBookSteps
{
    public static int Earn(this ShopBook book, string career, int worth) => book.Earn(new[] { (career, worth) }, Array.Empty<string>()).Added;

    public static IReadOnlyList<string> Win(this ShopBook book, params string[] trophies) => book.Earn(Array.Empty<(string, int)>(), trophies).Won;

    public static bool Buy(this ShopBook book, string id, int price) => book.Buy("Lane", id, price);
}

public sealed class ShopBookTests : IDisposable
{
    private readonly string _folder = Path.Combine(Path.GetTempPath(), $"StageHero tests {Guid.NewGuid()}");
    private readonly List<string> _errors = new();

    private string File => Path.Combine(_folder, "shop.json");

    public void Dispose()
    {
        if (Directory.Exists(_folder)) Directory.Delete(_folder, recursive: true);
    }

    [Fact]
    public void Only_what_is_new_goes_into_the_tip_jar()
    {
        var book = Open();
        Assert.True(book.IsNew);
        Assert.Equal((300, 300), (book.Earn("career", 300), book.Money));
        Assert.Equal((0, 300), (book.Earn("career", 300), book.Money));
        Assert.Equal((40, 340), (book.Earn("career", 340), book.Money));
        Assert.Equal((100, 440), (book.Earn("guitar-hero-3", 100), book.Money));

        var again = Open();
        Assert.False(again.IsNew);
        Assert.Equal((0, 440), (again.Earn("career", 340), again.Money));
    }

    [Fact]
    public void What_was_bought_is_paid_once_and_kept()
    {
        var book = Open();
        book.Earn("career", 500);
        Assert.False(book.Buy("dear", 501));
        Assert.True(book.Buy("lane", 300));
        Assert.False(book.Buy("lane", 100)); // they have it
        Assert.False(book.Buy("notes", 201));
        Assert.Equal((200, true, false, "lane"), (Open().Money, Open().Owns("lane"), Open().Owns("notes"), Open().Worn("Lane")));
        Assert.True(book.Buy("notes", 200)); // all that is left
        Assert.Equal(0, book.Money);
    }

    /// <summary>The career was deleted or damaged, or belongs to the other version of the mod.</summary>
    [Fact]
    public void A_career_that_is_gone_takes_no_money_with_it_and_pays_nothing_twice()
    {
        var book = Open();
        book.Earn("career", 500);
        book.Buy("lane", 400);
        Assert.Equal((0, 100), (book.Earn("career", 0), book.Money));

        var again = Open(); // and this one never hears of the career at all
        Assert.Equal((100, true), (again.Money, again.Owns("lane")));
        Assert.Equal((0, 100), (again.Earn("career", 480), again.Money));
        Assert.Equal((20, 120), (again.Earn("career", 520), again.Money));
    }

    /// <summary>The first stages paid more before. Without this, the next songs of who played then would bring nothing for a long time.</summary>
    [Fact]
    public void What_an_older_version_paid_more_stays_on_top_of_what_comes()
    {
        var book = Open();
        Assert.Equal((500, 500), (Count(book, 500, 0, rates: 1), book.Money));

        book = Open();
        Assert.Equal((0, 500), (Count(book, 300, 500, rates: 2), book.Money));
        Assert.Equal((40, 540), (Count(book, 340, 500, rates: 2), book.Money));

        book = Open();
        Assert.Equal((0, 540), (Count(book, 340, 500, rates: 2), book.Money));
        Assert.Equal((20, 560), (Count(book, 360, 500, rates: 2), book.Money));
        Assert.Equal((140, 700), (Count(book, 700, 560, rates: 3), book.Money)); // and a better pay later is not added to that
    }

    /// <summary>It was worth 500 once, and then it was begun again.</summary>
    [Fact]
    public void A_career_that_was_begun_again_is_not_paid_twice_when_the_pay_changes()
    {
        var book = Open();
        Count(book, 500, 0, rates: 1);
        Assert.Equal((0, 500), (Count(book, 10, 30, rates: 2), book.Money));
        Assert.Equal((0, 500), (Count(book, 480, 30, rates: 2), book.Money));
        Assert.Equal((10, 510), (Count(book, 490, 30, rates: 2), book.Money));
    }

    private static int Count(ShopBook book, int worth, int before, int rates) => book.Earn(new[] { ("career", worth) }, Array.Empty<string>(), (new[] { ("career", before) }, rates)).Added;

    [Fact]
    public void Trophies_are_free_and_stay()
    {
        var book = Open();
        book.Earn("career", 100);
        Assert.Equal(new[] { "bell" }, book.Win("bell"));
        Assert.Empty(book.Win("bell"));
        Assert.Empty(book.Win());
        Assert.Equal((true, 100), (Open().Owns("bell"), Open().Money));
    }

    [Fact]
    public void The_player_wears_one_thing_of_each_kind_and_only_their_own()
    {
        var book = Open();
        book.Win("a", "b", "c");
        book.Wear("Lane", "a");
        book.Wear("Notes", "c");
        book.Wear("Lane", "not theirs");
        Assert.Equal(("a", "c", null), (book.Worn("Lane"), book.Worn("Notes"), book.Worn("Power")));
        book.Wear("Lane", "b");
        book.Wear("Notes", null);
        Assert.Equal(("b", null), (Open().Worn("Lane"), Open().Worn("Notes")));
    }

    /// <summary>Such as after someone has changed the file.</summary>
    [Fact]
    public void What_the_player_does_not_have_is_not_worn()
    {
        Write("{ \"Version\": 1, \"Earned\": {}, \"Owned\": {}, \"Worn\": { \"Lane\": \"garage\" } }");
        Assert.Null(Open().Worn("Lane"));
    }

    [Fact]
    public void Each_step_is_saved_once()
    {
        Directory.CreateDirectory(File + ".tmp"); // so that every try to save is an error
        var book = Open();
        book.Earn(new[] { ("career", 500), ("guitar-hero-3", 100) }, new[] { "bell" });
        Assert.Single(_errors);
        book.Buy("Lane", "lane", 100);
        Assert.Equal((2, "lane"), (_errors.Count, book.Worn("Lane")));
        book.Earn(new[] { ("career", 500) }, new[] { "bell" });
        Assert.Equal(2, _errors.Count);
    }

    [Fact]
    public void What_this_version_does_not_know_stays_in_the_file()
    {
        Write("{ \"Version\": 1, \"Earned\": { \"later\": 900 }, \"Owned\": { \"hologram\": 250 }, \"Worn\": { \"Drummer\": \"hologram\" } }");
        var book = Open();
        Assert.Equal(650, book.Money);
        book.Earn("career", 10);
        Assert.Equal((660, true, "hologram"), (Open().Money, Open().Owns("hologram"), Open().Worn("Drummer")));
    }

    [Fact]
    public void There_is_never_less_than_nothing_in_the_jar()
    {
        Write("{ \"Version\": 1, \"Earned\": { \"career\": 100 }, \"Owned\": { \"lane\": 400 }, \"Worn\": {} }");
        Assert.Equal(0, Open().Money);
        Write("{ \"Version\": 1, \"Earned\": { \"career\": 2000000000, \"b\": 2000000000 }, \"Owned\": {}, \"Worn\": {} }");
        Assert.Equal(int.MaxValue, Open().Money);
    }

    [Theory]
    [InlineData("")]
    [InlineData("{ \"Version\": 1 }")]
    [InlineData("{ \"Version\": 1, \"Earned\": {}, \"Owned\": { \"lane\": -5000 }, \"Worn\": {} }")]
    [InlineData("{ \"Version\": 1, \"Earned\": {}, \"Owned\": {}, \"Worn\": { \"Lane\": null } }")]
    public void The_backup_is_used_when_the_file_is_damaged(string contents)
    {
        var book = Open();
        book.Earn("career", 500);
        book.Buy("lane", 300);
        Write(contents);

        var again = Open();
        Assert.Contains("backup", again.LoadProblem);
        Assert.Equal((true, false, 500), (again.IsOpen, again.Owns("lane"), again.Money)); // the price is back with it
        Assert.Contains("damaged", _errors.Single());
        Assert.True(again.Buy("lane", 300));
        Assert.Contains("backup", again.LoadProblem); // the player may not have seen it yet
        Assert.Null(again.SaveProblem);
    }

    [Fact]
    public void A_file_that_cannot_be_read_is_never_written_over()
    {
        const string newer = "{ \"Version\": 2 }";
        Write(newer);
        var book = Open();
        Assert.False(book.IsOpen);
        Assert.Contains("closed", book.LoadProblem);
        Assert.Equal(0, book.Earn("career", 500));
        Assert.Empty(book.Win("bell"));
        Assert.False(book.Buy("free", 0));
        book.Wear("Lane", null);
        Assert.Equal((0, null, newer), (book.Money, book.Worn("Lane"), System.IO.File.ReadAllText(File)));
    }

    [Fact]
    public void The_player_hears_that_it_is_not_being_saved()
    {
        Directory.CreateDirectory(File + ".tmp"); // so that nothing can be written there
        var book = Open();
        Assert.Equal(100, book.Earn("career", 100));
        Assert.Contains("not being saved", book.SaveProblem);
        Assert.Equal(100, book.Money);
    }

    [Theory]
    [InlineData(0, "$0")]
    [InlineData(90, "$9,000")]
    [InlineData(12500, "$1,250,000")]
    [InlineData(int.MaxValue, "$214,748,364,700")]
    public void Money_looks_the_same_in_every_language(int dollars, string expected) => Assert.Equal(expected, Tips.Money(dollars));

    [Theory]
    [InlineData(6, 5)]
    [InlineData(-1, 0)]
    public void A_song_pays_for_none_to_five_stars(int stars, int counts) => Assert.Equal(Tips.ForSong(Song("a", counts, 3), 7), Tips.ForSong(Song("a", stars, 3), 7));

    /// <summary>A garage has hundreds of dollars for a song, and the last stage many thousands.</summary>
    [Fact]
    public void Every_star_brings_something_and_the_first_stage_no_thousands()
    {
        Assert.All(Enumerable.Range(0, 200), i => Assert.InRange(Tips.ForSong(Song($"song {i}", 5, 1), 7), 7, 10));
        Assert.All(Enumerable.Range(0, 200), i => Assert.InRange(Tips.ForSong(Song($"song {i}", 5, 7), 7), 140, 180));
        foreach (var stages in new[] { 1, 6, 7, 8 })
        {
            foreach (var stage in Enumerable.Range(1, stages))
            {
                Assert.InRange(Tips.ForBoss(stage, stages), 20, 400);
                Assert.All(Enumerable.Range(0, 6), wish => Assert.InRange(Tips.ForRequest(stage, stages, wish), Tips.LeastPerRequest, 105));
                foreach (var kind in Enum.GetValues<SlotKind>())
                foreach (var id in Enumerable.Range(0, 200).Select(i => $"song {i}"))
                foreach (var stars in Enumerable.Range(1, 5))
                {
                    var added = Tips.ForSong(new(id, stars, stage, kind), stages) - Tips.ForSong(new(id, stars - 1, stage, kind), stages);
                    Assert.InRange(added, 1, 60); // for each single star
                }
            }
        }
    }

    [Fact]
    public void Later_stages_harder_stars_and_the_songs_themselves_make_a_difference()
    {
        Assert.All(Enumerable.Range(1, 6), stage => Assert.True(Tips.ForSong(Song("a", 3, stage + 1), 7) > Tips.ForSong(Song("a", 3, stage), 7)));
        Assert.True(Tips.ForSong(Song("a", 5, 4), 7) >= 1.8 * Tips.ForSong(Song("a", 3, 4), 7));
        Assert.True(Tips.ForSong(new("a", 3, 4, SlotKind.Secret), 7) > Tips.ForSong(Song("a", 3, 4), 7));
        Assert.True(Enumerable.Range(0, 95).Select(i => Tips.ForSong(Song($"song {i}", 3, 4), 7)).Distinct().Count() >= 5);
        Assert.Equal(new[] { 20, 40, 80, 140, 210, 300, 400 }, Enumerable.Range(1, 7).Select(stage => Tips.ForBoss(stage, 7)));
    }

    /// <summary>These numbers must stay the same, also in another version of .NET, or the same career would be worth something else.</summary>
    [Theory]
    [InlineData("a", 5, 1, 10)]
    [InlineData("Artist|Title", 3, 4, 38)]
    public void A_song_always_pays_the_same(string id, int stars, int stage, int expected) => Assert.Equal(expected, Tips.ForSong(Song(id, stars, stage), 7));

    [Fact]
    public void A_page_says_what_is_in_the_jar_and_what_is_new()
    {
        Assert.Equal("Tip jar: $124,000", Tips.InJar(1240, 0));
        Assert.Equal("Tip jar: $124,000 (+$3,000)", Tips.InJar(1240, 30));
        Assert.Null(Tips.Added(0, Array.Empty<string>()));
        Assert.Equal("+$3,000 in the tip jar", Tips.Added(30, Array.Empty<string>()));
        Assert.Equal("+$8,000 in the tip jar  |  New trophy: Building site", Tips.Added(80, new[] { "Building site" }));
        Assert.Equal("New trophies: Building site, The shovel", Tips.Added(0, new[] { "Building site", "The shovel" }));
    }

    private static PaidSong Song(string id, int stars, int stage) => new(id, stars, stage, SlotKind.Song);

    private void Write(string contents)
    {
        Directory.CreateDirectory(_folder);
        System.IO.File.WriteAllText(File, contents);
    }

    private ShopBook Open() => new(_folder, _errors.Add);
}

public sealed class CareerWorthTests : IDisposable
{
    private readonly string _folder = Path.Combine(Path.GetTempPath(), $"StageHero tests {Guid.NewGuid()}");

    public void Dispose()
    {
        if (Directory.Exists(_folder)) Directory.Delete(_folder, recursive: true);
    }

    [Fact]
    public void Each_new_star_pays_on_each_difficulty()
    {
        var book = Open();
        Assert.Equal(0, WorthOf(book));
        Play(book, Level.Hard, Song(book, Level.Hard, 0), 3);
        Assert.Equal(5, WorthOf(book));
        Play(book, Level.Hard, Song(book, Level.Hard, 0), 2); // worse than before
        Assert.Equal(5, WorthOf(book));
        Play(book, Level.Hard, Song(book, Level.Hard, 0), 5);
        Assert.Equal(9, WorthOf(book));
        Play(book, Level.Easy, Song(book, Level.Easy, 0), 4);
        Assert.Equal((16, 16), (WorthOf(book), WorthOf(Open())));
        book.SongEnded(Song(book, Level.Hard, 1), Level.Hard, End(5) with { Failed = true });
        Assert.Equal(16, WorthOf(book));
    }

    [Fact]
    public void A_boss_pays_once_for_all_difficulties()
    {
        var book = Open();
        Play(book, Level.Hard, Boss(book, Level.Hard), 3);
        Assert.Equal(25, WorthOf(book));
        Play(book, Level.Expert, Boss(book, Level.Expert), 3);
        Assert.Equal(30, WorthOf(book));
    }

    [Fact]
    public void Songs_that_the_game_no_longer_has_still_count()
    {
        var book = Open();
        foreach (var slot in book[Level.Hard].Stages[0].Slots) Play(book, Level.Hard, slot.Song, 3);
        Assert.Equal(WorthOf(book), WorthOf(Open(TestSongs.Make(95).Skip(5).ToList())));
    }

    /// <summary>The prices in the shop follow from these.</summary>
    [Theory]
    [InlineData(3, 5102)]
    [InlineData(4, 6664)]
    [InlineData(5, 8488)]
    public void The_Last_Signal_pays_this_much_on_one_difficulty(int stars, int expected)
    {
        var book = Open();
        foreach (var slot in book[Level.Hard].Slots.ToList()) Play(book, Level.Hard, slot.Song, stars);
        Assert.Equal(expected, WorthOf(book));
    }

    private static int WorthOf(CareerBook book) => ShopKeeper.WorthOf(book);

    private static Song Song(CareerBook book, Level level, int place) => book[level].Slots.ElementAt(place).Song;

    private static Song Boss(CareerBook book, Level level) => book[level].Slots.First(slot => slot.Kind == SlotKind.Boss).Song;

    private static void Play(CareerBook book, Level level, Song song, int stars) => book.SongEnded(song, level, End(stars));

    private static SongEnd End(int stars) => new(Failed: false, Practice: false, Bot: false, AsChosen: true, SpeedPercentage: 100, Stars: stars);

    private CareerBook Open(IReadOnlyList<Song>? songs = null) => new(Campaign.TheLastSignal, songs ?? TestSongs.Make(95), Campaign.TheLastSignal.FileIn(_folder), _ => { });
}
