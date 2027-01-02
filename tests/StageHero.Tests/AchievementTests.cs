using StageHero.Achievements;
using StageHero.Careers;
using StageHero.Play;
using StageHero.Shop;
using StageHero.Songs;
using Xunit;

namespace StageHero.Tests;

public sealed class AchievementTests : IDisposable
{
    private readonly string _folder = Path.Combine(Path.GetTempPath(), $"StageHero tests {Guid.NewGuid()}");
    private readonly List<string> _errors = new();
    private readonly CareerBook _career;
    private ShopRecord _shop;

    public AchievementTests() => _career = Career();

    [Fact]
    public void Each_has_an_id_and_a_name_of_its_own_and_fits_on_its_line()
    {
        var all = Everything();
        Assert.Equal(28 + 5 + 27 + 24, all.Count);
        Assert.Equal(all.Count, all.Select(each => each.Id).Distinct().Count());
        Assert.Equal(all.Count, all.Select(each => (each.Group, each.Name)).Distinct().Count()); // two of the old games had some of the same names
        Assert.All(all, each => Assert.InRange(each.Name.Length, 3, 25));
        Assert.All(all, each => Assert.InRange(each.About.Length, 10, 78));
        Assert.All(all, each => Assert.True(each.Goal > 0));
        Assert.Equal(all.Select(each => each.Group).Distinct().Count(), all.Zip(all.Skip(1), (a, b) => a.Group != b.Group).Count(isNew => isNew) + 1); // those of a group are together
        Assert.Equal(Enum.GetValues<Feat>().OrderBy(feat => feat), all.Select(each => each.Feat).OfType<Feat>().OrderBy(feat => feat));
    }

    [Fact]
    public void Nobody_has_any_before_they_play()
    {
        var keeper = Open();
        Assert.Equal("0 of 28", keeper.Summary);
        Assert.Null(keeper.TakeWelcome());
        Assert.True(keeper.Enter());
        Assert.All(keeper.Page!.Lines, line => Assert.Equal((false, 0), (line.IsDone, line.Progress)));
    }

    /// <summary>Every one of them can be reached in The Last Signal alone, or nobody without other songs could have all.</summary>
    [Fact]
    public void Someone_who_does_everything_has_them_all()
    {
        foreach (var level in Enum.GetValues<Level>()) foreach (var slot in _career[level].Slots.ToList()) Pass(slot, 5, level);
        for (var i = 0; i < 15; i++) Pass(_career[Level.Hard].Requests.Current!.Slot, 5);
        _shop = new ShopRecord(10_000, ShopCatalogue.ForSale);
        var keeper = Open();
        foreach (var feat in Enum.GetValues<Feat>()) keeper.Happened(feat);
        Assert.Equal("28 of 28", keeper.Summary);
        keeper.Enter();
        Assert.Equal("That is all of them. Now what?", keeper.Page!.Hint);
        Assert.All(keeper.Page.Lines, line => Assert.Equal((true, ""), (line.IsDone, line.Count)));
    }

    [Fact]
    public void What_was_done_before_counts_and_is_said_once()
    {
        foreach (var slot in Slots.Take(16).ToList()) Pass(slot, 3);
        Assert.Equal("New: achievements! What you have done so far gives you 2 of 28.", Open().TakeWelcome()); // the first song, and 15
        Assert.Null(Open().TakeWelcome());
        Assert.True(Open().Toasts.IsEmpty);
        Assert.Equal("2 of 28", Open().Summary);
    }

    [Fact]
    public void Each_new_one_is_said_once_after_the_song()
    {
        var keeper = Open();
        keeper.SongEnded(Pass(Slots[0], 3), Array.Empty<Feat>());
        Assert.Equal(new[] { "Soundcheck" }, Said(keeper));
        keeper.SongEnded(Pass(Slots[1], 3), Array.Empty<Feat>());
        Assert.Empty(Said(keeper));
        keeper.SongEnded(Pass(Slots[2], 5), new[] { Feat.NoMiss });
        Assert.Equal(new[] { "Autograph, please", "Not one out of place" }, Said(keeper));
        keeper.SongEnded(Pass(Slots[3], 3), new[] { Feat.NoMiss, Feat.NoMissOnExpert });
        Assert.Equal(new[] { "Are you a robot?" }, Said(keeper));
        keeper.SongEnded(Pass(Boss, 5), new[] { Feat.FirstTry });
        Assert.Equal(3, Said(keeper).Count);
    }

