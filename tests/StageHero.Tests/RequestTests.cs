using System.Text.RegularExpressions;
using StageHero.Careers;
using StageHero.Play;
using StageHero.Shop;
using StageHero.Songs;
using Xunit;

namespace StageHero.Tests;

public sealed class RequestTests : IDisposable
{
    private readonly string _folder = Path.Combine(Path.GetTempPath(), $"StageHero tests {Guid.NewGuid()}");
    private readonly List<string> _errors = new();
    private readonly Random _random = new(7);

    private string CareerPath => Path.Combine(_folder, "career.json");

    public void Dispose()
    {
        if (Directory.Exists(_folder)) Directory.Delete(_folder, recursive: true);
    }

    [Fact]
    public void There_are_enough_wishes_and_all_fit_on_their_line()
    {
        var wishes = Enumerable.Range(0, RequestWords.Count).SelectMany(line => Enumerable.Range(0, 6).Select(stars => RequestWords.Wish(line, stars, 5))).ToList();
        Assert.InRange(RequestWords.Count, 20, 200);
        Assert.Equal(wishes.Count, wishes.Distinct().Count());
        Assert.All(wishes, wish => Assert.InRange(wish.Length, 1, 68));
        Assert.All(wishes, wish => Assert.False(Regex.IsMatch(wish, @"\b(he|she|him|her|his|hers|guy|girl|boy|man|woman|mother|father|sir|lady)\b", RegexOptions.IgnoreCase), wish));
        Assert.Equal("Someone at the bar wants this one again. Four stars.", RequestWords.Wish(0, 4, 4));
        Assert.Equal("Someone at the bar wants this one again. One star.", RequestWords.Wish(0, 1, 0));
        Assert.Equal("Someone at the bar wants this one again. Five stars.", RequestWords.Wish(0, 5, 4));
        Assert.Equal("Someone at the bar wants this one again. Five stars again.", RequestWords.Wish(0, 5, 5));
        Assert.Equal("Someone at the bar wants this one again. All of it, please.", RequestWords.Wish(0, 0, 5));
        Assert.Equal(RequestWords.Wish(1, 3, 3), RequestWords.Wish(RequestWords.Count + 1, 3, 3)); // one of a later version
    }

    [Fact]
    public void The_crowd_asks_once_it_knows_three_songs()
    {
        var book = Open();
        foreach (var id in new[] { "s0", "s1" }) Play(book, id, 3);
        Play(book, "s13", 3); // a boss does not count
        Assert.Null(Now(book));
        Play(book, "s2", 3);
        Assert.Contains(Now(book)!.Slot.Song.Id, new[] { "s0", "s1" }); // not what they have only just heard
        Assert.Null(book[Level.Easy].Requests.Current);
    }

    /// <summary>Also for each career of the player's own songs.</summary>
    [Fact]
    public void They_only_ask_for_fair_things_and_never_twice_in_a_row()
    {
        foreach (var (book, songs) in new[] { (Open(), TestSongs.Make(95)), (Gh3(), Gh3Songs.Songs) })
        {
            var career = book[Level.Hard];
            foreach (var slot in career.Slots.ToList()) book.SongEnded(slot.Song, Level.Hard, End(_random.Next(6)));
            var before = Now(book)!;
            var lines = new List<int> { career.Requests.Line!.Value };
            var kinds = new HashSet<int>();
            for (var i = 0; i < 300; i++)
            {
                var best = career.Stars(before.Slot.Song)!.Value;
                Assert.Equal(SlotKind.Song, before.Slot.Kind);
                Assert.True(before.Stars == best || before.Stars == best + 1 && best < 5 || best == 5 && before.Stars == 0, $"{before.Stars} with {best}");
                kinds.Add(before.Stars - best);

                Assert.True(book.SongEnded(before.Slot.Song, Level.Hard, End(before.Stars))!.IsRequest);
                Assert.Equal(i + 1, book.RequestsPlayed);
                var next = Now(book)!;
                Assert.NotEqual(before.Slot, next.Slot);
                lines.Add(career.Requests.Line!.Value);
                before = next;
            }

            Assert.Equal(new[] { -5, 0, 1 }, kinds.OrderBy(each => each));
            for (var i = 0; i < lines.Count; i++) Assert.DoesNotContain(lines[i], lines.Skip(i + 1).Take(Requests.LinesApart - 1));
            Assert.Equal(RequestWords.Count, lines.Distinct().Count());
        }
    }

