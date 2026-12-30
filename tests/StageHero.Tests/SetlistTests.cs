using StageHero.Careers;
using StageHero.Play;
using StageHero.Setlists;
using StageHero.Songs;
using Xunit;

namespace StageHero.Tests;

public sealed class SetlistBookTests : IDisposable
{
    private readonly string _folder = Path.Combine(Path.GetTempPath(), $"StageHero tests {Guid.NewGuid()}");
    private readonly List<string> _errors = new();
    private readonly IReadOnlyList<Song> _songs = TestSongs.Make(40);

    private string File => Path.Combine(_folder, "setlists.json");

    public void Dispose()
    {
        if (Directory.Exists(_folder)) Directory.Delete(_folder, recursive: true);
    }

    [Fact]
    public void A_setlist_is_there_after_a_restart_in_the_order_the_songs_were_put_in()
    {
        var book = Open();
        Make(book, 7, 2, 5);
        Make(book, 1);

        var again = Open();
        Assert.Equal(new[] { "Setlist 1", "Setlist 2" }, again.Setlists.Select(list => list.Name));
        Assert.Equal(new[] { "s7", "s2", "s5" }, again.SongsIn(again.Setlists[0]).Select(song => song.Id));
        Assert.Null(again.Problem);
        Assert.Empty(_errors);
    }

    [Fact]
    public void A_song_that_is_in_it_goes_out_again()
    {
        var book = Open();
        var setlist = Make(book, 7, 2, 5);
        setlist = book.Toggle(setlist, _songs[2]);
        Assert.Equal(new[] { "s7", "s5" }, setlist.Songs);
        Assert.Equal(new[] { "s7", "s5", "s2" }, book.Toggle(setlist, _songs[2]).Songs);
        Assert.Equal(new[] { "s7", "s5", "s2" }, Open().Setlists.Single().Songs);
    }

    [Fact]
    public void A_setlist_without_songs_is_never_saved()
    {
        var book = Open();
        book.Add();
        var other = Make(book, 3);
        Assert.Equal("Setlist 2", Open().Setlists.Single().Name);

        book.Tidy();
        Assert.Equal("Setlist 2", book.Setlists.Single().Name);
        Assert.Equal("Setlist 1", book.Add().Name); // the first name that is free

        book.Toggle(other, _songs[3]);
        Assert.Empty(Open().Setlists);
    }

    [Fact]
    public void A_setlist_takes_only_so_many_songs()
    {
        var book = Open();
        var full = Make(book, Enumerable.Range(0, SetlistBook.MostSongs).ToArray());
        Assert.Same(full, book.Toggle(full, _songs[35]));
        Assert.Equal(SetlistBook.MostSongs - 1, book.Toggle(full, _songs[0]).Songs.Count);
    }

    [Fact]
    public void Songs_that_are_gone_stay_in_the_file_for_when_they_come_back()
    {
        Make(Open(), 7, 2, 5);
        var without = new SetlistBook(_songs.Where(song => song.Id != "s2").ToList(), _folder, _errors.Add);
        Assert.Equal(new[] { "s7", "s5" }, without.SongsIn(without.Setlists[0]).Select(song => song.Id));
        without.Toggle(without.Setlists[0], _songs[9]);
        Assert.Equal(new[] { "s7", "s2", "s5", "s9" }, Open().Setlists[0].Songs);
    }

    [Fact]
    public void Songs_that_are_gone_do_not_take_up_room()
    {
        Make(Open(), Enumerable.Range(0, SetlistBook.MostSongs).ToArray());
        var without = new SetlistBook(_songs.Skip(30).ToList(), _folder, _errors.Add);
        var setlist = without.Toggle(without.Setlists[0], _songs[33]); // those that are gone do not count
        Assert.Equal(31, setlist.Songs.Count);
        without.Remove(setlist);
        Assert.Empty(Open().Setlists);
    }

