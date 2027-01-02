using StageHero.Careers;
using StageHero.Play;
using StageHero.Songs;
using Xunit;

namespace StageHero.Tests;

public class Gh3SetlistTests
{
    [Theory]
    [InlineData("[song]\r\nname = A\r\nunlock_id = gh3_2.4\r\nunlocks_id = gh3s_2.4\r\n", "gh3_2.4")]
    [InlineData("unlocks_id = gh3s_1.1\nunlock_require = gh3_1enc\nunlock_id=gh3_2.1", "gh3_2.1")]
    [InlineData("unlock_id = \r\nunlock_require = gh3_1enc\r\n", "")]
    [InlineData("name = A", "")]
    public void The_place_in_the_career_comes_from_the_song_file(string ini, string place) => Assert.Equal(new AddedSong("a", "A", place), AddedSong.Read("a", "A", ini));

    [Fact]
    public void The_career_version_of_a_boss_says_so() =>
        Assert.True(AddedSong.Read("a", "A", "name = A\r\nloading_phrase = Slash! This is the Career Boss Battle version of the song.\r\n").IsCareerBoss);

    [Fact]
    public void The_careers_own_boss_songs_come_first_in_whatever_order_the_songs_are()
    {
        var both = Gh3Songs.Added.Append(new("a full devil", "The Devil Went Down to Georgia", "")).Append(new("a full slash", "Slash Guitar Battle", "")).ToList();
        Assert.Equal(new[] { "slash", "devil" }, BossesOf(both));
        Assert.Equal(new[] { "slash", "devil" }, BossesOf(both.AsEnumerable().Reverse()));
        Assert.Equal(new[] { "a full slash", "a full devil" }, BossesOf(both.Where(song => song.Id is not ("slash" or "devil"))));

        static IEnumerable<string?> BossesOf(IEnumerable<AddedSong> songs) => GhSetlists.Gh3.Find(songs, out _)!.Select(tier => tier.Boss).Where(boss => boss is not (null or "morello"));
    }

    [Fact]
    public void Of_two_copies_it_is_always_the_same_one()
    {
        var both = Gh3Songs.Added.Append(new("a copy", "Song", "gh3_1.1")).ToList();
        Assert.Equal("a copy", GhSetlists.Gh3.Find(both, out _)![0].Songs[0]);
        Assert.Equal("a copy", GhSetlists.Gh3.Find(both.AsEnumerable().Reverse(), out _)![0].Songs[0]);
        Assert.Equal("gh3_1.1", GhSetlists.Gh3.Find(both.Select(song => song with { IsText = song.Id == "a copy" }), out _)![0].Songs[0]); // the one with a notes.mid
    }

    [Fact]
    public void The_career_has_eight_tiers_with_three_bosses_and_seven_encores()
    {
        var tiers = GhSetlists.Gh3.Find(Gh3Songs.Added.Reverse(), out var missing)!;

        Assert.Empty(missing);
        Assert.Equal(8, tiers.Count);
        Assert.Equal(new[] { "gh3_1.1", "gh3_1.2", "gh3_1.3", "gh3_1.4", "gh3_1enc" }, tiers[0].All);
        Assert.Equal(new[] { "gh3_5.1", "gh3_5.2", "gh3_5.3", "gh3_5.4", "slash", "gh3_5enc" }, tiers[4].All);
        Assert.Equal(new[] { null, "morello", null, null, "slash", null, null, "devil" }, tiers.Select(tier => tier.Boss));
        Assert.Equal(("devil", (string?)null), (tiers[7].Last, tiers[7].Encore));
        Assert.Equal(GhSetlists.Gh3.SongCount, tiers.Sum(tier => tier.All.Count()));
        Assert.DoesNotContain(tiers.SelectMany(tier => tier.All), id => id.EndsWith("coop")); // same place, but for two players
    }

    [Fact]
    public void It_says_what_is_missing()
    {
        Assert.Null(GhSetlists.Gh3.Find(Gh3Songs.Added.Where(song => song.Id is not ("gh3_2.3" or "slash" or "gh3_7enc")), out var missing));
        Assert.Equal(new[] { "Sunshine of Your Love", "Guitar Battle vs. Slash", "Cult of Personality" }, missing);
    }