    [Fact]
    public void Two_difficulties_do_not_have_the_same_wish()
    {
        var book = Open();
        foreach (var level in Enum.GetValues<Level>()) foreach (var id in new[] { "s0", "s1", "s2", "s3" }) book.SongEnded(Song(id), level, End(3));
        for (var i = 0; i < 100; i++)
        {
            Assert.Equal(4, Enum.GetValues<Level>().Select(level => book[level].Requests.Line).Distinct().Count());
            var level = (Level)_random.Next(4);
            var request = book[level].Requests.Current!;
            book.SongEnded(request.Slot.Song, level, End(5));
        }
    }

    [Fact]
    public void It_stays_until_it_is_played_also_after_a_restart()
    {
        var book = OpenWithFour();
        var asked = Now(book)!;
        Play(book, Enumerable.Range(0, 4).Select(i => $"s{i}").First(id => id != asked.Slot.Song.Id), 5);
        Play(book, "s4", 3);
        book.SongEnded(asked.Slot.Song, Level.Hard, End(5) with { Failed = true });
        book.SongEnded(asked.Slot.Song, Level.Hard, End(5) with { Practice = true });
        Play(book, asked.Slot.Song.Id, 5, Level.Easy);
        for (var i = 0; i < 5; i++)
        {
            Assert.Equal(asked, Now(book));
            book = Open();
        }

        Assert.Equal(0, book.RequestsPlayed);
        Play(book, asked.Slot.Song.Id, 5);
        Assert.Equal(1, Open().RequestsPlayed);
        Assert.Equal(Now(book), Now(Open()));
        Assert.Equal(Lines(book), Lines(Open()));

        static IReadOnlyList<int> Lines(CareerBook of) => of[Level.Hard].Requests.Save()!.Lines!;
    }

    /// <summary>Or a player who never gets the star that is missing would never be paid again.</summary>
    [Fact]
    public void Who_falls_short_is_asked_for_one_star_less()
    {
        var book = Open(new SavedRequests(4, "s1", 4, new[] { 0 }));
        Assert.Equal("Someone at the bar wants this one again. Four stars.", Now(book)!.Wish);
        Assert.Equal("The crowd pays $500 if you pass this song with four stars. Fall short, and they settle for three stars.", RequestWords.Goal(Now(book)!));

        Assert.False(book.SongEnded(Song("s1"), Level.Hard, End(3))!.IsRequest);
        Assert.Equal("Passed! The crowd had asked for four stars. Now they settle for three stars.", book.TakeNews()!.Text);
        Assert.Equal((4, 3), (book.RequestsPlayed, Now(Open())!.Stars));

        Play(book, "s1", 0);
        Play(book, "s1", 0);
        Assert.Equal("The crowd pays $400 if you pass this song with one star. Fall short, and any pass will do.", RequestWords.Goal(Now(book)!));
        Play(book, "s1", 0);
        Assert.Equal("The crowd pays $400 if you play this song to its end.", RequestWords.Goal(Now(book)!));
        Assert.True(book.SongEnded(Song("s1"), Level.Hard, End(0))!.IsRequest);
        Assert.Equal((5, 3), (book.RequestsPlayed, book[Level.Hard].Stars(Song("s1")))); // the player's best is still theirs
    }