    [Fact]
    public void The_player_can_change_a_name_in_the_file()
    {
        Make(Open(), 7);
        System.IO.File.WriteAllText(File, System.IO.File.ReadAllText(File).Replace("Setlist 1", "Rock & Roll é"));
        var book = Open();
        Assert.Equal("Rock & Roll é", book.Setlists.Single().Name);
        book.Toggle(book.Setlists.Single(), _songs[8]);
        Assert.Contains("Rock & Roll é", System.IO.File.ReadAllText(File)); // so that they can change it again
        Assert.Equal("Setlist 1", book.Add().Name);
    }

    [Theory]
    [InlineData("{\"Version\":1,\"Setl")]
    [InlineData("{\"Version\":1}")]
    [InlineData("{\"Version\":1,\"Setlists\":[{\"Name\":\"A\"}]}")]
    [InlineData("{\"Version\":1,\"Setlists\":[null]}")]
    [InlineData("{\"Version\":1,\"Setlists\":[{\"Name\":\"A\",\"Songs\":[null]}]}")]
    public void The_backup_is_used_when_the_file_is_damaged(string contents)
    {
        var book = Open();
        Make(book, 7);
        Make(book, 8); // now there is a backup, with the first one
        System.IO.File.WriteAllText(File, contents);

        var again = Open();
        Assert.Equal("s7", again.Setlists.Single().Songs.Single());
        Assert.Contains("backup", again.Problem);
        Assert.Contains("damaged", _errors.Single());
    }

    [Fact]
    public void A_file_that_cannot_be_read_is_left_alone_and_setlists_still_work()
    {
        Directory.CreateDirectory(_folder);
        const string newer = "{\"Version\":99}";
        System.IO.File.WriteAllText(File, newer);
        var book = Open();
        Assert.Contains("not saved", book.Problem);
        Assert.Single(Make(book, 7).Songs);
        Assert.Contains("not saved", book.Problem);
        Assert.False(book.IsSaved);
        Assert.Equal(newer, System.IO.File.ReadAllText(File));
    }

    [Fact]
    public void The_player_hears_when_a_change_cannot_be_saved_and_when_it_works_again()
    {
        Directory.CreateDirectory(File + ".tmp"); // where the new file would be written
        var book = Open();
        var setlist = Make(book, 7);
        Assert.Contains("not being saved", book.Problem);
        Directory.Delete(File + ".tmp");
        book.Toggle(setlist, _songs[8]);
        Assert.Null(book.Problem);
    }

    private SetlistBook Open() => new(_songs, _folder, _errors.Add);

    private Setlist Make(SetlistBook book, params int[] songs) => songs.Aggregate(book.Add(), (setlist, song) => book.Toggle(setlist, _songs[song]));
}

public class RandomSongsTests
{
    private static readonly IReadOnlyList<Song> Songs = TestSongs.Make(40);

    [Fact]
    public void A_random_set_has_different_songs_from_easy_to_hard()
    {
        var random = new RandomSongs(Songs, new Random(1));
        for (var i = 0; i < 200; i++)
        {
            var set = random.Pick(5, Level.Hard);
            Assert.Equal(5, set.Distinct().Count());
            Assert.Equal(set.OrderBy(song => song.Hard), set);
        }
    }

    [Fact]
    public void Every_song_can_come_and_none_comes_twice_until_half_of_them_have_been()
    {
        var random = new RandomSongs(Songs, new Random(1));
        var picks = Enumerable.Range(0, 2000).Select(_ => random.Pick(1, Level.Hard).Single().Id).ToList();
        Assert.Equal(40, picks.Distinct().Count());
        for (var i = 0; i + 21 <= picks.Count; i++) Assert.Equal(21, picks.Skip(i).Take(21).Distinct().Count());
    }

    [Theory]
    [InlineData(0, 0)]
    [InlineData(1, 1)]
    [InlineData(3, 3)]
    [InlineData(6, 5)]
    public void With_few_songs_it_takes_what_there_is_every_time(int count, int expected)
    {
        var random = new RandomSongs(TestSongs.Make(count), new Random(1));
        for (var i = 0; i < 20; i++) Assert.Equal(expected, random.Pick(5, Level.Hard).Distinct().Count());
    }

