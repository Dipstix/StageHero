using System.Text.RegularExpressions;
using StageHero.Careers;
using StageHero.Play;
using StageHero.Songs;
using Xunit;

namespace StageHero.Tests;

public sealed class BossLinesTests : IDisposable
{
    private static readonly SongEnd Passed = new(Failed: false, Practice: false, Bot: false, AsChosen: true, SpeedPercentage: 100, Stars: 3);

    private readonly string _folder = Path.Combine(Path.GetTempPath(), $"StageHero-{Guid.NewGuid():N}");
    private readonly List<string> _errors = new();

    private string File => Path.Combine(_folder, "career.json");

    private static IEnumerable<StageStory> Bosses => Story.TheLastSignal.Concat(Gh3Story.Tiers).Where(stage => stage.BossName is not null);

    public void Dispose()
    {
        if (Directory.Exists(_folder)) Directory.Delete(_folder, true);
    }

    [Fact]
    public void Every_boss_has_something_to_say_at_every_turn()
    {
        Assert.Equal(10, Bosses.Count());
        Assert.All(Bosses, boss =>
        {
            Assert.NotNull(boss.Taunt);
            Assert.NotNull(boss.AboutBeaten);
            Assert.True(boss.Lines!.Rematches.Count >= 3);
        });
        Assert.All(Story.TheLastSignal, boss => Assert.Equal((2, true), (boss.Lines!.Notes.Length, boss.Lines.NoteFrom is not null)));
        Assert.All(Gh3Story.Tiers, tier => Assert.True(tier.Lines is null or { Notes.Length: 0 }));
        Assert.Equal(Story.TheLastSignal.Select(boss => boss.Lines), new BossRules(KeepsNotes: true, new HashSet<Attack>()).For(Campaign.TheLastSignal).Stages.Select(boss => boss.Lines));
    }

    /// <summary>The widths in the game were measured with its own typefaces. This keeps a new line from being much longer than those.</summary>
    [Fact]
    public void Every_line_is_short_and_there_is_only_one_of_each()
    {
        var spoken = Bosses.SelectMany(boss => boss.Lines!.Rematches.Append(boss.Taunt!).Append(boss.Lines.Wins).Append(boss.Lines.Loses)).ToList();
        var notes = Bosses.SelectMany(boss => boss.Lines!.Notes).ToList();
        var all = spoken.Concat(notes).Concat(Bosses.Select(boss => boss.AboutBeaten!)).ToList();

        Assert.All(spoken, line => Assert.True(line.Length <= 45, line));
        Assert.All(Bosses, boss => Assert.True(boss.AboutBeaten!.Length <= 48, boss.AboutBeaten));
        Assert.All(notes, line => Assert.True(line.Length <= 60, line));
        Assert.All(Bosses.Select(boss => boss.Lines!.NoteFrom).OfType<string>(), from => Assert.True(from.Length <= 30, from));
        Assert.Equal(all.Count, all.Distinct().Count());
        Assert.All(all, line => Assert.False(Regex.IsMatch(line, @"\b(he|she|him|her|his|hers|mr|mrs|sir|lady|man|woman)\b", RegexOptions.IgnoreCase), line));
    }

    [Fact]
    public void They_say_another_line_each_time_on_any_difficulty_and_after_a_restart()
    {
        var book = Open();
        var keith = Story.TheLastSignal[0];
        Assert.Equal($"\"{keith.Taunt}\"", Line(book, Level.Hard));

        var said = new List<string>();
        foreach (var level in new[] { Level.Hard, Level.Hard, Level.Easy, Level.Hard, Level.Expert, Level.Easy, Level.Medium })
        {
            Meet(book, level);
            book = Open();
            said.Add(Line(book, level));
            Assert.Equal(said[^1], Line(book, Level.Medium)); // the same person, whatever the difficulty
        }

        var three = keith.Lines!.Rematches.Select(line => $"\"{line}\"").ToList();
        Assert.Equal(three.Concat(three).Append(three[0]), said);
        Assert.Empty(_errors);
    }

    [Fact]
    public void Whoever_beat_a_boss_before_this_was_counted_has_met_them()
    {
        var book = Open();
        Play(book, Level.Hard, "s13");
        Assert.Equal("\"Back again? I've found the other plug.\"", Line(book, Level.Expert));
        Meet(book, Level.Expert);
        Assert.Equal("\"I brought earplugs. For the meter.\"", Line(book, Level.Hard));
        Meet(book, Level.Hard);
        Assert.Equal("\"I called the police. They wanted tickets.\"", Line(book, Level.Hard));
    }

    [Fact]
    public void Only_a_boss_can_be_met()
    {
        var book = Open();
        book.BossMet(Song("s0"), Level.Hard);
        Assert.False(Directory.Exists(_folder));
    }