    [Fact]
    public void The_player_hears_that_they_played_it_and_what_comes_next()
    {
        var book = Open(new SavedRequests(0, "s1", 3, new[] { 0 }));
        book.TakeNews();
        var moment = SongVerdict.For(book, Song("s1"), Level.Hard, End(3))!;
        Assert.Equal((SongVerdict.Request, true, MomentSize.Song), (moment.Title, moment.IsRequest, moment.Size));
        var next = Now(book)!;
        var news = book.TakeNews()!;
        Assert.Equal(new CareerNews($"You played the request, and the crowd paid $500! The next one is in stage 1: {next.Slot.Song.Title}"), news);

        Assert.False(SongVerdict.For(book, Song("s1"), Level.Hard, End(3))!.IsRequest); // from the stage once more
        Assert.Equal((SongVerdict.AllStars, SongVerdict.Better, SongVerdict.Request), (SongVerdict.Words(5, 5, true), SongVerdict.Words(4, 3, true), SongVerdict.Words(1, 1, true)));
    }

    [Fact]
    public void The_news_about_it_is_still_told_when_the_song_is_started_again_from_the_stage()
    {
        var book = Open(new SavedRequests(0, "s1", 4, new[] { 0 }));
        Play(book, "s1", 3);
        Play(book, "s1", 3);
        Play(book, "s1", 3);
        Assert.StartsWith("You played the request", book.TakeNews()!.Text);
    }

    [Fact]
    public void Who_has_played_before_there_were_requests_gets_one_with_the_page()
    {
        Write("");
        var book = Open();
        Assert.Null(Now(book));
        var picker = new SongPicker(book, Venues, Level.Hard);
        var asked = Now(book);
        Assert.NotNull(asked);
        Assert.Equal((asked, 0), (Now(Open()), Open().RequestsPlayed));
        Assert.True(File.Exists(CareerPath + ".bak"));
        Assert.Equal(4, picker.Career.Slots.Count(picker.Career.IsDone));

        for (var i = 0; i < 4; i++) picker.Press(MenuButton.Blue, MenuPhase.Press);
        Assert.Equal(asked, Now(book)); // looking at the others does not change it
        Assert.Null(book[Level.Easy].Requests.Current);
    }

    /// <summary>The first save of such a file is also what ends that news.</summary>
    [Fact]
    public void It_does_not_take_away_the_news_that_there_is_a_story()
    {
        Write("", told: "");
        _ = new SongPicker(Open(), Venues, Level.Hard);
        var book = Open(); // the game was closed on the first page
        _ = new SongPicker(book, Venues, Level.Hard);
        var asked = Now(book);
        Assert.Contains("has a story now", book.TakeNews()!.Text);
        Assert.Equal(asked, Now(Open()));
        Assert.Null(Open().TakeNews());
    }

    [Theory]
    [InlineData(",\"Requests\":null", 0)]
    [InlineData(",\"Requests\":{}", 0)]
    [InlineData(",\"Requests\":{\"Played\":7}", 7)]
    [InlineData(",\"Requests\":{\"Played\":7,\"Song\":\"gone\",\"Stars\":3,\"Lines\":[1]}", 7)]
    [InlineData(",\"Requests\":{\"Played\":7,\"Song\":\"s13\",\"Stars\":3,\"Lines\":[1]}", 7)] // the boss
    [InlineData(",\"Requests\":{\"Played\":7,\"Song\":\"s20\",\"Stars\":0,\"Lines\":[1]}", 7)] // not passed
    [InlineData(",\"Requests\":{\"Played\":7,\"Song\":\"s0\",\"Stars\":5,\"Lines\":[1]}", 7)] // too hard
    [InlineData(",\"Requests\":{\"Played\":7,\"Song\":\"s0\",\"Stars\":3,\"Lines\":null}", 7)]
    [InlineData(",\"Requests\":{\"Played\":-7,\"Song\":\"s0\",\"Stars\":-3,\"Lines\":[-1,99999]}", 0)]
    [InlineData(",\"Requests\":{\"Played\":7,\"Mood\":\"loud\",\"Lines\":[1,2,3,4,5,6,7,8,9,10,11,12,13,14,15,16,17,18,19,20,21,22,23,24,25,26,27]},\"Later\":[1]", 7)]
    public void Any_file_goes_on_with_a_fair_request(string more, int played)
    {
        Write(more);
        var book = Open();
        _ = new SongPicker(book, Venues, Level.Hard);
        var request = Now(book)!;
        Assert.Equal((played, true), (book.RequestsPlayed, request.Stars <= book[Level.Hard].Stars(request.Slot.Song) + 1));
        Assert.Contains(request.Slot.Song.Id, new[] { "s0", "s1", "s2", "s3" });
        Play(book, request.Slot.Song.Id, 5);
        Assert.Equal((played + 1, 5), (Open().RequestsPlayed, Open()[Level.Hard].Stars(request.Slot.Song)));
        Assert.Empty(_errors);
    }