    [Fact]
    public void Songs_without_a_guitar_part_on_this_difficulty_are_left_out()
    {
        var random = new RandomSongs(new[] { Songs[0], Songs[1] with { Easy = null } }, new Random(1));
        Assert.Single(random.SongsOn(Level.Easy));
        Assert.Equal(2, random.SongsOn(Level.Hard).Count);
        for (var i = 0; i < 20; i++) Assert.Equal("s0", random.Pick(5, Level.Easy).Single().Id);
    }
}

public sealed class SetlistMenuTests : IDisposable
{
    private readonly string _folder = Path.Combine(Path.GetTempPath(), $"StageHero tests {Guid.NewGuid()}");
    private readonly IReadOnlyList<Song> _songs = TestSongs.Make(39).Append(new Song("x", "No Easy part", "", 60, null, 1, 1, 1)).ToList();
    private readonly SetlistBook _book;
    private readonly SetlistMenu _menu;

    public SetlistMenuTests()
    {
        _book = new SetlistBook(_songs, _folder, _ => { });
        _menu = new SetlistMenu(_book, new RandomSongs(_songs, new Random(1)), Level.Hard);
    }

    public void Dispose()
    {
        if (Directory.Exists(_folder)) Directory.Delete(_folder, recursive: true);
    }

    [Fact]
    public void A_random_song_is_a_surprise()
    {
        Assert.Equal(SetKind.RandomSong, _menu.Line.Kind);
        Assert.Empty(_menu.Songs);
        Assert.Equal(40, _menu.SongsToPickFrom);
        Assert.Null(_menu.TakeToChange());
        var set = _menu.TakeSet()!;
        Assert.Single(set.Songs);
        Assert.Equal(Level.Hard, set.Level);
    }

    [Fact]
    public void The_random_set_is_played_as_shown_and_the_next_one_is_another()
    {
        Press(MenuButton.Down);
        var shown = _menu.Songs;
        Assert.Equal(SetlistMenu.RandomSetSize, shown.Count);
        Press(MenuButton.Yellow);
        Assert.Empty(_menu.Songs.Intersect(shown));

        shown = _menu.Songs;
        Assert.Equal(shown, _menu.TakeSet()!.Songs);
        Assert.Empty(_menu.Songs.Intersect(shown));
    }

    [Fact]
    public void A_new_setlist_gets_a_line_of_its_own_once_it_has_songs()
    {
        Press(MenuButton.Up); // round to the last line
        Assert.Equal(SetKind.New, _menu.Line.Kind);
        Assert.False(_menu.CanPlay);
        Assert.Null(_menu.TakeSet());

        var setlist = _menu.TakeToChange()!;
        _menu.Refresh(setlist);
        Assert.Equal(3, _menu.Lines.Count); // left without songs

        setlist = _book.Toggle(_menu.TakeToChange()!, _songs[4]);
        _menu.Refresh(setlist);
        Assert.Equal(SetKind.Own, _menu.Line.Kind);
        Assert.Same(setlist, _menu.TakeToChange());
        Assert.Equal(new[] { "s4" }, _menu.TakeSet()!.Songs.Select(song => song.Id));

        _menu.Refresh(_book.Toggle(setlist, _songs[4]));
        Assert.Equal(SetKind.New, _menu.Line.Kind); // the one without songs is gone, and the next line is in its place
    }

    [Fact]
    public void Songs_that_cannot_be_played_are_counted_and_skipped()
    {
        _menu.Refresh(_book.Toggle(_book.Toggle(_book.Add(), _songs[39]), _songs[4]));
        Assert.Equal(0, _menu.Missing);
        while (_menu.Level != Level.Easy) Press(MenuButton.Blue);
        Assert.Equal(1, _menu.Missing);
        Assert.Equal(new[] { "s4" }, _menu.TakeSet()!.Songs.Select(song => song.Id));

        _menu.Refresh(_book.Toggle(_menu.Line.Setlist!, _songs[4]));
        Assert.False(_menu.CanPlay);
        Assert.True(_menu.CanChange);
    }

