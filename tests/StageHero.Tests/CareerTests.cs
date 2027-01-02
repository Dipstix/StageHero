using StageHero.Careers;
using StageHero.Play;
using StageHero.Songs;
using Xunit;

namespace StageHero.Tests;

public class StageSongsTests
{
    [Fact]
    public void The_games_95_songs_make_seven_stages_of_twelve_with_a_boss_and_four_secrets()
    {
        var stages = StageSongs.Divide(TestSongs.Make(95), 7);

        Assert.Equal(7, stages.Count);
        Assert.All(stages, stage => Assert.Equal(12, stage.Songs.Count));
        Assert.Equal(new[] { 1, 0, 1, 0, 1, 0, 1 }, stages.Select(stage => stage.Secrets.Count));
        Assert.Equal(new[] { "s13", "s26", "s40", "s53", "s67", "s80", "s94" }, stages.Select(stage => stage.Boss));
        Assert.Equal("s12", stages[0].Secrets.Single());
        Assert.Equal("s14", stages[1].Songs[0]);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(5)]
    [InlineData(50)]
    [InlineData(300)]
    public void Every_song_is_in_one_stage_and_none_is_easier_than_the_stage_before(int count)
    {
        var stages = StageSongs.Divide(TestSongs.Make(count), 7);

        // Secret songs are harder than the numbered ones, and the boss is the hardest.
        var ids = stages.SelectMany(stage => stage.Songs.Concat(stage.Secrets).Concat(stage.Boss is { } boss ? new[] { boss } : Array.Empty<string>()));
        Assert.Equal(Enumerable.Range(0, count).Select(i => $"s{i}"), ids);
        Assert.All(stages, stage => Assert.True(stage.Songs.Count <= 12));
    }
}

public class CareerTests
{
    private readonly Career _career = new(Campaign.TheLastSignal, TestSongs.Make(95), Level.Hard);

    [Fact]
    public void Only_the_first_stages_numbered_songs_are_open_at_first()
    {
        Assert.Equal(new[] { true, false, false, false, false, false, false }, _career.Stages.Select(_career.IsOpen));
        Assert.Equal(Enumerable.Range(1, 12).Select(i => (1, SlotKind.Song, i)), Open(_career).Select(slot => (slot.Stage, slot.Kind, slot.Number)));
        Assert.Equal("Pass 9 songs in this stage to face Noise-Complaint Keith.", _career.WhyLocked(Boss(1)));
        Assert.Equal("Beat Noise-Complaint Keith to open stage 2.", _career.WhyLocked(Slots(2)[0]));
        Assert.Equal("Beat Kid Kickflip to open stage 3.", _career.WhyLocked(Boss(3)));
        Assert.Contains("every numbered song", _career.WhyLocked(Secret(1)));
    }

    [Fact]
    public void Nine_songs_open_the_boss()
    {
        for (var i = 0; i < 7; i++) Pass(Slots(1)[i]);
        Assert.Equal("Passed! 1 more song to face Noise-Complaint Keith.", Pass(Slots(1)[11]).Text);
        Assert.Equal("Passed! 1 more song to face Noise-Complaint Keith.", Pass(Slots(1)[11]).Text); // the same song again does not help
        Assert.Equal("Pass 1 more song in this stage to face Noise-Complaint Keith.", _career.WhyLocked(Boss(1)));

        var news = Pass(Slots(1)[7]);

        Assert.Equal(new CareerNews("Passed! Noise-Complaint Keith is waiting for you.", Boss(1)), news);
        Assert.Null(_career.WhyLocked(Boss(1)));
        Assert.False(_career.IsOpen(_career.Stages[1]));
        Assert.Equal(new CareerNews("Passed!", Slots(1)[9]), Pass(Slots(1)[8]));
    }

    [Fact]
    public void Beating_the_boss_opens_the_next_stage_and_only_that()
    {
        OpenBoss(1);
        Assert.Same(_career.Stages[0], _career.Current);

        var news = Pass(Boss(1));

        Assert.Equal(new CareerNews("You beat Noise-Complaint Keith! Stage 2 is open: Dropping In", Slots(2)[0]), news);
        Assert.True(_career.IsCleared(_career.Stages[0]));
        Assert.Same(_career.Stages[1], _career.Current);
        Assert.False(_career.IsOpen(_career.Stages[2]));
        Assert.Equal(new CareerNews("Passed!"), Pass(Boss(1))); // beating the boss again is not news
    }

    [Fact]
    public void All_twelve_songs_open_the_secret_one_even_after_the_boss()
    {
        OpenBoss(1);
        Pass(Boss(1));
        Pass(Slots(1)[9]);
        Pass(Slots(1)[10]);
        Assert.NotNull(_career.WhyLocked(Secret(1)));

        var news = Pass(Slots(1)[11]);

        Assert.Equal(new CareerNews("All 12 songs passed! The secret song is open: Song 12", Secret(1)), news);
        Assert.Null(_career.WhyLocked(Secret(1)));
    }

    [Fact]
    public void The_secret_song_does_not_lead_away_from_a_boss_that_is_still_waiting()
    {
        var news = Slots(1).Take(12).Select(Pass).ToList()[^1];

        Assert.Equal(new CareerNews("All 12 songs passed! The secret song is open: Song 12", Boss(1)), news);
        Assert.Equal((12, 0), (_career.Passed(_career.Stages[0]), _career.Passed(_career.Stages[1])));
    }

    [Fact]
    public void Failing_a_song_names_the_boss_and_does_not_deny_an_earlier_pass()
    {
        Assert.Equal("Not this time. Call it a sound check, and go again!", _career.WhenFailed(Slots(1)[0].Song));
        Assert.Equal("Noise-Complaint Keith wins this time. Try again!", _career.WhenFailed(Boss(1).Song));

        Pass(Slots(1)[0]);
        Assert.Equal("Forget that one. Your earlier pass still counts.", _career.WhenFailed(Slots(1)[0].Song));
    }