    [Theory]
    [InlineData("Rock and Roll All Nite", "KISS", true)]
    [InlineData("rock & roll all nite (WaveGroup)", "Kiss (Steve Ouimette)", true)]
    [InlineData("Rock & Roll All Nite", "Somebody Else", false)]
    [InlineData("Rock & Roll", "KISS", false)]
    public void A_song_that_does_not_say_its_place_goes_by_its_title_and_artist(string title, string artist, bool isFound)
    {
        var songs = Gh3Songs.Added.Where(song => song.Place != "gh3_1enc").Append(AddedSong.Read("mine", title, $"name = {title}\r\nartist = {artist}\r\n"));
        Assert.Equal(isFound ? "mine" : null, GhSetlists.Gh3.Find(songs, out _)?[0].Encore);
    }

    [Theory]
    [InlineData(0, false)]
    [InlineData(10, false)]
    [InlineData(30, true)]
    public void A_player_only_hears_about_missing_songs_if_they_have_most_of_them(int songs, bool isMostlyThere)
    {
        Assert.Null(GhSetlists.Gh3.Find(Gh3Songs.Added.Take(songs), out var missing));
        Assert.Equal(isMostlyThere, GhSetlists.Gh3.IsMostlyThere(missing));
    }

    [Theory]
    [InlineData("gh3_5boss", true)]
    [InlineData("gh3_8enc", true)]
    [InlineData("gh3_dlc04", true)]
    [InlineData("gh3_5.2", false)]
    [InlineData("gh3_5enc", false)]
    public void A_boss_can_have_a_place_but_not_the_one_of_another_song(string place, bool isFound)
    {
        var songs = Gh3Songs.Added.Select(song => song.Id == "slash" ? song with { Place = place } : song);
        Assert.Equal(isFound, GhSetlists.Gh3.Find(songs, out _) is not null);
    }
}

public class OtherGhSetlistTests
{
    [Fact]
    public void Each_career_has_the_right_number_of_songs_and_a_story_for_each_tier()
    {
        Assert.Equal(new[] { 30, 48, 40, 42, 86, 84, 52, 49, 85, 93, 58, 45 }, GhCareer.All.SelectMany(career => career.Versions).Select(version => version.SongCount));
        Assert.All(GhCareer.All, career => Assert.All(career.Versions, version => Assert.Equal(version.Tiers.Count, career.With(version.Tiers.Select((tier, i) => version.IdsOf(tier.Titles, i)).ToList()).Stages.Count)));
        Assert.All(GhCareer.All.SelectMany(career => career.Tiers), tier => Assert.InRange(tier.Venue!.Value, 1, 7));
    }

    [Fact]
    public void No_two_songs_have_the_same_name_in_the_game()
    {
        var ids = GhCareer.All.SelectMany(career => career.Versions).SelectMany(version => version.Find(SongsOf(version), out _)!.Select(version.IdsOf)).SelectMany(tier => tier.All).ToList();
        Assert.Equal(30 + 48 + 42 + 86 + 52 + 85 + 93 + 58, ids.Distinct().Count()); // two versions of a game share theirs
        Assert.Contains("stagehero_gh1_6.5", ids);
        Assert.Contains("stagehero_gh2x_8enc", ids);
        Assert.Contains("stagehero_ghm_4.9", ids);
    }

    [Theory]
    [InlineData("I Love Rock & Roll", "Joan Jett & the Blackhearts (WaveGroup)", "I Love Rock 'n Roll")]
    [InlineData("I Love Rock 'N' Roll", "Joan Jett", "I Love Rock 'n Roll")]
    [InlineData("You've Got Another Thing Comin\u2019", "Judas Priest", "You Got Another Thing Comin'")]
    [InlineData("Ace Of Spades", "Motorhead (WaveGroup)", "Ace of Spades")]
    [InlineData("Godzilla", "Blue Oyster Cult", "Godzilla")]
    [InlineData("Fat Lip", "Sum41 (WaveGroup)", "Fat Lip")]
    [InlineData("THUNDER KISS 65", "White Zombie", "Thunder Kiss '65")]
    public void Titles_and_artists_may_be_written_in_another_way(string title, string artist, string known)
    {
        var songs = SongsOf(GhSetlists.Gh1).Where(song => song.Title != known).Append(new("mine", title, "", Artist: artist));
        Assert.Contains("mine", GhSetlists.Gh1.Find(songs, out var missing)?.SelectMany(tier => tier.All) ?? missing);
    }