    [Fact]
    public void Another_difficulty_gets_another_random_set()
    {
        Press(MenuButton.Down);
        var levels = new List<Level>();
        for (var i = 0; i < 4; i++)
        {
            Press(MenuButton.Blue);
            levels.Add(_menu.Level);
            Assert.Equal(_menu.Songs.OrderBy(song => song.Rating(_menu.Level)), _menu.Songs);
            Assert.Equal(_menu.Level, _menu.TakeSet()!.Level);
        }

        Assert.Equal(new[] { Level.Expert, Level.Easy, Level.Medium, Level.Hard }, levels);
    }

    [Fact]
    public void There_is_room_for_only_so_many()
    {
        for (var i = 0; i < SetlistBook.MostSetlists; i++) _book.Toggle(_book.Add(), _songs[i]);
        _menu.Refresh();
        Press(MenuButton.JumpEnd);
        Assert.Equal(SetKind.New, _menu.Line.Kind);
        Assert.False(_menu.CanChange);
        Assert.Null(_menu.TakeToChange());
    }

    [Fact]
    public void Holding_the_strum_bar_stops_at_the_end()
    {
        for (var i = 0; i < 9; i++) _menu.Press(MenuButton.Down, MenuPhase.Repeat);
        Assert.Equal(_menu.Lines.Count - 1, _menu.Selected);
        Press(MenuButton.Down);
        Assert.Equal(0, _menu.Selected);
    }

    private void Press(MenuButton button) => _menu.Press(button, MenuPhase.Press);
}

public sealed class SetlistEditorTests : IDisposable
{
    private static readonly Song[] Songs =
    {
        Make("a", "The Zoo", "Beta", 100, 3.5f), Make("b", "apple", "The Alphas", 200, 1f), Make("c", "Élan", "Gamma", 130, 3.1f),
        Make("d", "99 Lives", "Beta", 90, 2f), Make("e", "Avenue", "38 Bars", 119, 5f), Make("f", "Echo", "beta", 60, 1.5f),
    };

    private readonly string _folder = Path.Combine(Path.GetTempPath(), $"StageHero tests {Guid.NewGuid()}");
    private readonly SetlistBook _book;
    private readonly SetlistEditor _editor;

    public SetlistEditorTests()
    {
        _book = new SetlistBook(Songs, _folder, _ => { });
        _editor = new SetlistEditor(_book, Songs, _book.Add(), Level.Hard);
    }

    public void Dispose()
    {
        if (Directory.Exists(_folder)) Directory.Delete(_folder, recursive: true);
    }

    [Fact]
    public void Songs_can_be_sorted_in_four_ways_and_the_selected_one_stays_selected()
    {
        Assert.Equal("dbefca", Order());
        Press(MenuButton.Down);
        var selected = _editor.Song;

        var orders = new List<string>();
        for (var i = 0; i < 4; i++)
        {
            Press(MenuButton.Blue);
            orders.Add(Order());
            Assert.Same(selected, _editor.Song);
        }

        Assert.Equal("ebdfac", orders[0]); // artist, and then title
        Assert.Equal("bfdcae", orders[1]); // intensity
        Assert.Equal("fdaecb", orders[2]); // length
        Assert.Equal(SongSorting.Title, _editor.Sorting);
    }

    [Fact]
    public void Orange_and_a_strum_jump_from_letter_to_letter()
    {
        _editor.Press(MenuButton.Orange, MenuPhase.Press);
        var letters = new List<string> { Group() };
        for (var i = 0; i < 4; i++)
        {
            Press(MenuButton.Down);
            letters.Add(Group());
        }

        Assert.Equal(new[] { "#", "A", "E", "Z", "Z" }, letters);
        Press(MenuButton.Up);
        Press(MenuButton.Up);
        Assert.Equal(1, _editor.Selected); // the first with an A
        _editor.Press(MenuButton.Orange, MenuPhase.Release);
        Press(MenuButton.Down);
        Assert.Equal(2, _editor.Selected);
    }