    /// <summary>The stars and the tips are counted first.</summary>
    [Fact]
    public void It_waits_until_the_stage_has_said_the_rest()
    {
        var keeper = Open();
        var moment = Pass(Slots[0], 3) with { Stars = 3, Tips = 33 };
        keeper.SongEnded(moment, Array.Empty<Feat>());
        var waited = 0.0;
        while (!keeper.Toasts.Update(0.05, mayCome: true)) waited += 0.05;
        Assert.InRange(waited, EndSteps.AllThereAt(moment) - 0.1, EndSteps.AllThereAt(moment) + 0.1);
        Assert.Equal(new Toast("Achievement unlocked", "Soundcheck", "Pass a career song."), keeper.Toasts.Now);
    }

    [Fact]
    public void A_song_that_was_not_passed_brings_nothing()
    {
        var keeper = Open();
        keeper.SongEnded(null, new[] { Feat.NoMiss });
        keeper.SongEnded(new EndMoment(false, "Lost", "Try again"), new[] { Feat.NoMiss });
        Assert.True(keeper.Toasts.IsEmpty);
        Assert.Equal("0 of 28", keeper.Summary);
    }

    [Fact]
    public void Things_away_from_the_songs_are_said_too()
    {
        var keeper = Open();
        _shop = new ShopRecord(300, 1);
        keeper.Happened();
        Assert.Equal(new[] { "Retail therapy" }, Said(keeper));
        _shop = new ShopRecord(10_000, ShopCatalogue.ForSale);
        keeper.Happened(Feat.Setlist);
        Assert.Equal(3, Said(keeper).Count);
        Assert.Null(keeper.TakeWelcome());
    }

    [Fact]
    public void They_stay_when_a_career_is_begun_again()
    {
        Pass(Slots[0], 5);
        Open();
        var keeper = new AchievementKeeper(_folder, AchievementList.ForAll, () => Array.Empty<CareerBook>(), () => _shop, _errors.Add);
        keeper.Open();
        Assert.Equal("2 of 28", keeper.Summary);
        keeper.Enter();
        Assert.Equal((true, 1), (keeper.Page!.Line.IsDone, keeper.Page.Line.Progress));
    }

    /// <summary>One from a newer version, or for songs that the player does not have now.</summary>
    [Fact]
    public void What_this_version_does_not_know_stays_in_the_file()
    {
        Write("{\"Version\":1,\"Done\":[\"from.the.future\"]}");
        Pass(Slots[0], 3);
        var keeper = Open();
        Assert.Equal("1 of 28", keeper.Summary);
        Assert.Equal(new[] { "Soundcheck" }, Said(keeper)); // there was a file, so this is news
        Assert.Contains("from.the.future", File.ReadAllText(FilePath));
    }

    [Theory]
    [InlineData("{\"Version\":99}")]
    [InlineData("{\"Version\":1}")]
    [InlineData("not a file")]
    public void A_file_that_cannot_be_read_is_left_alone_and_the_page_says_so(string contents)
    {
        Write(contents);
        Pass(Slots[0], 3);
        var keeper = Open();
        Assert.Equal(contents, File.ReadAllText(FilePath));
        Assert.Single(_errors);
        keeper.Enter();
        Assert.Contains("could not be saved", keeper.Page!.Hint);
        Assert.Equal("1 of 28", keeper.Summary);
    }

    [Fact]
    public void An_error_turns_them_off_and_the_songs_go_on()
    {
        var keeper = new AchievementKeeper(_folder, AchievementList.ForAll, () => throw new InvalidOperationException("broken"), () => _shop, _errors.Add);
        keeper.Open();
        Assert.Single(_errors);
        Assert.Null(keeper.Summary);
        Assert.False(keeper.Enter());
        keeper.SongEnded(Pass(Slots[0], 3), Array.Empty<Feat>());
        Assert.True(keeper.Toasts.IsEmpty);
        Assert.Single(_errors);
    }

