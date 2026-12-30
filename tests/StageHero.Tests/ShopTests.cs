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
    [InlineData(90, "$90")]
    [InlineData(12500, "$12,500")]
    public void Money_looks_the_same_in_every_language(int dollars, string expected) => Assert.Equal(expected, Tips.Money(dollars));

    [Theory]
    [InlineData(6, 50)]
    [InlineData(5, 50)]
    [InlineData(3, 30)]
    [InlineData(-1, 0)]
    public void A_song_pays_for_none_to_five_stars(int stars, int expected)
    {
        Assert.Equal(expected, Tips.For(new[] { stars }, 0));
        Assert.Equal(expected + 30 + 200, Tips.For(new[] { stars, 3 }, 2));
    }

    [Fact]
    public void A_page_says_what_is_in_the_jar_and_what_is_new()
    {
        Assert.Equal("Tip jar: $1,240", Tips.InJar(1240, 0));
        Assert.Equal("Tip jar: $1,240 (+$30)", Tips.InJar(1240, 30));
        Assert.Null(Tips.Added(0, Array.Empty<string>()));
        Assert.Equal("+$30 in the tip jar", Tips.Added(30, Array.Empty<string>()));
        Assert.Equal("+$80 in the tip jar  |  New trophy: Building site", Tips.Added(80, new[] { "Building site" }));
        Assert.Equal("New trophies: Building site, The shovel", Tips.Added(0, new[] { "Building site", "The shovel" }));
    }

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
        Assert.Equal(30, WorthOf(book));
        Play(book, Level.Hard, Song(book, Level.Hard, 0), 2); // worse than before
        Assert.Equal(30, WorthOf(book));
        Play(book, Level.Hard, Song(book, Level.Hard, 0), 5);
        Assert.Equal(50, WorthOf(book));
        Play(book, Level.Easy, Song(book, Level.Easy, 0), 4);
        Assert.Equal((90, 90), (WorthOf(book), WorthOf(Open())));
        book.SongEnded(Song(book, Level.Hard, 1), Level.Hard, End(5) with { Failed = true });
        Assert.Equal(90, WorthOf(book));
    }

    [Fact]
    public void A_boss_pays_once_for_all_difficulties()
    {
        var book = Open();
        Play(book, Level.Hard, Boss(book, Level.Hard), 3);
        Assert.Equal(130, WorthOf(book));
        Play(book, Level.Expert, Boss(book, Level.Expert), 3);
        Assert.Equal(160, WorthOf(book));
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
    [InlineData(3, 3550)]
    [InlineData(4, 4500)]
    [InlineData(5, 5450)]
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