    [Fact]
    public void Any_title_can_be_sorted_and_those_with_the_same_letter_are_together()
    {
        var titles = new[] { "Zoo", "Æon", "", "\ud83c", "🎸 Solo", "Ärger", "Ｆull", "Fun", "The ", "Øre", "Over", "az", "ßa", "東京" };
        var songs = titles.Select((title, i) => Make($"{i}", title, title, 60, 1)).ToList();
        var editor = new SetlistEditor(_book, songs, _book.Add(), Level.Hard);
        for (var i = 0; i < 2; i++, editor.Press(MenuButton.Blue, MenuPhase.Press))
        {
            var groups = editor.Songs.Select(editor.GroupOf).ToList();
            Assert.Equal(groups.Distinct().Count(), 1 + groups.Zip(groups.Skip(1)).Count(pair => pair.First != pair.Second));
            Assert.Equal("#", groups[0]);
        }
    }

    [Fact]
    public void Green_puts_a_song_in_at_the_end_or_takes_it_out()
    {
        Assert.True(_editor.Toggle());
        Press(MenuButton.Down);
        Assert.True(_editor.Toggle());
        Assert.Equal(new[] { "d", "b" }, _editor.Chosen.Select(song => song.Id));
        Assert.Equal(2, _editor.PlaceOf(Songs[1]));
        Assert.Null(_editor.PlaceOf(Songs[0]));

        Press(MenuButton.Up);
        Assert.True(_editor.Toggle());
        Assert.Equal(1, _editor.PlaceOf(Songs[1]));
    }

    private string Order() => string.Concat(_editor.Songs.Select(song => song.Id));

    private string Group() => _editor.GroupOf(_editor.Song);

    private void Press(MenuButton button) => _editor.Press(button, MenuPhase.Press);

    private static Song Make(string id, string title, string artist, double seconds, float hard) => new(id, title, artist, seconds, 1, 1, hard, 1);
}

public class SetRunTests
{
    private static readonly SetToPlay Set = new("Random set", TestSongs.Make(3), Level.Hard);
    private readonly SetRun _run = new();

    [Fact]
    public void It_goes_on_until_the_menu_is_back()
    {
        _run.Start(Set, 100);
        Assert.Equal(SetChange.None, Update(101, inMenu: true, loading: true));
        Assert.True(_run.Starting);
        for (var song = 0; song < 3; song++)
        {
            Assert.Equal(SetChange.None, Update(200));
            Assert.False(_run.Starting);
            Assert.Equal(SetChange.None, Update(300, inResults: true));
            Assert.Equal(SetChange.None, Update(301, inResults: true));
        }

        Assert.Equal(SetChange.Over, Update(400, inMenu: true, loading: true));
        Assert.Contains("all 3 songs", _run.Summary); // nobody could read the stars
        Assert.Null(_run.Set);
        Assert.Equal(SetChange.None, Update(401, inMenu: true));
    }

    [Fact]
    public void It_is_over_when_the_game_does_not_start_it()
    {
        _run.Start(Set, 100);
        Assert.Equal(SetChange.None, Update(104, inMenu: true));
        Assert.Equal(SetChange.None, Update(110, inMenu: true, loading: true)); // a slow computer
        Assert.Equal(SetChange.FailedToStart, Update(111, inMenu: true));
        Assert.Null(_run.Set);
    }

    [Fact]
    public void The_player_can_leave_it_before_the_end()
    {
        _run.Start(Set, 100);
        Update(200);
        Assert.Equal(SetChange.Over, Update(201, inMenu: true));
        Assert.Null(_run.Summary);

        _run.Start(Set, 300);
        Update(301);
        Update(400, inResults: true);
        Update(401);
        Assert.Equal(SetChange.Over, Update(402, inMenu: true));
        Assert.Contains("1 of the 3", _run.Summary);
    }