    [Theory]
    [InlineData("Can't You Hear Me Knocking", "The Rolling Stones", "Can't You Hear Me Knockin'")]
    [InlineData("Miserlou", "Dick Dale", "Misirlou")]
    [InlineData("Killing in the Name Of", "Rage Against the Machine", "Killing in the Name")]
    [InlineData("Carry On My Wayward Son", "Kansas", "Carry On Wayward Son")]
    [InlineData("Tonight I'm Gonna Rock You Tonight", "Sp\u0131n\u0308al Tap", "Tonight I'm Gonna Rock You Tonight")]
    public void One_title_written_differently_does_not_cost_a_career(string title, string artist, string known)
    {
        var songs = SongsOf(GhSetlists.Gh2).Where(song => song.Title != known).Append(new("mine", title, "", Artist: artist));
        Assert.Contains("mine", GhSetlists.Gh2.Find(songs, out var missing)?.SelectMany(tier => tier.All) ?? missing);
    }

    [Fact]
    public void Every_career_is_still_there_after_a_restart()
    {
        var folder = Path.Combine(Path.GetTempPath(), "StageHero-" + Guid.NewGuid());
        try
        {
            foreach (var (career, version) in GhCareer.All.SelectMany(career => career.Versions.Select(version => (career, version))))
            {
                var campaign = career.With(version.Find(SongsOf(version), out _)!.Select(version.IdsOf).ToList());
                var songs = campaign.Songs!.SelectMany(tier => tier.All).Select(id => new Song(id, id, "", 60, 1, 1, 1, 1)).ToList();
                var played = new CareerBook(campaign, songs, campaign.FileIn(folder), error => throw new InvalidOperationException(error));
                played.SongEnded(songs[0], Level.Hard, new SongEnd(Failed: false, Practice: false, Bot: false, AsChosen: true, SpeedPercentage: 100, Stars: 4));

                var again = new CareerBook(campaign, songs, campaign.FileIn(folder), error => throw new InvalidOperationException(error));
                Assert.True(again.IsSaved);
                Assert.Equal(4, again[Level.Hard].Save().Stars[songs[0].Id]);
            }
        }
        finally { Directory.Delete(folder, recursive: true); }
    }

    /// <summary>The Xbox 360 has all 40 songs of the PlayStation 2, so nothing is lost if eight of them come or go.</summary>
    [Fact]
    public void Stars_stay_when_the_second_game_gets_longer_or_shorter()
    {
        var (longer, shorter) = (Ids(GhSetlists.Gh2), Ids(GhSetlists.Gh2OnPlayStation));
        Assert.Equal((48, 40), (longer.Count, shorter.Count));
        Assert.Subset(longer.ToHashSet(), shorter.ToHashSet());
        Assert.Equal("stagehero_gh2x_3.1", GhSetlists.Gh2OnPlayStation.IdsOf(GhSetlists.Gh2OnPlayStation.Find(SongsOf(GhSetlists.Gh2OnPlayStation), out _)![1], 1).Encore); // an encore there, a normal song here

        static IReadOnlyList<string> Ids(GhSetlist list) => list.Find(SongsOf(list), out _)!.Select(list.IdsOf).SelectMany(tier => tier.All).ToList();
    }

    [Fact]
    public void Each_version_of_the_second_game_knows_the_places_that_the_log_gives()
    {
        foreach (var version in GhCareer.All[1].Versions)
        {
            var place = version.PlaceOf("Girlfriend")!;
            Assert.Equal("gh2x_4.3", place);
            var songs = SongsOf(version).Where(song => song.Title != "Girlfriend").Append(new("mine", "Another title", place));
            Assert.Contains("mine", version.Find(songs, out _)!.SelectMany(tier => tier.All));
        }
    }

    [Fact]
    public void Of_a_song_that_was_sold_twice_it_takes_the_one_of_the_game_itself()
    {
        var songs = SongsOf(GhSetlists.Gh1).Append(new("a copy", "Infected", "", Artist: "Bad Religion", Game: "gh2dlc")).ToList();
        Assert.DoesNotContain("a copy", GhSetlists.Gh1.Find(songs, out _)!.SelectMany(tier => tier.All));
    }