    [Fact]
    public void The_page_says_what_the_boss_said_when_they_won_until_they_are_beaten()
    {
        var book = Open();
        var stage = book[Level.Hard].Stages[0];
        foreach (var i in Enumerable.Range(0, 9)) Play(book, Level.Hard, $"s{i}");
        Assert.Equal("\"That's it. I'm pulling the plug!\"", CareerWords.About(book[Level.Hard], stage));

        Meet(book, Level.Hard);
        Assert.Equal("\"Zero decibels. I'm having that framed.\"", CareerWords.About(book[Level.Hard], stage));

        Play(book, Level.Hard, "s13");
        Assert.Equal("Still writes it all down. With stars now.", CareerWords.About(book[Level.Hard], stage));
    }

    [Fact]
    public void The_player_can_hear_the_last_word_of_whoever_wins()
    {
        var book = Open();
        var picker = new SongPicker(book, Enumerable.Range(1, 7).Select(i => new Venue((byte)i, $"V{i}")).ToList(), Level.Hard);
        Assert.Null(picker.Choice!.LastWord);
        foreach (var i in Enumerable.Range(0, 9)) Play(book, Level.Hard, $"s{i}");
        picker.Select(book[Level.Hard].Slots.Single(slot => slot.Song.Id == "s13"));
        Assert.Equal(("Zero decibels. I'm having that framed.", "\"That's it. I'm pulling the plug!\""), (picker.Choice!.LastWord, picker.Choice.Intro!.Line));
        Meet(book, Level.Hard);
        Assert.Equal("\"Back again? I've found the other plug.\"", picker.Choice!.Intro!.Line);
    }

    [Fact]
    public void A_note_comes_after_three_and_six_songs()
    {
        var book = Open();
        var notes = Enumerable.Range(0, 12).Select(i => NoteAfter(book, Level.Hard, $"s{i}")).ToList();

        Assert.Equal(new[] { 3, 6 }, Enumerable.Range(1, 12).Where(i => notes[i - 1] is not null));
        Assert.Equal(new BossNote(Level.Hard, 1, "A note under your door", "21:04, tuning. 21:09, still tuning. I have all night."), notes[2]);
        Assert.Equal("That last song was too loud. And too short.", notes[5]!.Text);

        Play(book, Level.Hard, "s13");
        Assert.Equal("Kid Kickflip", book[Level.Hard].Stages[1].BossName);
        Assert.Equal(new[] { null, null, "A message on your phone" }, new[] { "s14", "s15", "s16" }.Select(id => NoteAfter(book, Level.Hard, id)?.From));
    }

    [Fact]
    public void Each_note_comes_once_and_never_for_a_song_that_is_played_again()
    {
        var book = Open();
        foreach (var i in Enumerable.Range(0, 2)) Play(book, Level.Hard, $"s{i}");
        Assert.Null(NoteAfter(book, Level.Hard, "s1"));
        Assert.NotNull(NoteAfter(book, Level.Hard, "s2"));
        Assert.Null(NoteAfter(book, Level.Hard, "s2"));

        book = Open();
        Assert.All(Enumerable.Range(0, 5), i => Assert.Null(NoteAfter(book, Level.Expert, $"s{i}")));
        Assert.NotNull(NoteAfter(book, Level.Expert, "s5")); // the player had not come that far on Hard
        Assert.All(Enumerable.Range(0, 12), i => Assert.Null(NoteAfter(book, Level.Hard, $"s{i}")));
    }

    [Fact]
    public void A_note_is_not_lost_when_the_song_is_restarted_from_the_stage_and_a_fail_brings_none()
    {
        var book = Open();
        foreach (var i in Enumerable.Range(0, 2)) Play(book, Level.Hard, $"s{i}");
        book.SongEnded(Song("s2"), Level.Hard, Passed with { Failed = true });
        Assert.Null(book.TakeNews()!.Note);

        Play(book, Level.Hard, "s2");
        Play(book, Level.Hard, "s2");
        Assert.NotNull(book.TakeNews()!.Note);
        Assert.Null(book.TakeNews());
    }

    [Fact]
    public void A_career_that_is_past_a_note_does_not_get_it_later()
    {
        Write("{\"Version\":1,\"Standard\":{\"Hard\":" + Career("\"s0\":4,\"s1\":3,\"s2\":3,\"s3\":5", "") + "}}");
        var book = Open();
        Assert.Null(NoteAfter(book, Level.Hard, "s4"));
        Assert.Equal("That last song was too loud. And too short.", NoteAfter(book, Level.Hard, "s5")!.Text);
        Assert.Empty(_errors);
    }