    [Fact]
    public void The_player_hears_when_the_game_could_not_set_up_a_song()
    {
        _run.Start(Set, 100);
        Update(101);
        Update(200, inResults: true);
        Update(300);
        _run.Fail();
        Assert.Equal(SetChange.FailedToStart, Update(301, inMenu: true));
        Assert.Equal(Set.Songs[1].Title, _run.FailedSong);

        _run.Start(Set, 400); // the next one starts afresh
        Assert.Null(_run.FailedSong);
        Update(401);
        Assert.Equal(SetChange.Over, Update(402, inMenu: true));
    }

    [Fact]
    public void Nothing_happens_without_one() => Assert.Equal(SetChange.None, Update(1, inMenu: true));

    private SetChange Update(double now, bool inMenu = false, bool inResults = false, bool loading = false) => _run.Update(inMenu, inResults, loading, now);
}

public sealed class SetlistPagesTests : IDisposable
{
    private readonly string _folder = Path.Combine(Path.GetTempPath(), $"StageHero tests {Guid.NewGuid()}");
    private readonly IReadOnlyList<Song> _songs = TestSongs.Make(40);
    private readonly Messages _messages = new();
    private readonly SetlistPages _pages;

    public SetlistPagesTests() => _pages = new SetlistPages(_songs, new SetlistBook(_songs, _folder, _ => { }), new RandomSongs(_songs, new Random(1)), Level.Hard, _messages);

    public void Dispose()
    {
        if (Directory.Exists(_folder)) Directory.Delete(_folder, recursive: true);
    }

    [Fact]
    public void Nothing_changes_and_a_message_stays_when_a_button_is_held_or_let_go()
    {
        MakeSetlist();
        for (var line = 0; line < 4; line++, _pages.Press(MenuButton.Down, MenuPhase.Press))
        {
            _messages.Show("Why it does not start", Tone.Plain);
            foreach (var button in Enum.GetValues<MenuButton>())
            {
                Assert.False(_pages.Press(button, MenuPhase.Hold));
                Assert.False(_pages.Press(button, MenuPhase.Release));
            }

            Assert.Same(_pages.Menu.Songs, _pages.Menu.Songs);
            Assert.NotEqual("", _messages.Text);
        }

        Assert.Equal("", _messages.Text); // it goes when the player does
    }

    [Fact]
    public void Coming_from_the_first_page_always_leads_to_the_setlists()
    {
        MakeSetlist();
        _pages.Press(MenuButton.Yellow, MenuPhase.Press);
        Assert.Equal(ModPage.AllSongs, _pages.Page);
        Assert.Equal(_pages.Editor!.Song.Id, _pages.SongToHear);

        _pages.Enter(Level.Easy); // F9 closed everything, and the player chose another difficulty in the game
        Assert.Equal(ModPage.Setlists, _pages.Page);
        Assert.Equal(SetKind.Own, _pages.Menu.Line.Kind);
        Assert.Equal(Level.Easy, _pages.Menu.Level);
        Assert.Null(_pages.SongToHear);
    }

    [Fact]
    public void The_random_set_stays_when_the_difficulty_does()
    {
        _pages.Press(MenuButton.Down, MenuPhase.Press);
        var set = _pages.Menu.Songs;
        _pages.Enter(Level.Hard);
        Assert.Same(set, _pages.Menu.Songs);
        _pages.Enter(Level.Expert);
        Assert.NotSame(set, _pages.Menu.Songs);
    }