    [Fact]
    public void Beating_the_last_boss_completes_the_career()
    {
        for (var stage = 1; stage < 7; stage++)
        {
            OpenBoss(stage);
            Assert.StartsWith("You beat", Pass(Boss(stage)).Text);
        }

        OpenBoss(7);
        Assert.Equal(new CareerNews("Career complete on Hard! Ready for Expert?"), Pass(Boss(7)));
        Assert.All(_career.Stages, stage => Assert.True(_career.IsCleared(stage)));
    }

    [Fact]
    public void The_most_stars_are_kept()
    {
        var song = Slots(1)[0].Song;
        Assert.Null(_career.Stars(song));

        _career.Pass(song, 0);
        Assert.Equal(0, _career.Stars(song)); // passed, only not very well
        _career.Pass(song, 4);
        _career.Pass(song, 3);
        Assert.Equal(4, _career.Stars(song));
    }

    [Fact]
    public void A_game_update_adds_songs_as_secrets_and_leaves_the_rest_alone()
    {
        OpenBoss(1);
        var changed = TestSongs.Make(95).Select(song => song with { Hard = 95 - song.Hard }) // every rating turned round
            .Append(new Song("new", "New", "", 60, 1, 1, 90, 1)).ToList();

        var after = new Career(Campaign.TheLastSignal, changed, Level.Hard, _career.Save());

        Assert.Equal(_career.Stages.SelectMany(stage => stage.Slots).Select(slot => slot.Song.Id), after.Stages.SelectMany(stage => stage.Slots).Select(slot => slot.Song.Id).Where(id => id != "new"));
        Assert.Null(after.WhyLocked(after.Stages[0].Slots.Single(slot => slot.Kind == SlotKind.Boss)));
        Assert.Equal((1, SlotKind.Secret), after.Stages.SelectMany(stage => stage.Slots).Where(slot => slot.Song.Id == "new").Select(slot => (slot.Stage, slot.Kind)).Single());
        Assert.Contains("new", after.Save().Stages[0].Secrets);
    }

    [Theory]
    [InlineData(-1, 1)]
    [InlineData(30, 3)]
    [InlineData(500, 7)]
    public void A_new_song_joins_the_first_stage_that_is_hard_enough(float rating, int stage)
    {
        var songs = TestSongs.Make(95).Append(new Song("new", "New", "", 60, 1, 1, rating, 1)).ToList();

        var career = new Career(Campaign.TheLastSignal, songs, Level.Hard, _career.Save());

        Assert.Equal(stage, career.Stages.SelectMany(each => each.Slots).Single(slot => slot.Song.Id == "new").Stage);
    }

    [Fact]
    public void Songs_the_game_no_longer_has_do_not_block_the_career_and_can_come_back()
    {
        // Eight numbered songs and the secret one are left in stage 1, without its boss.
        var left = TestSongs.Make(95).Where(song => song.Id is not ("s0" or "s1" or "s2" or "s3" or "s13")).ToList();
        var career = new Career(Campaign.TheLastSignal, left, Level.Hard, _career.Save());
        Assert.Equal(8, career.SongsToGo(career.Stages[0]));

        var news = career.Stages[0].Slots.Where(slot => slot.Kind == SlotKind.Song).Select(slot => career.Pass(slot.Song, 3)).Last();

        Assert.True(career.IsOpen(career.Stages[1]));
        Assert.Equal(2, news.Next!.Stage);

        var restored = new Career(Campaign.TheLastSignal, TestSongs.Make(95), Level.Hard, career.Save());
        Assert.Equal(12, restored.Stages[0].Slots.Count(slot => slot.Kind == SlotKind.Song));
    }

    [Fact]
    public void Passed_songs_that_the_game_removes_still_count_and_keep_their_stars()
    {
        OpenBoss(1);
        Pass(Boss(1));
        Pass(Slots(2)[0]);
        var bossId = Boss(1).Song.Id;
        var left = TestSongs.Make(95).Where(song => song.Id != bossId && song.Id is not ("s0" or "s1")).ToList();

        var career = new Career(Campaign.TheLastSignal, left, Level.Hard, _career.Save());

        Assert.Equal(0, career.SongsToGo(career.Stages[0]));
        Assert.True(career.IsCleared(career.Stages[0]));
        Assert.True(career.IsOpen(career.Stages[1]));
        Assert.False(career.IsOpen(career.Stages[2]));
        Assert.Equal(_career.Save().Stars.OrderBy(pair => pair.Key), career.Save().Stars.OrderBy(pair => pair.Key));
    }

    [Fact]
    public void A_song_that_was_passed_never_locks_again()
    {
        // Only the boss and the secret song were passed, which takes songs that went missing and came back.
        var saved = _career.Save() with { Stars = new() { [Boss(1).Song.Id] = 3, [Secret(1).Song.Id] = 3 } };

        var career = new Career(Campaign.TheLastSignal, TestSongs.Make(95), Level.Hard, saved);

        Assert.All(career.Stages[0].Slots, slot => Assert.Null(career.WhyLocked(slot)));
    }