    /// <summary>Such as from a version before this, from a later one, or after somebody has changed it.</summary>
    [Theory]
    [InlineData("", 0, 0)]
    [InlineData(",\"Skipped\":null,\"Told\":1", 0, 0)]
    [InlineData(",\"Met\":null,\"Notes\":null", 0, 0)]
    [InlineData(",\"Met\":{},\"Notes\":{}", 0, 0)]
    [InlineData(",\"Met\":{\"keith\":2},\"Notes\":{\"keith\":1}", 2, 1)]
    [InlineData(",\"Met\":{\"keith\":2,\"somebody new\":7},\"Notes\":{\"somebody new\":2},\"Best\":{\"s0\":[1,{}]},\"Mood\":\"loud\"", 2, 0)]
    [InlineData(",\"Met\":{\"keith\":-5},\"Notes\":{\"keith\":-1}", 0, 0)]
    [InlineData(",\"Met\":{\"keith\":2147483647},\"Notes\":{\"keith\":99}", 1_000_000, 99)]
    public void Any_file_with_or_without_these_can_be_read_and_goes_on(string more, int met, int notes)
    {
        Write("{\"Version\":1,\"Standard\":{\"Hard\":" + Career("\"s0\":4,\"s1\":3", more) + ",\"Easy\":" + Career("\"s0\":2", more) + "}}");

        var book = Open();
        var career = book[Level.Hard];
        Assert.Equal((met, notes, 4), (career.TimesMet(career.Stages[0]), career.NotesOf(career.Stages[0]), career.Stars(Song("s0"))));
        Assert.NotEmpty(Line(book, Level.Hard));
        Meet(book, Level.Hard);
        Play(book, Level.Hard, "s2");

        var again = Open();
        Assert.Equal((met + 1 > 1_000_000 ? met : met + 1, 3, 2), (again[Level.Hard].TimesMet(career.Stages[0]), again[Level.Hard].Stars(Song("s2")), again[Level.Easy].Stars(Song("s0"))));
        Assert.True(System.IO.File.Exists(File + ".bak"));
        Assert.Empty(_errors);
    }

    [Fact]
    public void A_file_without_bosses_or_notes_does_not_mention_them()
    {
        Play(Open(), Level.Hard, "s0");
        Assert.DoesNotContain("\"Met\"", System.IO.File.ReadAllText(File));
        Assert.DoesNotContain("\"Notes\"", System.IO.File.ReadAllText(File));
    }

    [Fact]
    public void The_backup_has_the_songs_from_before_the_boss_came()
    {
        var book = Open();
        foreach (var i in Enumerable.Range(0, 9)) Play(book, Level.Hard, $"s{i}");
        Meet(book, Level.Hard);
        System.IO.File.WriteAllText(File, "{\"Version\":1,\"Stand");

        Assert.Equal(9, Open()[Level.Hard].Slots.Count(slot => Open()[Level.Hard].Stars(slot.Song) is not null));
    }

    [Fact]
    public void The_card_stays_for_a_while_and_only_where_it_belongs()
    {
        var card = new NoteCard();
        var note = new BossNote(Level.Hard, 2, "Phone", "Hi.");
        Assert.Null(card.Read(Level.Hard, 2, 0));

        card.Put(note);
        Assert.True(card.IsOn);
        Assert.Equal(note, card.Read(Level.Hard, 2, 100)); // its time starts now
        Assert.Null(card.Read(Level.Hard, 1, 101));
        Assert.Null(card.Read(Level.Easy, 2, 102));
        Assert.Null(card.Read(Level.Hard, null, 102));
        Assert.Equal(note, card.Read(Level.Hard, 2, 100 + NoteCard.Seconds - 1));
        Assert.Null(card.Read(Level.Hard, 2, 100 + NoteCard.Seconds));
        Assert.False(card.IsOn);

        card.Put(note);
        card.Clear();
        Assert.Null(card.Read(Level.Hard, 2, 200));
    }

    private static string Line(CareerBook book, Level level)
    {
        var stage = book[level].Stages[0];
        return IntroCard.For(1, "Stage", stage.Story, book.Rematch(stage))!.Line;
    }

    private static void Meet(CareerBook book, Level level) => book.BossMet(Song("s13"), level);

    private static BossNote? NoteAfter(CareerBook book, Level level, string id)
    {
        book.TakeNews();
        Play(book, level, id);
        return book.TakeNews()!.Note;
    }

    /// <summary>Its first stage is the real one, so that the bosses and notes are where they belong.</summary>
    private static string Career(string stars, string more)
    {
        var stages = StageSongs.Divide(TestSongs.Make(95), 7).Select(stage =>
            $"{{\"Songs\":[{string.Join(",", stage.Songs.Select(id => $"\"{id}\""))}],\"Boss\":\"{stage.Boss}\",\"Secrets\":[{string.Join(",", stage.Secrets.Select(id => $"\"{id}\""))}]}}");
        return $"{{\"Stages\":[{string.Join(",", stages)}],\"Stars\":{{{stars}}}{more}}}";
    }

    private void Write(string contents)
    {
        Directory.CreateDirectory(_folder);
        System.IO.File.WriteAllText(File, contents);
    }

    private CareerBook Open() => new(Campaign.TheLastSignal, TestSongs.Make(95), new CareerFile(File, 7), _errors.Add);

    private static void Play(CareerBook book, Level level, string id) => book.SongEnded(Song(id), level, Passed);

    private static Song Song(string id) => TestSongs.Make(95).Single(song => song.Id == id);
}