    [Fact]
    public void Songs_that_are_gone_go_only_when_the_player_leaves_the_setlist_empty()
    {
        var all = new SetlistBook(_songs, _folder, _ => { });
        all.Toggle(all.Toggle(all.Add(), _songs[3]), _songs[4]);
        var here = _songs.Where(song => song.Id != "s4").ToList();
        var pages = new SetlistPages(here, new SetlistBook(here, _folder, _ => { }), new RandomSongs(here, new Random(1)), Level.Hard, _messages);
        pages.Press(MenuButton.Down, MenuPhase.Press);
        pages.Press(MenuButton.Down, MenuPhase.Press);

        Change("s3", 2); // out, and in again
        Assert.Equal(new[] { "s4", "s3" }, Saved().Single().Songs);
        Change("s3", 1);
        Assert.Empty(Saved());

        void Change(string song, int times)
        {
            pages.Press(MenuButton.Yellow, MenuPhase.Press);
            Assert.Equal(1, pages.Editor!.Gone);
            while (pages.Editor.Song.Id != song) pages.PressInAllSongs(MenuButton.Down, MenuPhase.Press);
            for (var i = 0; i < times; i++) pages.ToggleSong();
            Assert.NotEmpty(Saved());
            pages.BackToSetlists();
        }

        IReadOnlyList<Setlist> Saved() => new SetlistBook(_songs, _folder, _ => { }).Setlists;
    }

    [Fact]
    public void Only_looking_at_a_setlist_whose_songs_are_gone_keeps_it()
    {
        var all = new SetlistBook(_songs, _folder, _ => { });
        all.Toggle(all.Add(), _songs[4]);
        var here = _songs.Where(song => song.Id != "s4").ToList();
        var pages = new SetlistPages(here, new SetlistBook(here, _folder, _ => { }), new RandomSongs(here, new Random(1)), Level.Hard, _messages);
        pages.Press(MenuButton.Down, MenuPhase.Press);
        pages.Press(MenuButton.Down, MenuPhase.Press);
        pages.Press(MenuButton.Yellow, MenuPhase.Press);
        pages.BackToSetlists();
        Assert.Equal(SetKind.Own, pages.Menu.Line.Kind);
        Assert.Single(new SetlistBook(_songs, _folder, _ => { }).Setlists);
    }

    [Fact]
    public void Orange_does_not_stay_down_when_it_is_let_go_elsewhere()
    {
        MakeSetlist();
        _pages.Press(MenuButton.Yellow, MenuPhase.Press);
        _pages.PressInAllSongs(MenuButton.Orange, MenuPhase.Press);
        _pages.ForgetHeldButtons();
        _pages.PressInAllSongs(MenuButton.Down, MenuPhase.Press);
        Assert.Equal(1, _pages.Editor!.Selected);
    }

    [Fact]
    public void Green_on_the_last_line_makes_a_setlist_and_a_full_one_says_so()
    {
        _pages.Press(MenuButton.Up, MenuPhase.Press);
        Assert.Null(_pages.TakeSet());
        Assert.Equal(ModPage.AllSongs, _pages.Page);
        for (var i = 0; i < SetlistBook.MostSongs; i++, _pages.PressInAllSongs(MenuButton.Down, MenuPhase.Press)) Assert.True(_pages.ToggleSong());
        Assert.False(_pages.ToggleSong());
        Assert.Contains("30", _messages.Text);
        _pages.BackToSetlists();
        Assert.Equal("", _messages.Text);
        Assert.Equal(30, _pages.TakeSet()!.Songs.Count);
    }

    private void MakeSetlist()
    {
        _pages.Press(MenuButton.Up, MenuPhase.Press);
        _pages.TakeSet();
        _pages.ToggleSong();
        _pages.BackToSetlists();
        Assert.Equal(SetKind.Own, _pages.Menu.Line.Kind);
    }

    private sealed class Messages : INotice
    {
        public string Text { get; private set; } = "";

        public void Show(string text, Tone tone, double seconds = 6) => Text = text;

        public void Clear() => Text = "";
    }
}

public sealed class SetTextsTests : IDisposable
{
    private readonly string _folder = Path.Combine(Path.GetTempPath(), $"StageHero tests {Guid.NewGuid()}");