    [Fact]
    public void A_stage_with_passed_songs_stays_open_when_the_boss_before_it_comes_back()
    {
        // The game drops the first boss song, so nine songs open stage 2. Later the song is there again.
        var without = new Career(Campaign.TheLastSignal, TestSongs.Make(95).Where(song => song.Id != Boss(1).Song.Id).ToList(), Level.Hard, _career.Save());
        foreach (var slot in without.Stages[0].Slots.Take(9)) without.Pass(slot.Song, 3);
        without.Pass(without.Stages[1].Slots[0].Song, 3);

        var career = new Career(Campaign.TheLastSignal, TestSongs.Make(95), Level.Hard, without.Save());

        Assert.False(career.IsCleared(career.Stages[0]));
        Assert.Equal(new[] { true, true, false }, career.Stages.Take(3).Select(career.IsOpen));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(3)]
    [InlineData(20)]
    public void Very_few_songs_still_make_a_career_that_can_be_completed(int count)
    {
        var career = new Career(Campaign.TheLastSignal, TestSongs.Make(count), Level.Hard);

        while (Open(career).FirstOrDefault(slot => career.Stars(slot.Song) is null) is { } next)
        {
            Assert.DoesNotContain(career.Stages.SkipWhile(career.IsCleared).Skip(1), career.IsOpen); // also behind a stage without songs
            career.Pass(next.Song, 1);
        }

        Assert.All(career.Stages, stage => Assert.True(career.IsCleared(stage)));
        Assert.All(career.Stages.SelectMany(stage => stage.Slots), slot => Assert.NotNull(career.Stars(slot.Song)));
    }

    private IReadOnlyList<Slot> Slots(int stage) => _career.Stages[stage - 1].Slots;

    private Slot Boss(int stage) => Slots(stage).Single(slot => slot.Kind == SlotKind.Boss);

    private Slot Secret(int stage) => Slots(stage).Single(slot => slot.Kind == SlotKind.Secret);

    private CareerNews Pass(Slot slot) => _career.Pass(slot.Song, 3);

    private void OpenBoss(int stage)
    {
        foreach (var slot in Slots(stage).Take(9)) Pass(slot);
    }

    private static IEnumerable<Slot> Open(Career career) => career.Stages.SelectMany(stage => stage.Slots).Where(slot => career.WhyLocked(slot) is null);
}

public sealed class CareerBookTests : IDisposable
{
    private readonly string _folder = Path.Combine(Path.GetTempPath(), $"StageHero-{Guid.NewGuid():N}");
    private readonly List<string> _errors = new();

    private string File => Path.Combine(_folder, "career.json");

    public void Dispose()
    {
        if (Directory.Exists(_folder)) Directory.Delete(_folder, true);
    }

    [Fact]
    public void Progress_is_kept_for_each_difficulty_on_its_own()
    {
        var book = Open();
        Play(book, Level.Hard, "s0", 4);
        Play(book, Level.Expert, "s1", 2);
        Play(book, Level.Hard, "s2", 5);

        var again = Open();

        Assert.Equal(new int?[] { 4, null, 5 }, Stars(again, Level.Hard));
        Assert.Equal(new int?[] { null, 2, null }, Stars(again, Level.Expert));
        Assert.Equal(new int?[] { null, null, null }, Stars(again, Level.Easy));
        Assert.Null(again.TakeNews());
        Assert.Empty(_errors);
        Assert.Equal(new[] { "career.json", "career.json.bak" }, Directory.GetFiles(_folder).Select(Path.GetFileName).OrderBy(name => name));
    }

    [Fact]
    public void The_file_has_nothing_that_an_older_version_does_not_know()
    {
        Play(Open(), Level.Hard, "s0", 4);
        var stage = System.Text.Json.JsonDocument.Parse(System.IO.File.ReadAllText(File)).RootElement.GetProperty("Standard").GetProperty("Hard").GetProperty("Stages")[0];
        Assert.Equal(new[] { "Songs", "Boss", "Secrets" }, stage.EnumerateObject().Select(property => property.Name));
    }

    [Fact]
    public void Nothing_is_written_before_a_song_is_passed()
    {
        var book = Open();
        _ = book[Level.Hard].Stages;
        book.SongEnded(Song("s0"), Level.Hard, Passed with { Failed = true });

        Assert.False(Directory.Exists(_folder));
        Assert.Contains("Not this time", book.TakeNews()!.Text);
        Assert.Null(book.TakeNews()); // only once
        Assert.Null(Stars(book, Level.Hard)[0]);
    }

    [Theory]
    [InlineData("")]
    [InlineData("not a career")]
    [InlineData("null")]
    [InlineData("{}")]
    [InlineData("{\"Version\":2,\"Standard\":{}}")]
    [InlineData("{\"Version\":1}")]
    [InlineData("{\"Version\":1,\"Standard\":{\"Hard\":null}}")]
    [InlineData("{\"Version\":1,\"Standard\":{\"Hard\":{\"Stages\":[],\"Stars\":{}}}}")]
    [InlineData("{\"Version\":1,\"Standard\":{\"Hard\":{\"Stages\":[{},{},{},{},{},{},{}],\"Stars\":{}}}}")]
    [InlineData("{\"Version\":1,\"Standard\":{\"Hard\":" + SevenStages + "\"Songs\":[null],\"Boss\":\"s1\",\"Secrets\":[]}],\"Stars\":{}}}}")]
    [InlineData("{\"Version\":1,\"Standard\":{\"Hard\":" + SevenStages + "\"Songs\":[\"s0\"],\"Secrets\":[]}],\"Stars\":{}}}}")] // no boss
    [InlineData("{\"Version\":1,\"Standard\":{\"Hard\":" + SevenStages + "\"Songs\":[\"s0\"],\"Boss\":\"s1\",\"Secrets\":[null]}],\"Stars\":{}}}}")]
    public void A_file_that_cannot_be_read_is_left_alone_and_the_player_is_told(string contents)
    {
        Directory.CreateDirectory(_folder);
        System.IO.File.WriteAllText(File, contents);

        var book = Open();
        Assert.Contains("could not be read", book.TakeNews()!.Text);
        Play(book, Level.Hard, "s0", 4);

        Assert.Contains("not being saved", book.TakeNews()!.Text);
        Assert.False(book.IsSaved);
        Assert.Equal(4, Stars(book, Level.Hard)[0]); // it still counts until the game is closed
        Assert.Equal(contents, System.IO.File.ReadAllText(File));
        Assert.Single(_errors);
    }