    [Fact]
    public void The_second_game_goes_by_the_version_that_the_player_has()
    {
        var career = GhCareer.All[1];
        Assert.Equal(("gh2x", 0), (career.In(SongsOf(GhSetlists.Gh2)).Version.Code, career.In(SongsOf(GhSetlists.Gh2)).Missing.Count));

        var playStation = career.In(SongsOf(GhSetlists.Gh2OnPlayStation));
        Assert.Equal(("gh2", 8), (playStation.Version.Code, playStation.Tiers?.Count));

        var broken = career.In(SongsOf(GhSetlists.Gh2OnPlayStation).Skip(1).ToList());
        Assert.Null(broken.Tiers);
        Assert.Equal(new[] { "Shout at the Devil" }, broken.Missing);
    }

    /// <summary>There is nothing after it, so this one is not extra.</summary>
    [Fact]
    public void The_last_encore_of_the_second_game_ends_the_career()
    {
        var tiers = GhSetlists.Gh2.Find(SongsOf(GhSetlists.Gh2), out _)!;
        var career = new Career(GhCareer.All[1].With(tiers), tiers.SelectMany(tier => tier.All).Select(id => new Song(id, id, "", 60, 1, 1, 1, 1)).ToList(), Level.Hard);
        foreach (var slot in career.Slots.Where(slot => slot.Kind == SlotKind.Song).ToList()) career.Pass(slot.Song, 3);
        Assert.Equal(7, career.Stages.Count(career.IsCleared));
        Assert.Equal("Pass the encore to complete the career.", CareerWords.Goal(career, career.Slots.Last()));
        Assert.StartsWith("Career complete on Hard!", career.Pass(career.Slots.Last().Song, 3).Text);
        Assert.True(career.MomentAfter(career.Slots.Last().Song, passed: true).EndsCareer);
        Assert.False(career.MomentAfter(career.Slots.Last().Song, passed: true, wasCleared: true).EndsCareer);
    }

    /// <summary>Without an encore the songs of a tier open the next one themselves.</summary>
    [Fact]
    public void In_the_first_game_enough_songs_open_the_next_tier()
    {
        var tiers = GhSetlists.Gh1.Find(SongsOf(GhSetlists.Gh1), out _)!;
        var songs = tiers.SelectMany(tier => tier.All).Select(id => new Song(id, id, "", 60, 1, 1, 1, 1)).ToList();
        var career = new Career(GhCareer.All[0].With(tiers), songs, Level.Easy);
        var first = career.Stages[0];
        Assert.Equal("Pass any 3 of these 5 songs to open tier 2.", CareerWords.Goal(career, first.Slots[0]));
        Assert.Equal("Pass 3 songs to open tier 2.", CareerWords.NextStep(career, first));
        Assert.Equal("Pass 3 songs in tier 1 to open tier 2.", career.WhyLocked(career.Stages[1].Slots[0]));

        Pass(first.Slots[0]);
        Assert.Equal("2 more songs to open tier 2", career.MomentAfter(first.Slots[0].Song, true).Detail);
        Pass(first.Slots[1]);
        Assert.Equal("Passed! Tier 2 is open: Axe-Grinders", Pass(first.Slots[2]).Text);
        Assert.Equal(("You rock!", "Tier 2 is open: Axe-Grinders"), (career.MomentAfter(first.Slots[2].Song, true).Title, career.MomentAfter(first.Slots[2].Song, true).Detail));
        Assert.NotEqual("Tier 2 is open: Axe-Grinders", career.MomentAfter(Pass2(first.Slots[3]), true, wasCleared: true).Detail);

        foreach (var slot in career.Slots.ToList()) Pass(slot);
        Assert.Equal("Career complete on Easy", career.MomentAfter(career.Slots.Last().Song, true).Detail);
        Assert.Equal("Cleared", CareerWords.Status(career, career.Stages[5]));

        CareerNews Pass(Slot slot) => career.Pass(slot.Song, 4);
        Song Pass2(Slot slot)
        {
            Pass(slot);
            return slot.Song;
        }
    }

    private static IReadOnlyList<AddedSong> SongsOf(GhSetlist list) =>
        list.Tiers.SelectMany(tier => tier.Songs.Append(tier.Encore ?? default).Append((tier.Boss?[0]!, ""))).Where(song => song.Item1 is not null)
            .Select((song, i) => new AddedSong($"{list.Code} {i}", song.Item1, "", Artist: song.Item2, Game: list.Game)).ToList();
}