    [Fact]
    public void A_career_that_cannot_be_read_has_no_requests()
    {
        Directory.CreateDirectory(_folder);
        File.WriteAllText(CareerPath, "{ \"Version\": 99 }");
        var book = Open();
        for (var i = 0; i < 5; i++) Play(book, $"s{i}", 3);
        Assert.Null(Now(book));
    }

    [Fact]
    public void Each_request_pays_once_on_top_of_new_stars()
    {
        var (book, shop) = (Open(new SavedRequests(0, "s1", 4, new[] { 0 })), Shop());
        shop.Open(new[] { book });
        Assert.Equal(19, shop.Money); // four songs with three stars

        Assert.Null(End(shop, book, "s1", 3)!.Extra);
        var moment = End(shop, book, "s1", 4)!; // three would have been enough by now
        Assert.Equal(("+$700 in the tip jar  |  Request played!", 2 + 5), (moment.Extra, moment.Tips));
        Assert.Null(End(shop, book, "s1", 4)!.Extra);
        Assert.Equal(26, shop.Money);

        for (var i = 0; i < 2; i++)
        {
            (book, shop) = (Open(), Shop());
            shop.Open(new[] { book });
            Assert.Equal(26, shop.Money);
        }

        var next = Now(book)!;
        var best = book[Level.Hard].Stars(next.Slot.Song)!.Value;
        Assert.Equal(next.Pay + ForSong(Math.Max(next.Stars, best)) - ForSong(best), End(shop, book, next.Slot.Song.Id, next.Stars)!.Tips);

        int ForSong(int stars) => Tips.ForSong(new(next.Slot.Song.Id, stars, next.Slot.Stage, SlotKind.Song), 7);
    }

    /// <summary>The page has not shown it either.</summary>
    [Fact]
    public void Without_a_tip_jar_nobody_hears_about_requests_but_they_count()
    {
        var book = Open(new SavedRequests(0, "s1", 3, new[] { 0 }));
        book.TakeNews();
        book.CrowdPays = false;
        Assert.False(book.SongEnded(Song("s1"), Level.Hard, End(3))!.IsRequest);
        Assert.DoesNotContain("crowd", book.TakeNews()!.Text);
        Assert.Equal(1, Open().RequestsPlayed);
    }

    /// <summary>What was played while the shop was off is paid by the next count.</summary>
    [Fact]
    public void A_request_that_was_not_paid_yet_is_paid_later()
    {
        var book = Open(new SavedRequests(0, "s1", 3, new[] { 0 }));
        Shop().Open(new[] { book });
        Play(book, "s1", 3);
        var shop = Shop();
        shop.Open(new[] { Open() });
        Assert.Equal(19 + Tips.LeastPerRequest, shop.Money);
    }