    [Fact]
    public void A_failed_save_is_reported_and_the_next_one_catches_up()
    {
        var book = Open();
        System.IO.File.WriteAllText(_folder, ""); // a file where the folder should be
        Play(book, Level.Hard, "s0", 4);
        Assert.Contains("not being saved", book.TakeNews()!.Text);
        Assert.Single(_errors);

        System.IO.File.Delete(_folder);
        Play(book, Level.Hard, "s1", 3);

        Assert.DoesNotContain("not being saved", book.TakeNews()!.Text);
        Assert.True(book.IsSaved);
        Assert.Equal(new int?[] { 4, 3, null }, Stars(Open(), Level.Hard));
    }

    /// <summary>A real player's file looks like this. If this test fails, their progress would be lost: see CareerFile.</summary>
    [Fact]
    public void A_file_of_version_1_can_still_be_read()
    {
        Write(File, "{\"Version\":1,\"Standard\":{\"Hard\":{\"Stages\":["
            + "{\"Songs\":[\"s0\",\"s1\"],\"Boss\":\"s2\",\"Secrets\":[\"s3\"]},{\"Songs\":[\"s4\"],\"Boss\":\"s5\",\"Secrets\":[]},"
            + "{\"Songs\":[],\"Boss\":null,\"Secrets\":[]},{\"Songs\":[],\"Boss\":null,\"Secrets\":[]},{\"Songs\":[],\"Boss\":null,\"Secrets\":[]},"
            + "{\"Songs\":[],\"Boss\":null,\"Secrets\":[]},{\"Songs\":[\"s6\"],\"Boss\":\"s7\",\"Secrets\":[]}],\"Stars\":{\"s0\":4,\"s1\":0,\"s2\":5}}}}");

        var career = new CareerBook(Campaign.TheLastSignal, TestSongs.Make(8), new CareerFile(File, 7), _errors.Add)[Level.Hard];

        Assert.Empty(_errors);
        Assert.Equal(
            new[] { "1 Song s0 4", "1 Song s1 0", "1 Boss s2 5", "1 Secret s3 ", "2 Song s4 ", "2 Boss s5 ", "7 Song s6 ", "7 Boss s7 " },
            career.Slots.Select(slot => $"{slot.Stage} {slot.Kind} {slot.Song.Id} {career.Stars(slot.Song)}"));
        Assert.Equal(new[] { true, true, false }, career.Stages.Take(3).Select(career.IsOpen));
    }

    [Fact]
    public void What_is_written_is_version_1()
    {
        var book = Open();
        Play(book, Level.Hard, "s0", 4);

        using var saved = System.Text.Json.JsonDocument.Parse(System.IO.File.ReadAllText(File));
        Assert.Equal(1, saved.RootElement.GetProperty("Version").GetInt32());
        var hard = saved.RootElement.GetProperty("Standard").GetProperty("Hard");
        Assert.Equal(4, hard.GetProperty("Stars").GetProperty("s0").GetInt32());
        var stage = hard.GetProperty("Stages")[0];
        Assert.Equal(("s0", "s13", "s12"), (stage.GetProperty("Songs")[0].GetString(), stage.GetProperty("Boss").GetString(), stage.GetProperty("Secrets")[0].GetString()));
    }

    [Theory]
    [InlineData(null)] // gone
    [InlineData("")]
    [InlineData("{\"Version\":1,\"Standard\":{\"Hard\":{\"Sta")] // half a file
    public void The_backup_is_used_when_the_career_is_lost_or_damaged(string? contents)
    {
        var book = Open();
        Play(book, Level.Hard, "s0", 4);
        Play(book, Level.Hard, "s1", 3);
        if (contents is null) System.IO.File.Delete(File);
        else Write(File, contents);

        var again = Open();
        Assert.Contains("its backup is used", again.TakeNews()!.Text);
        Assert.Contains(File, Assert.Single(_errors));
        Assert.Equal(new int?[] { 4, null, null }, Stars(again, Level.Hard)); // the last pass is not in the backup
        Assert.Null(Open().TakeNews()); // the player hears it once
        Assert.True(System.IO.File.Exists(File + ".bak"));

        Play(again, Level.Hard, "s2", 5);
        Assert.DoesNotContain("not being saved", again.TakeNews()!.Text);
        Assert.Equal(new int?[] { 4, null, 5 }, Stars(Open(), Level.Hard));
        Assert.Single(_errors);
        if (contents is not null) Assert.Equal(contents, System.IO.File.ReadAllText(File + ".damaged"));

        System.IO.File.Delete(File); // the damaged file must not have replaced the backup
        Assert.Equal(4, Stars(Open(), Level.Hard)[0]);
    }

    [Theory]
    [InlineData("{\"Version\":2,\"Something\":{}}")]
    [InlineData("{\"Version\":2,\"Standard\":[1]}")]
    public void A_career_from_a_newer_version_is_not_replaced_by_its_backup(string newer)
    {
        var book = Open();
        Play(book, Level.Hard, "s0", 4);
        Play(book, Level.Hard, "s1", 3);
        Write(File, newer);

        var again = Open();
        Play(again, Level.Hard, "s2", 5);

        Assert.Contains("not being saved", again.TakeNews()!.Text);
        Assert.Contains("newer version", Assert.Single(_errors));
        Assert.Equal(newer, System.IO.File.ReadAllText(File));
    }