public sealed class Gh3CareerTests : IDisposable
{
    private readonly string _folder = Path.Combine(Path.GetTempPath(), $"StageHero-{Guid.NewGuid():N}");
    private readonly Career _career = Gh3Songs.Career(Level.Hard);

    public void Dispose()
    {
        if (Directory.Exists(_folder)) Directory.Delete(_folder, true);
    }

    [Theory]
    [InlineData(Level.Easy, 3)]
    [InlineData(Level.Medium, 3)]
    [InlineData(Level.Hard, 4)]
    [InlineData(Level.Expert, 4)]
    public void Easy_and_medium_leave_one_song_out(Level level, int songs) => Assert.Equal(songs, Gh3Songs.Career(level) is var career ? career.SongsNeeded(career.Stages[0]) : 0);

    [Fact]
    public void The_songs_stay_in_the_games_order_however_hard_they_are()
    {
        Assert.Equal(Gh3Songs.Tiers.SelectMany(tier => tier.All), _career.Slots.Select(slot => slot.Song.Id));
        Assert.Equal(new[] { SlotKind.Song, SlotKind.Song, SlotKind.Song, SlotKind.Song, SlotKind.Boss, SlotKind.Encore }, _career.Stages[1].Slots.Select(slot => slot.Kind));
    }

    [Fact]
    public void Four_songs_open_the_next_tier_and_the_encore_which_is_extra()
    {
        var encore = Slot("gh3_1enc");
        Assert.True(_career.IsHidden(encore));
        Assert.Equal("Pass 4 songs in this tier to open the encore.", _career.WhyLocked(encore));
        Assert.Equal("Pass 4 songs in tier 1 to open tier 2.", _career.WhyLocked(Slot("gh3_2.1")));

        Assert.Equal(new CareerNews("Passed! 3 more songs to open tier 2.", Slot("gh3_1.2")), Pass("gh3_1.1"));
        Pass("gh3_1.2");
        Pass("gh3_1.3");
        Assert.Equal(new CareerNews("Passed! Tier 2 is open, and the crowd wants an encore!", encore), Pass("gh3_1.4"));
        Assert.Null(_career.NextBoss(_career.Stages[0]));
        Assert.False(_career.IsHidden(encore));
        Assert.True(_career.IsOpen(_career.Stages[1]));

        Assert.Equal(new CareerNews("What an encore!", Slot("gh3_2.1")), Pass("gh3_1enc"));
        Assert.True(_career.IsCleared(_career.Stages[0]));
    }

    [Fact]
    public void A_boss_comes_before_the_encore()
    {
        PassTier(1);
        foreach (var i in Enumerable.Range(1, 3)) Pass($"gh3_2.{i}");
        Assert.Equal("Pass 1 more song in this tier to face Jon Protello.", _career.WhyLocked(Slot("morello")));
        Assert.Equal("Beat Jon Protello to open the encore.", _career.WhyLocked(Slot("gh3_2enc")));

        Assert.Equal(new CareerNews("Passed! Jon Protello is waiting for you.", Slot("morello")), Pass("gh3_2.4"));
        Assert.Equal("Beat Jon Protello to open the encore.", _career.WhyLocked(Slot("gh3_2enc")));
        Assert.Equal("Jon Protello", _career.NextBoss(_career.Stages[1]));

        Assert.Equal(new CareerNews("You beat Jon Protello! Tier 3 is open, and the crowd wants an encore!", Slot("gh3_2enc")), Pass("morello"));
        Assert.True(_career.IsCleared(_career.Stages[1]) && _career.IsOpen(_career.Stages[2]));
        Assert.Null(_career.NextBoss(_career.Stages[1]));

        Assert.Equal(new CareerNews("What an encore!", Slot("gh3_3.1")), Pass("gh3_2enc"));
    }