    public void Dispose()
    {
        if (Directory.Exists(_folder)) Directory.Delete(_folder, recursive: true);
    }

    [Theory]
    [InlineData(59, "0:59")]
    [InlineData(600, "10:00")]
    [InlineData(3900, "1:05:00")]
    public void Lengths_are_right_for_long_songs_too(double seconds, string expected) => Assert.Equal(expected, SetTexts.Time(seconds));

    [Fact]
    public void An_empty_setlist_has_no_length()
    {
        Assert.Equal("No songs", SetTexts.Size(Array.Empty<Song>()));
        Assert.StartsWith("1 song, ", SetTexts.Size(TestSongs.Make(1)));
    }

    [Fact]
    public void It_only_promises_scores_and_venues_that_the_player_gets()
    {
        var songs = TestSongs.Make(8);
        var normal = Menu(songs);
        Assert.Equal("Your scores count as always. The game picks a venue for each song.", SetTexts.About(normal, venuesAreOff: false));
        Assert.Equal("Your scores count as always.", SetTexts.About(normal, venuesAreOff: true));

        var mixed = Menu(songs.Append(songs[0] with { Id = Song.OurPrefix + "x" }).ToList());
        Assert.Contains("but not in songs that Stage Hero adds", SetTexts.About(mixed, venuesAreOff: false));
        mixed.Press(MenuButton.Up, MenuPhase.Press);
        Assert.Equal("", SetTexts.About(mixed, venuesAreOff: false)); // a new one has nothing to play yet
    }

    private SetlistMenu Menu(IReadOnlyList<Song> songs) => new(new SetlistBook(songs, _folder, _ => { }), new RandomSongs(songs, new Random(1)), Level.Hard);
}

public class SetSummaryTests
{
    private static readonly SetToPlay Set = new("Random set", TestSongs.Make(3), Level.Hard);

    [Theory]
    [InlineData("4 5 3", "The whole set: 3 songs, 12 stars. Best of the night: Song 01")]
    [InlineData("5 5 5", "The whole set: 3 songs, all 15 stars. There are no more to give.")]
    [InlineData("0 1 0", "The whole set: 3 songs, 1 star. Best of the night: Song 01")]
    [InlineData("0 0 0", "That was the whole set, all 3 songs. You can sit down now.")]
    [InlineData("4 ? 3", "That was the whole set, all 3 songs. You can sit down now.")]
    [InlineData("9 -1 2", "The whole set: 3 songs, 7 stars. Best of the night: Song 00")]
    [InlineData("2 4", "2 of the 3 songs, 6 stars. Best of the night: Song 01")]
    [InlineData("4", "1 of the 3 songs, 4 stars. The rest will keep.")]
    [InlineData("?", "You played 1 of the 3 songs. The rest will keep.")]
    public void It_ends_with_the_stars_and_the_best_song(string stars, string expected) =>
        Assert.Equal(expected, After(stars.Split(' ').Select(each => each == "?" ? (SetScore?)null : new SetScore(int.Parse(each), 0.9f)).ToArray()));

    [Fact]
    public void Of_two_songs_with_as_many_stars_the_cleaner_one_is_the_best() =>
        Assert.EndsWith("Song 02", After(new SetScore(4, 0.91f), new SetScore(3, 0.99f), new SetScore(4, 0.95f)));

    private static string? After(params SetScore?[] scores)
    {
        var run = new SetRun();
        run.Start(Set, 0);
        run.Score(new SetScore(5, 1f)); // too early
        foreach (var score in scores)
        {
            run.Update(inMenu: false, inResults: false, loading: false, 1);
            Assert.False(run.WantsScore);
            run.Update(inMenu: false, inResults: true, loading: false, 2);
            Assert.True(run.WantsScore);
            if (score is not { } read) continue;
            run.Score(read);
            Assert.False(run.WantsScore);
            run.Score(new SetScore(5, 1f)); // only once
        }

        run.Update(inMenu: true, inResults: false, loading: false, 3);
        return run.Summary;
    }
}