    [Theory]
    [InlineData("damaged", "damaged too")]
    [InlineData(null, "damaged too")]
    [InlineData("damaged", "{\"Version\":2}")]
    public void Without_a_usable_backup_nothing_is_touched_and_the_log_names_both_files(string? contents, string backup)
    {
        if (contents is not null) Write(File, contents);
        Write(File + ".bak", backup);

        var book = Open();
        Play(book, Level.Hard, "s0", 4);

        Assert.Contains("not being saved", book.TakeNews()!.Text);
        Assert.Contains($"'{File}'", Assert.Single(_errors));
        Assert.Contains($"'{File}.bak'", _errors[0]);
        Assert.Equal(contents, System.IO.File.Exists(File) ? System.IO.File.ReadAllText(File) : null);
        Assert.Equal(backup, System.IO.File.ReadAllText(File + ".bak"));
        Assert.False(System.IO.File.Exists(File + ".damaged"));
    }

    [Theory]
    [InlineData(150)]
    [InlineData(null)] // all the time
    public void A_good_career_that_another_program_is_using_is_not_taken_for_a_damaged_one(int? milliseconds)
    {
        var first = Open();
        Play(first, Level.Hard, "s0", 4);
        Play(first, Level.Hard, "s1", 3);

        CareerBook book;
        using (var inUse = new FileStream(File, FileMode.Open, FileAccess.Read, FileShare.Delete)) // others may move it but not read it
        {
            if (milliseconds is { } wait) LetGoAfter(wait, inUse);
            book = Open();
        }

        Assert.Equal(milliseconds is not null, book.IsSaved);
        Assert.Equal(milliseconds is null ? 1 : 0, _errors.Count);
        Assert.False(System.IO.File.Exists(File + ".damaged"));
        Assert.Equal(new int?[] { 4, 3, null }, Stars(Open(), Level.Hard));
    }

    /// <summary>On a thread of its own, because the simulations of the other tests can keep the shared ones busy for a long time.</summary>
    private static void LetGoAfter(int milliseconds, FileStream file) => new Thread(() =>
    {
        Thread.Sleep(milliseconds);
        file.Dispose();
    }) { IsBackground = true }.Start();

    [Fact]
    public void A_save_waits_for_another_program_that_is_using_the_career()
    {
        var book = Open();
        Play(book, Level.Hard, "s0", 4);

        var inUse = new FileStream(File, FileMode.Open, FileAccess.Read, FileShare.None);
        LetGoAfter(150, inUse);
        Play(book, Level.Hard, "s1", 3);

        Assert.True(book.IsSaved);
        Assert.Equal(new int?[] { 4, 3, null }, Stars(Open(), Level.Hard));
    }

    [Fact]
    public void The_backup_is_used_even_if_it_cannot_be_put_in_place()
    {
        var first = Open();
        Play(first, Level.Hard, "s0", 4);
        Play(first, Level.Hard, "s1", 3);
        System.IO.File.Delete(File);
        Directory.CreateDirectory(File + ".tmp"); // where the new file would be written

        var book = Open();
        Assert.Contains("its backup is used", book.TakeNews()!.Text);
        Assert.Equal(4, Stars(book, Level.Hard)[0]);

        Directory.Delete(File + ".tmp");
        Play(book, Level.Hard, "s2", 5);
        Assert.Equal(new int?[] { 4, null, 5 }, Stars(Open(), Level.Hard));
        Assert.True(System.IO.File.Exists(File + ".bak"));
    }

    [Fact]
    public void A_read_only_backup_does_not_get_in_the_way()
    {
        var first = Open();
        Play(first, Level.Hard, "s0", 4);
        Play(first, Level.Hard, "s1", 3);
        System.IO.File.SetAttributes(File + ".bak", FileAttributes.ReadOnly);
        Play(first, Level.Hard, "s2", 5);
        Assert.True(first.IsSaved);

        System.IO.File.SetAttributes(File + ".bak", FileAttributes.ReadOnly);
        System.IO.File.Delete(File);
        var book = Open();
        Play(book, Level.Hard, "s2", 5);
        Assert.True(book.IsSaved);
    }

    [Fact]
    public void Saving_works_again_once_a_read_only_career_no_longer_is()
    {
        var book = Open();
        Play(book, Level.Hard, "s0", 4);
        System.IO.File.SetAttributes(File, FileAttributes.ReadOnly);
        Play(book, Level.Hard, "s1", 3);
        Assert.False(book.IsSaved);

        System.IO.File.SetAttributes(File, FileAttributes.Normal);
        Play(book, Level.Hard, "s2", 5);

        Assert.True(book.IsSaved);
        Assert.Equal(new int?[] { 4, 3, 5 }, Stars(Open(), Level.Hard));
    }

    [Fact]
    public void A_save_that_was_cut_short_leaves_the_career_as_it_was()
    {
        var book = Open();
        Play(book, Level.Hard, "s0", 4);
        var before = System.IO.File.ReadAllText(File);

        using (new FileStream(File + ".tmp", FileMode.Create, FileAccess.Write, FileShare.None)) Play(book, Level.Hard, "s1", 3); // it cannot be finished
        Assert.Contains("not being saved", book.TakeNews()!.Text);
        Assert.Equal(before, System.IO.File.ReadAllText(File));

        Write(File + ".tmp", "{\"Version\":1,\"Stan"); // left over
        Assert.Equal(4, Stars(Open(), Level.Hard)[0]);
        Play(book, Level.Hard, "s2", 5);
        Assert.Equal(new int?[] { 4, 3, 5 }, Stars(Open(), Level.Hard));
        Assert.False(System.IO.File.Exists(File + ".tmp"));
    }