    [Fact]
    public void The_stage_says_what_each_song_led_to()
    {
        Assert.Equal(new EndMoment(false, "Song failed", "The crowd has tuned out"), Moment("gh3_1.1", passed: false));
        Assert.Equal(new EndMoment(true, "You rock!", "3 more songs to open tier 2"), Moment("gh3_1.1"));
        PassTier(1, encore: false);
        Assert.Equal(new EndMoment(true, "You rock!", "Tier 2 is open, and the crowd wants an encore!", MomentSize.Boss), Moment("gh3_1.4"));
        var encore = Slot("gh3_1enc").Song;
        Assert.Equal(new EndMoment(true, "What an encore!", encore.Title, MomentSize.Boss), _career.MomentAfter(encore, passed: true, wasCleared: true));

        PassTier(2, encore: false);
        Assert.Equal(new EndMoment(false, "Song failed", "Jon Protello wins this time"), Moment("morello", passed: false));
        Assert.Equal(new EndMoment(true, "Protello is unplugged!", "\"Please hold. My pride is restarting.\"", MomentSize.Boss), Moment("morello"));
    }

    [Theory]
    [InlineData(Level.Easy)]
    [InlineData(Level.Hard)]
    public void It_can_be_played_from_the_first_song_to_the_last_boss(Level level)
    {
        var career = Gh3Songs.Career(level);
        var news = new List<string>();
        while (career.Slots.FirstOrDefault(slot => career.WhyLocked(slot) is null && career.Stars(slot.Song) is null) is { } next)
        {
            news.Add(career.Pass(next.Song, 3).Text);
        }

        Assert.Equal(42, news.Count);
        Assert.All(career.Stages, stage => Assert.True(career.IsCleared(stage)));
        Assert.StartsWith($"Career complete on {level}!", news[^1]);
        Assert.Equal(MomentSize.Career, career.MomentAfter(career.Slots.Last().Song, passed: true).Size);
    }

    [Fact]
    public void The_bosses_are_guitar_battles_and_every_tier_has_a_venue()
    {
        PassTier(1);
        PassTier(2, encore: false);
        var file = File();
        file.Save(new() { [Level.Hard] = _career.Save() });
        var picker = new SongPicker(new CareerBook(Gh3Songs.Campaign, Gh3Songs.Songs, file, _ => { }), Enumerable.Range(1, 7).Select(i => new Venue((byte)i, $"V{i}")).ToList(), Level.Hard);

        picker.Select(picker.Career.Slots.First(slot => slot.Song.Id == "morello"));

        Assert.Equal(("morello", "V3", null), (picker.Choice!.Song.Id, picker.Choice.Venue.Name, picker.Choice.Boss));
        Assert.Equal("Jon Protello", picker.Choice.Rival!.Name);
        Assert.True(picker.IsStageVenue);
        Assert.Equal("morello", picker.SongToHear!.Id);
        Assert.Equal(new[] { null, "Jon Protello", null, null, "Count Chopula", null, null, "Hal Fyre" }, _career.Stages.Select(stage => stage.BossName));
        Assert.All(_career.Stages, stage => Assert.InRange(stage.Story.Venue!.Value, 1, 7));
    }

    [Fact]
    public void An_encore_is_heard_in_the_list_once_it_is_no_secret()
    {
        var (_, picker, _) = AfterLosing(0); // the first two tiers are done, but not Jon Protello
        SongPicker On(string id)
        {
            picker.Select(picker.Career.Slots.First(slot => slot.Song.Id == id));
            return picker;
        }

        Assert.Equal("gh3_1enc", On("gh3_1enc").SongToHear!.Id);
        Assert.Null(On("gh3_2enc").SongToHear);
        Assert.Null(On("gh3_3enc").SongToHear);
    }

    /// <summary>The player is at Jon Protello, and has lost this many battles.</summary>
    private (CareerBook Book, SongPicker Picker, Slot Boss) AfterLosing(int battles)
    {
        PassTier(1);
        PassTier(2, encore: false);
        File().Save(new() { [Level.Hard] = _career.Save() });
        var book = new CareerBook(Gh3Songs.Campaign, Gh3Songs.Songs, File(), _ => { });
        var picker = new SongPicker(book, new[] { new Venue(1, "V") }, Level.Hard);
        var boss = picker.Career.Slots.First(slot => slot.Song.Id == "morello");
        picker.Select(boss);
        for (var i = 0; i < battles; i++) book.BattleLost(boss.Song, Level.Hard);
        return (book, picker, boss);
    }