    [Fact]
    public void The_page_counts_what_is_on_its_way_and_goes_from_kind_to_kind()
    {
        foreach (var slot in Slots.Take(12).ToList()) Pass(slot, 3);
        _shop = new ShopRecord(2_345, 0);
        var keeper = Open();
        keeper.Enter();
        var page = keeper.Page!;
        Assert.Equal("12 of 15", page.Lines.Single(line => line.Achievement.Id == "songs.15").Count);
        Assert.Equal("36 of 100", page.Lines.Single(line => line.Achievement.Id == "stars.100").Count);
        Assert.Equal("$234,500 of $1,000,000", page.Lines.Single(line => line.Achievement.Id == "tips.million").Count);
        Assert.Equal("", page.Lines.Single(line => line.Achievement.Id == "nomiss").Count);

        Assert.True(page.Press(MenuButton.Up, MenuPhase.Press)); // round to the end
        Assert.Equal(27, page.Selected);
        Assert.False(page.Press(MenuButton.Down, MenuPhase.Repeat)); // a held strum bar stops there
        page.Press(MenuButton.Down, MenuPhase.Press);
        page.Press(MenuButton.Orange, MenuPhase.Press);
        page.Press(MenuButton.Down, MenuPhase.Press);
        Assert.Equal("Autograph, please", page.Line.Achievement.Name);
        page.Press(MenuButton.Orange, MenuPhase.Release);
        page.Press(MenuButton.Down, MenuPhase.Press);
        Assert.Equal("Out of ink", page.Line.Achievement.Name);
        keeper.Leave();
        Assert.Null(keeper.Page);
    }

    [Fact]
    public void The_first_and_the_fifth_meeting_with_a_boss_are_special_until_they_are_beaten()
    {
        Assert.Empty(FeatsAt(Boss)); // never on stage, for example because the introductions are off
        _career.BossMet(Boss.Song, Level.Hard);
        Assert.Equal(new[] { Feat.FirstTry }, FeatsAt(Boss));
        _career.BattleLost(Boss.Song, Level.Hard);
        Assert.Empty(FeatsAt(Boss)); // tried again from the stage
        for (var i = 0; i < 4; i++) _career.BossMet(Boss.Song, Level.Hard);
        Assert.Equal(new[] { Feat.OldRival }, FeatsAt(Boss));
        Pass(Boss, 3);
        Assert.Empty(FeatsAt(Boss));
        Assert.Empty(FeatsAt(Slots[0]));

        IReadOnlyList<Feat> FeatsAt(Slot slot) => Feats.Of(_career, slot.Song, Level.Hard, End(3));
    }

    [Fact]
    public void A_boss_is_the_same_one_on_every_difficulty()
    {
        var song = Boss.Song;
        _career.BossMet(song, Level.Medium);
        _career.BattleLost(song, Level.Medium);
        for (var i = 0; i < 2; i++) _career.BossMet(song, Level.Hard);
        Assert.Empty(Feats.Of(_career, song, Level.Hard, End(3))); // met before, and lost
        for (var i = 0; i < 2; i++) _career.BossMet(song, Level.Expert);
        Assert.Equal(new[] { Feat.OldRival }, Feats.Of(_career, song, Level.Hard, End(3)));
        _career.SongEnded(song, Level.Medium, End(3));
        Assert.Empty(Feats.Of(_career, song, Level.Hard, End(3))); // beaten already
    }

    [Theory]
    [InlineData(true, false, "Easy Expert")]
    [InlineData(false, true, "No Fail")]
    public void The_player_reads_which_cheat_kept_a_song_from_counting(bool hadHelp, bool hadNoFail, string expected)
    {
        _career.SongEnded(Slots[0].Song, Level.Hard, End(3) with { Failed = true, HadHelp = hadHelp, HadNoFail = hadNoFail });
        Assert.Contains(expected, _career.TakeNews()!.Text);
        _career.SongEnded(Slots[0].Song, Level.Hard, End(3) with { Failed = true });
        Assert.DoesNotContain("Options", _career.TakeNews()!.Text);
    }