    [Fact]
    public void The_player_hears_that_a_result_could_not_be_read()
    {
        var book = Open();
        book.SongEnded(Song("s0"), Level.Hard, null);

        Assert.Contains("could not read how that song went", book.TakeNews()!.Text);
        Assert.Null(Stars(book, Level.Hard)[0]);
    }

    [Fact]
    public void A_failed_practice_is_not_called_a_loss()
    {
        var book = Open();
        book.SongEnded(Song("s13"), Level.Hard, Passed with { Failed = true, Practice = true });
        Assert.Contains("Practice", book.TakeNews()!.Text);

        book.SongEnded(Song("s13"), Level.Hard, Passed with { Failed = true });
        Assert.Contains("Keith wins", book.TakeNews()!.Text);
    }

    private const string SevenStages = "{\"Stages\":[" + Empty + Empty + Empty + Empty + Empty + Empty + "{";
    private const string Empty = "{\"Songs\":[],\"Secrets\":[]},";

    private static readonly SongEnd Passed = new(Failed: false, Practice: false, Bot: false, AsChosen: true, SpeedPercentage: 100, Stars: 3);

    [Fact]
    public void What_a_pass_opened_is_still_told_when_the_song_is_restarted_from_the_stage()
    {
        var book = Open();
        foreach (var i in Enumerable.Range(0, 9)) Play(book, Level.Hard, $"s{i}", 3);
        Assert.Contains("is waiting for you", book.TakeNews()!.Text);

        Play(book, Level.Hard, "s13", 2);
        Play(book, Level.Hard, "s13", 4);
        book.SongEnded(Song("s13"), Level.Hard, Passed with { Failed = true });

        var news = book.TakeNews()!;
        Assert.Contains("Stage 2 is open", news.Text);
        Assert.Equal(2, news.Next!.Stage);
        Assert.Equal(4, book[Level.Hard].Stars(Song("s13")));

        book.SongEnded(Song("s13"), Level.Hard, Passed with { Failed = true });
        Assert.DoesNotContain("Stage 2 is open", book.TakeNews()!.Text); // that was another time
    }

    [Fact]
    public void A_boss_can_be_picked_once_they_are_beaten_on_any_difficulty()
    {
        var book = Open();
        Assert.Equal(new[] { "keith", "kickflip", "lorraine", "foreman", "choirmaster", "goldie", "headliner" }, book.Bosses.Select(boss => boss.Id));
        Assert.DoesNotContain(book.Bosses, boss => boss.IsBeaten);

        foreach (var i in Enumerable.Range(0, 9)) Play(book, Level.Hard, $"s{i}", 3);
        Assert.Null(book.TakeNews()!.NewBoss);
        Play(book, Level.Hard, "s13", 3);
        Play(book, Level.Hard, "s13", 5); // again from the stage
        Assert.Equal("Noise-Complaint Keith", book.TakeNews()!.NewBoss);
        Assert.Equal("keith", book.Bosses.Single(boss => boss.IsBeaten).Id);
        Assert.Equal("keith", Open().Bosses.Single(boss => boss.IsBeaten).Id); // also after a restart

        Play(book, Level.Hard, "s13", 5);
        Assert.Null(book.TakeNews()!.NewBoss);
        var easy = book[Level.Easy].Stages[0].Slots.Single(slot => slot.Kind == SlotKind.Boss).Song.Id;
        Play(book, Level.Easy, easy, 5);
        Assert.Null(book.TakeNews()!.NewBoss); // they know that already
    }

    [Fact]
    public void The_player_can_be_the_same_bosses_if_those_keep_their_notes()
    {
        CareerBook Keeping() => new(new BossRules(KeepsNotes: true, new HashSet<Attack>()).For(Campaign.TheLastSignal), TestSongs.Make(95), new CareerFile(File, 7), _errors.Add);
        Assert.Equal(Open().Bosses, Keeping().Bosses);

        Play(Keeping(), Level.Hard, "s13", 3);
        Assert.Equal("keith", Open().Bosses.Single(boss => boss.IsBeaten).Id); // the setting was changed in between
        Assert.Equal(Open().Bosses, Keeping().Bosses);
    }

    [Fact]
    public void After_a_scene_the_news_still_says_who_the_player_can_be()
    {
        var book = Open();
        book.SceneTold(Level.Hard);
        Assert.DoesNotContain(book.Bosses, boss => boss.IsBeaten); // a scene alone is saved too

        foreach (var i in Enumerable.Range(0, 9)) Play(book, Level.Hard, $"s{i}", 3);
        Play(book, Level.Hard, "s13", 3);
        Assert.NotNull(book.DueScene(Level.Hard));
        book.SceneTold(Level.Hard);
        Assert.Equal("Noise-Complaint Keith", book.TakeNews()!.NewBoss);
    }

    [Fact]
    public void A_beaten_boss_tells_what_became_of_them()
    {
        var book = Open();
        Assert.Equal("Every world it outplayed has gone silent.", book.Bosses.Last().About);
        Play(book, Level.Hard, book[Level.Hard].Stages[^1].Slots.Single(slot => slot.Kind == SlotKind.Boss).Song.Id, 3);
        Assert.Equal(("Every world it outplayed went silent. Not yours.", true), (book.Bosses.Last().About, book.Bosses.Last().IsBeaten));
        Assert.Equal(Story.TheLastSignal[0].About, book.Bosses.First().About);
        Play(book, Level.Easy, book[Level.Easy].Stages[0].Slots.Single(slot => slot.Kind == SlotKind.Boss).Song.Id, 3);
        Assert.Equal("Still writes it all down. With stars now.", book.Bosses.First().About);
    }