    [Fact]
    public void Only_the_tiers_with_a_boss_have_someone_to_play_as()
    {
        var bosses = new CareerBook(Gh3Songs.Campaign, Gh3Songs.Songs, File(), _ => { }).Bosses.ToList();
        Assert.Equal(new[] { "protello", "chopula", "fyre" }, bosses.Select(boss => boss.Id));
        Assert.All(bosses, boss => Assert.Equal("Guitar Hero III", boss.Career));
    }

    [Fact]
    public void After_four_lost_battles_the_boss_can_be_skipped()
    {
        var (book, picker, boss) = AfterLosing(3);
        picker.Press(MenuButton.Orange, MenuPhase.Press);
        Assert.False(picker.CanSkip);
        Assert.False(picker.TrySkip());

        book.BattleLost(boss.Song, Level.Hard);
        book.SongEnded(boss.Song, Level.Hard, new SongEnd(Failed: true, Practice: false, Bot: false, AsChosen: true, SpeedPercentage: 100, Stars: 0));
        Assert.Contains("hold orange and press green", book.TakeNews()!.Text);
        Assert.True(picker.CanSkip);
        picker.Press(MenuButton.Orange, MenuPhase.Release);
        Assert.False(picker.TrySkip()); // green alone plays the song
        picker.Press(MenuButton.Orange, MenuPhase.Press);
        Assert.True(picker.TrySkip());

        var (career, tier) = (picker.Career, picker.Career.Stages[1]);
        Assert.Equal(new CareerNews("Jon Protello is skipped. Tier 3 is open, and the crowd wants an encore!", career.Slots.First(slot => slot.Song.Id == "gh3_2enc"), Tone.Plain), book.TakeNews());
        Assert.True(career.IsSkipped(boss) && career.IsSkipped(tier));
        Assert.Equal(4, career.Passed(tier)); // it opens what comes next, but is not a pass
        Assert.Null(career.WhyLocked(tier.Slots[^1]));
        Assert.False(picker.CanSkip);
        Assert.True(new Career(Gh3Songs.Campaign, Gh3Songs.Songs, Level.Hard, File().Load(out _)[Level.Hard]).IsSkipped(tier)); // also after a restart
    }

    [Fact]
    public void A_skipped_boss_can_still_be_beaten()
    {
        var (book, picker, boss) = AfterLosing(4);
        picker.Press(MenuButton.Orange, MenuPhase.Press);
        picker.TrySkip();
        Assert.Equal("Jon Protello wins this time. Try again!", picker.Career.WhenFailed(boss.Song));

        Assert.Equal("You beat Jon Protello after all!", picker.Career.Pass(boss.Song, 4).Text);
        Assert.False(picker.Career.IsSkipped(boss));
        Assert.Equal(5, picker.Career.Passed(picker.Career.Stages[1]));
    }

    [Fact]
    public void A_boss_passed_without_any_stars_is_not_skipped()
    {
        // This can happen if their song had to be played without the battle.
        foreach (var slot in _career.Slots.SkipLast(1).ToList()) _career.Pass(slot.Song, 3);
        var lou = _career.Slots.Last();

        Assert.StartsWith("Career complete", _career.Pass(lou.Song, 0).Text);

        Assert.False(_career.IsSkipped(lou));
        Assert.Equal(_career.Stages[7].Slots.Count, _career.Passed(_career.Stages[7]));
    }

    [Fact]
    public void Only_a_boss_who_was_never_beaten_and_is_not_the_last_can_be_skipped()
    {
        var (book, picker, boss) = AfterLosing(4);
        Assert.False(book.CanSkip(boss, Level.Easy)); // those battles were on another difficulty
        picker.Career.Pass(boss.Song, 3);
        Assert.False(picker.CanSkip);

        var lou = picker.Career.Slots.Last();
        for (var i = 0; i < 9; i++) book.BattleLost(lou.Song, Level.Hard);
        Assert.False(book.CanSkip(lou, Level.Hard));

        var song = picker.Career.Slots.First();
        for (var i = 0; i < 9; i++) book.BattleLost(song.Song, Level.Hard);
        Assert.False(book.CanSkip(song, Level.Hard));
    }