    [Theory]
    [InlineData(Level.Hard, true, new[] { Feat.NoMiss })]
    [InlineData(Level.Expert, true, new[] { Feat.NoMiss, Feat.NoMissOnExpert })]
    [InlineData(Level.Expert, false, new Feat[0])]
    public void A_song_without_a_miss(Level level, bool isFlawless, Feat[] expected) =>
        Assert.Equal(expected, Feats.Of(_career, _career[level].Slots.First().Song, level, End(3) with { Numbers = new(9000, 90, 100, 0, isFlawless ? 0 : 1, 2, false) }));

    [Fact]
    public void Another_games_career_brings_its_own()
    {
        var book = new CareerBook(Gh3Songs.Campaign, Gh3Songs.Songs, Gh3Songs.Campaign.FileIn(_folder), _errors.Add);
        var keeper = new AchievementKeeper(_folder, AchievementList.ForAll.Concat(GhAchievements.Of("guitar-hero-3")).ToList(), () => new[] { _career, book }, () => _shop, _errors.Add);
        keeper.Open();
        Assert.Equal("0 of 52", keeper.Summary);
        foreach (var slot in book[Level.Easy].Slots.ToList()) book.SongEnded(slot.Song, Level.Easy, End(3));
        keeper.Enter();
        Assert.Equal(new[] { "gh3.tour.easy", "gh3.encores", "gh3.bosses" }, keeper.Page!.Lines.Where(line => line.IsDone && line.Achievement.Group == "Guitar Hero III").Select(line => line.Achievement.Id));
        Assert.False(keeper.Page.Lines.Single(line => line.Achievement.Id == "signal.any").IsDone);
    }

    public void Dispose()
    {
        if (Directory.Exists(_folder)) Directory.Delete(_folder, true);
    }

    private static IReadOnlyList<Achievement> Everything() => AchievementList.ForAll.Concat(GhCareer.All.SelectMany(career => GhAchievements.Of(Path.GetFileNameWithoutExtension(career.FileName)))).ToList();

    private string FilePath => Path.Combine(_folder, AchievementBook.FileName);

    private IReadOnlyList<Slot> Slots => _career[Level.Hard].Stages[0].Slots.Where(slot => slot.Kind == SlotKind.Song).Concat(_career[Level.Hard].Stages.Skip(1).SelectMany(stage => stage.Slots)).ToList();

    private Slot Boss => _career[Level.Hard].Stages[0].Slots.First(slot => slot.Kind == SlotKind.Boss);

    private AchievementKeeper Open()
    {
        var keeper = new AchievementKeeper(_folder, AchievementList.ForAll, () => new[] { _career }, () => _shop, _errors.Add);
        keeper.Open();
        return keeper;
    }

    /// <summary>The names of the new ones that are shown, until there is nothing more to say.</summary>
    private static IReadOnlyList<string> Said(AchievementKeeper keeper)
    {
        var names = new List<string>();
        for (var i = 0; i < 10_000 && !keeper.Toasts.IsEmpty; i++) if (keeper.Toasts.Update(0.05, mayCome: true)) names.Add(keeper.Toasts.Now!.Name);
        return names;
    }

    private void Write(string contents)
    {
        Directory.CreateDirectory(_folder);
        File.WriteAllText(FilePath, contents);
    }

    private CareerBook Career() => new(Campaign.TheLastSignal, TestSongs.Make(95), Campaign.TheLastSignal.FileIn(_folder), _errors.Add);

    private EndMoment Pass(Slot slot, int stars, Level level = Level.Hard) => _career.SongEnded(slot.Song, level, End(stars))!;

    private static SongEnd End(int stars) => new(Failed: false, Practice: false, Bot: false, AsChosen: true, SpeedPercentage: 100, Stars: stars);
}