    [Fact]
    public void The_stage_says_what_the_song_meant()
    {
        var book = Open();
        Assert.Equal(new EndMoment(true, "Loud and clear!", "8 more songs to face Noise-Complaint Keith"), book.SongEnded(Song("s0"), Level.Hard, Passed));
        Assert.Equal(new EndMoment(false, "Signal lost", "The crowd has tuned out"), book.SongEnded(Song("s1"), Level.Hard, Passed with { Failed = true }));

        foreach (var i in Enumerable.Range(1, 7)) Play(book, Level.Hard, $"s{i}", 3);
        Assert.Equal("Noise-Complaint Keith is waiting for you", book.SongEnded(Song("s8"), Level.Hard, Passed)!.Detail);
        Assert.Equal(new EndMoment(false, "Signal lost", "Noise-Complaint Keith wins this time"), book.SongEnded(Song("s13"), Level.Hard, Passed with { Failed = true }));
        Assert.Equal(new EndMoment(true, "Noise complaint dismissed!", "\"My foot was only tapping in protest.\"", MomentSize.Boss), book.SongEnded(Song("s13"), Level.Hard, Passed));
        Assert.Equal(Song("s9").Title, book.SongEnded(Song("s9"), Level.Hard, Passed)!.Detail); // the boss is already beaten
    }

    /// <summary>As in the game: its sixth star makes them gold, with or without a full combo.</summary>
    [Theory]
    [InlineData(4, false, false)]
    [InlineData(5, false, false)]
    [InlineData(6, false, true)]
    [InlineData(5, true, false)]
    [InlineData(6, true, true)]
    public void Five_stars_are_gold_for_a_very_high_score_and_a_full_combo_has_its_own_sign(int stars, bool isFullCombo, bool isGold)
    {
        var book = Open();
        var end = Passed with { Stars = stars, Numbers = new(9000, 100, 100, isFullCombo ? 0 : 1, 0, 1, false) { IsOneStreak = isFullCombo } };
        var moment = SongVerdict.For(book, Song("s0"), Level.Hard, end)!;
        Assert.Equal((Math.Min(stars, 5), isFullCombo, isGold), (moment.Stars, moment.IsFullCombo, EndSteps.GoldAt(moment) is not null));
        if (EndSteps.GoldAt(moment) is { } at) Assert.InRange(at, EndSteps.StarAt(moment.Size, 4), EndSteps.TipsAt(moment));

        Play(book, Level.Hard, "s0", 3); // the best one counts
        book = Open();
        Assert.Equal((isGold, isFullCombo), (book[Level.Hard].IsGold(Song("s0")), book[Level.Hard].IsFullCombo(Song("s0"))));
    }

    [Fact]
    public void A_full_combo_stays_with_the_song_on_that_difficulty()
    {
        var flawless = Passed with { Numbers = new(9000, 100, 100, 0, 0, 1, false) { IsOneStreak = true } };
        var book = Open();
        Assert.DoesNotContain("FullCombos", Saved("s1")); // nothing about it until there is one
        Assert.False(SongVerdict.For(book, Song("s0"), Level.Hard, flawless with { Failed = true })!.IsFullCombo);
        Assert.False(book[Level.Hard].IsFullCombo(Song("s0")));
        Assert.True(SongVerdict.For(book, Song("s0"), Level.Hard, flawless) is { IsFullCombo: true, Title: SongVerdict.EveryNote });
        Assert.False(SongVerdict.For(book, Song("s0"), Level.Hard, Passed)!.IsFullCombo); // not this time
        book = Open();
        Assert.Equal((true, false, false), (book[Level.Hard].IsFullCombo(Song("s0")), book[Level.Hard].IsFullCombo(Song("s1")), book[Level.Expert].IsFullCombo(Song("s0"))));

        string Saved(string id)
        {
            Play(book, Level.Hard, id, 3);
            return System.IO.File.ReadAllText(File);
        }
    }

    [Fact]
    public void The_stage_also_says_how_it_was_played()
    {
        var book = Open();
        EndMoment? Ends(string id, SongEnd? end) => SongVerdict.For(book, Song(id), Level.Hard, end);

        Assert.Equal(new EndMoment(true, SongVerdict.Close, "8 more songs to face Noise-Complaint Keith") { Stars = 1 }, Ends("s0", Passed with { Stars = 1 }));
        Assert.Equal((SongVerdict.Better, 3), (Ends("s0", Passed with { Stars = 3 })!.Title, Ends("s0", Passed with { Stars = 3 })!.Stars));
        Assert.Equal((Story.PassLine, 3), (Ends("s0", Passed with { Stars = 3 })!.Title, book[Level.Hard].Stars(Song("s0"))));
        Assert.Equal((SongVerdict.AllStars, 5), (Ends("s0", Passed with { Stars = 6 })!.Title, Ends("s0", Passed with { Stars = 6 })!.Stars)); // more than all of them are not shown
        Assert.Equal(new EndMoment(false, "Signal lost", "The crowd has tuned out"), Ends("s1", Passed with { Failed = true }));
        Assert.Null(Ends("s1", null));

        foreach (var i in Enumerable.Range(1, 8)) Play(book, Level.Hard, $"s{i}", 3);
        Assert.False(Ends("s13", Passed with { Failed = true })!.IsBossWin);
        Assert.Equal(new EndMoment(true, "Noise complaint dismissed!", "\"My foot was only tapping in protest.\"", MomentSize.Boss) { Stars = 5, IsBossWin = true }, Ends("s13", Passed with { Stars = 5 }));
    }