    [Fact]
    public void Progress_is_kept_in_a_file_of_its_own()
    {
        PassTier(1);
        File().Save(new() { [Level.Hard] = _career.Save() });

        var saved = File().Load(out var problem)[Level.Hard];

        Assert.Null(problem);
        Assert.Equal(5, saved.Stars.Count);
        Assert.Equal(_career.Save().Stages.SelectMany(tier => tier.All), saved.Stages.SelectMany(tier => tier.All));
        var again = new Career(Gh3Songs.Campaign, Gh3Songs.Songs, Level.Hard, saved);
        Assert.Same(again.Stages[1], again.Current);
        Assert.Throws<InvalidDataException>(() => new CareerFile(Path.Combine(_folder, Gh3Songs.Campaign.FileName), 7).Load(out _)); // it is not a Last Signal career
        Assert.Empty(Campaign.TheLastSignal.FileIn(_folder).Load(out _)); // which is in another file
    }

    [Fact]
    public void The_menu_goes_round_with_a_strum_each_way_and_has_the_other_pages_last()
    {
        var menu = new CampaignMenu(2);
        Assert.Equal(new[] { 1, 2, 1, 1, 1, 0 }, new[] { Press(MenuButton.Down), Press(MenuButton.Down), Press(MenuButton.Up), Press(MenuButton.Yellow), Press(MenuButton.Down, MenuPhase.Repeat), Press(MenuButton.Left) });
        Assert.Equal((0, false, false), (menu.Campaign, menu.IsOnSetlists, menu.IsOnShop));
        Press(MenuButton.Up);
        Assert.Equal((null, true), (menu.Campaign, menu.IsOnOptions));
        Press(MenuButton.Up);
        Assert.Equal((null, true), (menu.Campaign, menu.IsOnAchievements));
        Press(MenuButton.Up);
        Assert.Equal((null, false, true), (menu.Campaign, menu.IsOnSetlists, menu.IsOnShop));
        Press(MenuButton.Up);
        Assert.Equal((null, true, false), (menu.Campaign, menu.IsOnSetlists, menu.IsOnShop));

        int Press(MenuButton button, MenuPhase phase = MenuPhase.Press)
        {
            menu.Press(button, phase);
            return menu.Selected;
        }
    }

    private CareerFile File() => Gh3Songs.Campaign.FileIn(_folder);

    private Slot Slot(string id) => _career.Slots.Single(slot => slot.Song.Id == id);

    private CareerNews Pass(string id) => _career.Pass(Slot(id).Song, 3);

    private EndMoment Moment(string id, bool passed = true)
    {
        if (passed) Pass(id);
        return _career.MomentAfter(Slot(id).Song, passed);
    }

    private void PassTier(int number, bool encore = true, bool boss = true)
    {
        foreach (var slot in _career.Stages[number - 1].Slots.Where(slot => slot.Kind == SlotKind.Song || slot.Kind == SlotKind.Boss && boss && encore || slot.Kind == SlotKind.Encore && encore).ToList()) Pass(slot.Song.Id);
    }
}

/// <summary>Made-up songs in the places of the real ones.</summary>
internal static class Gh3Songs
{
    public static readonly IReadOnlyList<AddedSong> Added = Enumerable.Range(1, 8)
        .SelectMany(tier => Enumerable.Range(1, 4).Select(number => $"gh3_{tier}.{number}").Append($"gh3_{tier}enc"))
        .Where(place => place != "gh3_8enc").Select(place => new AddedSong(place, $"Song {place}", place))
        .Append(new("one coop", "One (Co-op)", "gh3_8.4")).Append(new("bonus", "Bonus", "gh3_bonus"))
        .Append(new("morello", "Guitar Battle vs. Tom Morello", "", true)).Append(new("morello coop", "Tom Morello Guitar Battle (Co-op)", ""))
        .Append(new("slash", "Guitar Battle vs. Slash", "", true)).Append(new("devil", "The Devil Went Down to Georgia", "", true)).ToList();

    public static readonly IReadOnlyList<StageSongs> Tiers = GhSetlists.Gh3.Find(Added, out _)!;

    public static readonly Campaign Campaign = GhCareer.All[2].With(Tiers);

    /// <summary>The later in the career, the lower the rating, so that sorting them by it would show.</summary>
    public static readonly IReadOnlyList<Song> Songs = Tiers.SelectMany(tier => tier.All).Select((id, i) => new Song(id, $"Song {id}", "", 60, 50 - i, 50 - i, 50 - i, 50 - i)).ToList();

    public static Career Career(Level level) => new(Campaign, Songs, level);
}