    /// <summary>It has forgotten how many there were, but the page says that this one pays.</summary>
    [Fact]
    public void A_career_that_is_begun_again_still_pays_for_its_requests_and_nothing_twice()
    {
        var shop = Shop();
        shop.Open(new[] { Open(new SavedRequests(10, "s1", 3, new[] { 0 })) });
        Assert.Equal(49, shop.Money);

        Delete(CareerPath);
        var book = OpenWithFour();
        shop = Shop();
        shop.Open(new[] { book });
        Assert.Equal(49, shop.Money);
        var paid = Paid(book, shop);
        shop = Shop();
        shop.Open(new[] { Open() });
        Assert.Equal(49 + paid, shop.Money);
        Paid(book, shop);

        static int Paid(CareerBook of, ShopKeeper to)
        {
            var request = of[Level.Hard].Requests.Current!;
            var before = to.Money;
            to.SongEnded(of.SongEnded(request.Slot.Song, Level.Hard, End(request.Stars)), of);
            Assert.InRange(request.Pay, 3, 60);
            Assert.InRange(to.Money - before, request.Pay, request.Pay + 20); // and maybe a new star
            return to.Money - before;
        }
    }

    /// <summary>The last stage pays more than it did, and the first one less.</summary>
    [Fact]
    public void What_was_played_before_pays_the_rest_once_and_says_so()
    {
        var book = Open();
        foreach (var slot in book[Level.Hard].Stages[6].Slots.ToList()) Play(book, slot.Song.Id, 3);
        var (before, now) = (book[Level.Hard].Stages[6].Slots.Count * 30 + 50, ShopKeeper.WorthOf(book));
        Assert.True(now > 2 * before);
        WriteShop($"{{\"career\":{before}}}", "{\"lane.garage\":120}");
        var messages = new Messages();
        var shop = Shop(messages);
        shop.Open(new[] { book });
        Assert.Equal((now - 120, ShopTexts.PaidUp(now - before)), (shop.Money, messages.Text));
        Assert.Contains("\"BossPay\"", File.ReadAllText(Path.Combine(_folder, "shop.json")));

        messages = new Messages();
        shop = Shop(messages);
        shop.Open(new[] { book });
        Assert.Equal((now - 120, ""), (shop.Money, messages.Text));

        var boss = book[Level.Hard].Slots.First(slot => slot is { Stage: 2, Kind: SlotKind.Boss }).Song;
        book.SongEnded(boss, Level.Hard, End(3)); // while the shop did not work
        shop = Shop(messages);
        shop.Open(new[] { book });
        Assert.Equal((now - 120 + Tips.ForBoss(2, 7) + Tips.ForSong(new(boss.Id, 3, 2, SlotKind.Boss), 7), ""), (shop.Money, messages.Text)); // that is no gift
    }

    /// <summary>Four songs and a boss in the first stage were worth 200 at first, and are 44 now.</summary>
    [Fact]
    public void Who_had_more_keeps_it_and_the_next_song_pays_all_the_same()
    {
        var book = OpenWithFour();
        Play(book, "s13", 3);
        WriteShop("{\"career\":200}", "{}");
        var messages = new Messages();
        var shop = Shop(messages);
        shop.Open(new[] { book });
        Assert.Equal((200, ""), (shop.Money, messages.Text));

        for (var i = 4; i < 6; i++)
        {
            shop = Shop();
            shop.Open(new[] { book });
            var before = shop.Money;
            var tips = End(shop, book, $"s{i}", 5)!.Tips;
            Assert.InRange(tips, 7, 20);
            Assert.Equal(before + tips, shop.Money);
        }
    }

    [Fact]
    public void Only_what_the_better_pay_adds_is_called_a_gift()
    {
        var book = Open();
        var songs = book[Level.Hard].Stages[6].Slots.Where(slot => slot.Kind == SlotKind.Song).Select(slot => slot.Song.Id).ToList();
        foreach (var song in songs) Play(book, song, 3);
        WriteShop($"{{\"career\":{songs.Count * 30 - 30}}}", "{}"); // a song was not counted yet
        var messages = new Messages();
        Shop(messages).Open(new[] { book });
        Assert.Equal(ShopTexts.PaidUp(ShopKeeper.WorthOf(book) - songs.Count * 30), messages.Text);

        Delete(Path.Combine(_folder, "shop.json"));
        WriteShop("{\"career\":9000}", "{}"); // the career was begun again, and has paid all of this
        var shop = Shop(messages = new Messages());
        shop.Open(new[] { book });
        Assert.Equal((9000, ""), (shop.Money, messages.Text));
    }