    [Fact]
    public void Each_boss_has_a_line_of_its_own_and_the_last_one_ends_the_story()
    {
        var stages = Open()[Level.Hard].Stages;

        Assert.Equal(7, stages.Select(stage => stage.Story.WinLine).Distinct().Count());
        Assert.DoesNotContain(Story.PassLine, stages.Select(stage => stage.Story.WinLine));

        var book = Open();
        foreach (var slot in stages.SelectMany(stage => stage.Slots).Where(slot => (slot.Stage, slot.Kind) != (7, SlotKind.Boss))) Play(book, Level.Hard, slot.Song.Id, 3);
        Assert.Equal(new EndMoment(true, "They heard you", "Career complete on Hard", MomentSize.Career) { EndsCareer = true }, book.SongEnded(stages[^1].Slots.Single(slot => slot.Kind == SlotKind.Boss).Song, Level.Hard, Passed));
        Assert.Equal(new EndMoment(true, "They heard you", "\"In a thousand worlds, nobody ever clapped.\"", MomentSize.Career), book.SongEnded(stages[^1].Slots.Single(slot => slot.Kind == SlotKind.Boss).Song, Level.Hard, Passed)); // the career was complete before that
    }

    [Fact]
    public void After_a_first_pass_the_next_song_to_pass_is_selected()
    {
        var book = Open();
        Assert.Equal("s4", Next("s3", 3));
        Assert.Null(Next("s3", 5)); // played again, perhaps for more stars, so stay there
        Assert.Equal("s2", Next("s1", 3));
        Assert.Equal("s4", Next("s2", 3)); // not one that is already passed
        Assert.Equal("s0", Next("s11", 3)); // from the top again, as the boss is still locked

        book.SongEnded(Song("s5"), Level.Hard, Passed with { Failed = true });
        Assert.Null(book.TakeNews()!.Next);

        string? Next(string id, int stars)
        {
            Play(book, Level.Hard, id, stars);
            return book.TakeNews()!.Next?.Song.Id;
        }
    }

    [Theory]
    [InlineData(MomentSize.Boss, "Noise complaint dismissed!", "Noise complaint|dismissed!")]
    [InlineData(MomentSize.Boss, "The Foreman clocks out!", "The Foreman|clocks out!")]
    [InlineData(MomentSize.Boss, "Dismissed!", "Dismissed!")]
    [InlineData(MomentSize.Song, "Loud and clear!", "Loud and clear!")]
    [InlineData(MomentSize.Career, "They heard you", "They heard you")]
    public void Only_a_boss_gets_its_words_over_two_lines(MomentSize size, string title, string lines) =>
        Assert.Equal(lines, string.Join('|', new EndMoment(true, title, "", size).TitleLines));

    [Fact]
    public void Only_real_problems_look_like_one()
    {
        var book = Open();
        Assert.Equal(Tone.Good, News(Passed));
        Assert.Equal(Tone.Plain, News(Passed with { Failed = true }));
        Assert.Equal(Tone.Plain, News(Passed with { Practice = true }));
        Assert.Equal(Tone.Problem, News(null));

        Tone News(SongEnd? end)
        {
            book.SongEnded(Song("s0"), Level.Hard, end);
            return book.TakeNews()!.Tone;
        }
    }

    [Fact]
    public void The_stage_says_nothing_about_a_song_that_could_not_count()
    {
        var book = Open();
        Assert.Null(book.SongEnded(Song("s0"), Level.Hard, null));
        Assert.Null(book.SongEnded(Song("s0"), Level.Hard, Passed with { Practice = true }));
        Assert.Null(book.SongEnded(Song("s0"), Level.Hard, Passed with { Practice = true, Failed = true }));
        Assert.Null(book.SongEnded(Song("s0"), Level.Hard, Passed with { Bot = true }));
        Assert.Null(book[Level.Hard].Stars(Song("s0")));
    }

    private void Write(string path, string contents)
    {
        Directory.CreateDirectory(_folder);
        System.IO.File.WriteAllText(path, contents);
    }

    private CareerBook Open() => new(Campaign.TheLastSignal, TestSongs.Make(95), new CareerFile(File, 7), _errors.Add);

    private static void Play(CareerBook book, Level level, string id, int stars) => book.SongEnded(Song(id), level, Passed with { Stars = stars });

    private static Song Song(string id) => TestSongs.Make(95).Single(song => song.Id == id);

    private static int?[] Stars(CareerBook book, Level level) => TestSongs.Make(3).Select(book[level].Stars).ToArray();
}

public class PassCheckTests
{
    private static readonly SongEnd Passed = new(Failed: false, Practice: false, Bot: false, AsChosen: true, SpeedPercentage: 100, Stars: 0);

    [Fact]
    public void Playing_to_the_end_without_failing_is_a_pass_even_without_stars() => Assert.Null(PassCheck.FindProblem(Passed));

    [Fact]
    public void Everything_else_has_its_own_reason()
    {
        Assert.Contains("failed", PassCheck.FindProblem(Passed with { Failed = true }));
        Assert.Contains("Practice", PassCheck.FindProblem(Passed with { Practice = true, Failed = true }));
        Assert.Contains("bot", PassCheck.FindProblem(Passed with { Bot = true }));
        Assert.Contains("full speed", PassCheck.FindProblem(Passed with { SpeedPercentage = 95 }));
        Assert.Contains("one player", PassCheck.FindProblem(Passed with { AsChosen = false }));
        Assert.Contains("could not read", PassCheck.FindProblem(null));
        Assert.Null(PassCheck.FindProblem(Passed with { SpeedPercentage = 110 }));
    }
}

internal static class TestSongs
{
    /// <summary>Songs s0, s1 and so on, each harder than the one before on every difficulty.</summary>
    public static IReadOnlyList<Song> Make(int count) => Enumerable.Range(0, count).Select(i => new Song($"s{i}", $"Song {i:00}", "", 60, i, i, i, i)).ToList();
}