    [Fact]
    public void Who_opens_the_shop_for_the_first_time_is_only_welcomed()
    {
        var book = OpenWithFour();
        Play(book, "s13", 3);
        var messages = new Messages();
        Shop(messages).Open(new[] { book });
        Assert.StartsWith("New: a tip jar!", messages.Text);
        Assert.Contains($"{Tips.Money(ShopKeeper.WorthOf(book))} in it", messages.Text);
        Shop(messages = new Messages()).Open(new[] { book });
        Assert.Equal("", messages.Text);
    }

    private static readonly IReadOnlyList<Venue> Venues = Enumerable.Range(1, 7).Select(i => new Venue((byte)i, $"V{i}")).ToList();

    private static Request? Now(CareerBook book) => book[Level.Hard].Requests.Current;

    private CareerBook Open() => new(Campaign.TheLastSignal, TestSongs.Make(95), new CareerFile(CareerPath, 7), _errors.Add, _random.Next);

    private CareerBook Gh3() => new(Gh3Songs.Campaign, Gh3Songs.Songs, Gh3Songs.Campaign.FileIn(_folder), _errors.Add, _random.Next);

    /// <summary>With three stars on the first four songs, and this request.</summary>
    private CareerBook Open(SavedRequests requests)
    {
        Write($",\"Requests\":{System.Text.Json.JsonSerializer.Serialize(requests)}");
        return Open();
    }

    private CareerBook OpenWithFour()
    {
        var book = Open();
        for (var i = 0; i < 4; i++) Play(book, $"s{i}", 3);
        return book;
    }

    private void Write(string more, string told = ",\"Told\":1")
    {
        var stages = StageSongs.Divide(TestSongs.Make(95), 7).Select(stage =>
            $"{{\"Songs\":[{string.Join(",", stage.Songs.Select(id => $"\"{id}\""))}],\"Boss\":\"{stage.Boss}\",\"Secrets\":[{string.Join(",", stage.Secrets.Select(id => $"\"{id}\""))}]}}");
        Directory.CreateDirectory(_folder);
        File.WriteAllText(CareerPath, $"{{\"Version\":1,\"Standard\":{{\"Hard\":{{\"Stages\":[{string.Join(",", stages)}],\"Stars\":{{\"s0\":3,\"s1\":3,\"s2\":3,\"s3\":3}}{told}{more}}}}}}}");
    }

    /// <summary>A file from the first version of the shop.</summary>
    private void WriteShop(string earned, string owned) => File.WriteAllText(Path.Combine(_folder, "shop.json"), $"{{\"Version\":1,\"Earned\":{earned},\"Owned\":{owned},\"Worn\":{{}}}}");

    private static void Delete(string path)
    {
        File.Delete(path);
        File.Delete(path + ".bak");
    }

    private ShopKeeper Shop(INotice? notice = null) => new(ShopCatalogue.Kinds, new[] { new ShopItem("lane.garage", "lane", "Garage", "Old", 120) }, _folder, notice ?? new Messages(), _ => { }, _errors.Add);

    private static EndMoment? End(ShopKeeper shop, CareerBook book, string id, int stars) => shop.SongEnded(book.SongEnded(Song(id), Level.Hard, End(stars)), book);

    private static SongEnd End(int stars) => new(Failed: false, Practice: false, Bot: false, AsChosen: true, SpeedPercentage: 100, Stars: stars);

    private static void Play(CareerBook book, string id, int stars, Level level = Level.Hard) => book.SongEnded(Song(id), level, End(stars));

    private static Song Song(string id) => TestSongs.Make(95).Single(song => song.Id == id);

    private sealed class Messages : INotice
    {
        public string Text { get; private set; } = "";

        public void Show(string text, Tone tone, double seconds = 6) => Text = text;

        public void Clear() => Text = "";
    }
}
