using StageHero.Loader;
using StageHero.Play;
using Xunit;

namespace StageHero.Tests;

[Collection(Alone.Name)]
public sealed class ImportTests : IDisposable
{
    private readonly string _pc = Directory.CreateDirectory(Path.Combine(Path.GetTempPath(), $"stage-hero-import-{Guid.NewGuid():N}")).FullName;
    private readonly List<string> _saved = new(), _opened = new();
    private readonly List<SongPlace> _found = new();
    private string _copied = "";
    private Func<CancellationToken, bool>? _wait;

    private string Game => Path.Combine(_pc, "Game");

    public void Dispose() => Directory.Delete(_pc, recursive: true);

    [Fact]
    public void The_setting_can_have_more_than_one_folder_and_stays_the_same_when_it_is_written_again()
    {
        var both = $@"{SongsNote.Folder} | ""{_pc}\Songs\"" ";
        var folders = SongPlaces.Read(both, Game);
        Assert.Equal(new[] { Path.Combine(Game, SongsNote.Folder), Path.Combine(_pc, "Songs") }, folders);
        Assert.Equal($"{SongsNote.Folder} | {_pc.Replace('\\', '/')}/Songs", SongPlaces.Write(folders, Game));
        Assert.Equal(folders, SongPlaces.Read(SongPlaces.Write(folders, Game), Game));
        Assert.Single(SongPlaces.Read(@"D:\Songs | d:\songs\", Game));
        Assert.All(new[] { "", " | ", "\"\"" }, nothing => Assert.Equal(new[] { SongPlaces.Ours(Game) }, SongPlaces.Read(nothing, Game)));
        Assert.Equal(new[] { @"D:\" }, SongPlaces.Read(@"D:\", Game));
    }

    /// <summary>BepInEx writes a text as it is, but takes \n, \r, \t, \b and more for other signs when it reads it again.</summary>
    [Fact]
    public void A_folder_is_the_same_after_the_settings_file_was_read_again()
    {
        var folders = new[] { SongPlaces.Ours(Game), @"D:\rock", @"C:\new songs\backup\0", @"\\nas\music" };
        var written = SongPlaces.Write(folders, Game);
        Assert.DoesNotContain('\\', written);
        Assert.Equal(folders, SongPlaces.Read(written, Game));
    }

    [Fact]
    public void Thousands_of_folders_are_put_together_quickly()
    {
        var songs = Enumerable.Range(0, 20_000).Select(i => $@"D:\Songs\Artist {i}\Song").ToList();
        var clock = System.Diagnostics.Stopwatch.StartNew();
        Assert.Equal(new[] { @"D:\Songs" }, PlaceSearch.PlacesOf(songs, _ => new string[20_000]));
        Assert.InRange(clock.Elapsed.TotalSeconds, 0, 5);
        Assert.Throws<OperationCanceledException>(() => PlaceSearch.PlacesOf(songs, _ => new string[20_000], new CancellationToken(canceled: true)));
    }

    [Fact]
    public void The_search_finds_songs_and_skips_what_can_have_none()
    {
        Song("Music", "GH3", "Quickplay", "One");
        Song("Music", "GH3", "Quickplay", "Two");
        Song("Windows", "Three");
        Song("Users", "me", "AppData", "Four");
        Song("Music", "GH3", "Quickplay", "Two", "Inside");
        var counts = new List<int>();
        var songs = PlaceSearch.SongsIn(new[] { _pc }, counts.Add, CancellationToken.None);
        Assert.Equal(new[] { "One", "Two" }, songs.Select(Path.GetFileName).OrderBy(name => name));
        Assert.Equal(new[] { 1, 2 }, counts);
        Assert.Empty(PlaceSearch.SongsIn(new[] { _pc }, _ => { }, new CancellationToken(canceled: true)));
    }

    [Fact]
    public void Songs_that_are_together_make_one_place_but_never_a_folder_with_other_things()
    {
        string[] Places(params string[] songs) => PlaceSearch.PlacesOf(songs, folder => folder switch
        {
            @"D:\Songs" => new[] { "GH1", "GH2", "Rest" },
            @"D:\Songs\GH1" => new[] { "Quickplay", "Bonus" },
            _ => Enumerable.Range(0, 40).Select(i => $"{i}").ToArray(),
        }).ToArray();
        Assert.Equal(new[] { @"D:\Songs" }, Places(@"D:\Songs\GH1\Quickplay\A", @"D:\Songs\GH1\Quickplay\B", @"D:\Songs\GH1\Bonus\C", @"D:\Songs\GH2\D"));
        Assert.Equal(new[] { @"D:\Songs\GH1\Quickplay" }, Places(@"D:\Songs\GH1\Quickplay\A", @"D:\Songs\GH1\Quickplay\B"));
        Assert.Equal(new[] { @"D:\Games\X", @"D:\Games\Y" }, Places(@"D:\Games\X\A", @"D:\Games\Y\B")); // forty other games are in there too
        Assert.Equal(new[] { @"D:\X", @"E:\Y" }, Places(@"D:\X\A", @"E:\Y\B"));
        Assert.Equal(new[] { @"D:\" }, Places(@"D:\A"));
        Assert.Empty(Places());
    }

    /// <summary>The game only looks four folders deep, so no song may be deeper than that in the place that is offered.</summary>
    [Fact]
    public void Every_song_can_be_reached_from_one_of_the_places()
    {
        var random = new Random(5);
        for (var round = 0; round < 200; round++)
        {
            var songs = Enumerable.Range(0, 12).Select(i => @"D:\" + string.Concat(Enumerable.Range(0, random.Next(1, 8)).Select(_ => $@"{(char)('a' + random.Next(2))}\")) + $"song{i}").ToList();
            var places = PlaceSearch.PlacesOf(songs, _ => new[] { "a", "b" });
            Assert.All(songs, song => Assert.Contains(places, place => PlaceSearch.IsIn(song, place) && song[place.TrimEnd('\\').Length..].Count(letter => letter == '\\') <= SongSearch.Depth));
        }
    }

    [Fact]
    public async Task The_player_searches_adds_a_folder_and_hears_that_a_restart_is_needed()
    {
        var songs = Song("Music", "One");
        _found.Add(new SongPlace(Path.GetDirectoryName(songs)!, 1, 1));
        var page = NewPage();
        page.Enter();
        await Until(page, () => page.Careers is not null);
        Assert.Equal(new[] { ImportKind.Place, ImportKind.Search, ImportKind.Copied }, page.Lines.Select(line => line.Kind));
        Assert.False(page.CanRemove);

        page.Press(MenuButton.Down, MenuPhase.Press);
        Assert.True(page.Take());
        await Until(page, () => !page.IsSearching);
        Assert.Equal(ImportKind.Found, page.Line.Kind);
        Assert.Contains("Found one folder", page.News);
        Assert.False(page.NeedsRestart);

        Assert.True(page.Take());
        Assert.Equal(new[] { Path.Combine(_pc, "Music").Replace('\\', '/') }, _saved); // the empty one that the mod had made is not needed any more
        Assert.True(page.NeedsRestart);
        Assert.Equal(new[] { ImportKind.Place, ImportKind.Search, ImportKind.Copied }, page.Lines.Select(line => line.Kind));
        await Until(page, () => page.Careers is not null);

        page.Take();
        Assert.Equal(new[] { Path.Combine(_pc, "Music") }, _opened);
        Assert.True(page.Press(MenuButton.Yellow, MenuPhase.Press));
        Assert.Equal(SongsNote.Folder, _saved[^1]);
        Assert.False(page.NeedsRestart);
        Assert.True(Directory.Exists(songs));
    }

    [Fact]
    public async Task A_search_can_be_stopped_with_green_and_stops_when_the_player_leaves()
    {
        _wait = stop => stop.WaitHandle.WaitOne(20000) ;
        var page = NewPage();
        page.Enter();
        foreach (var stop in new Action[] { () => page.Take(), page.Leave })
        {
            while (page.Line.Kind != ImportKind.Search) page.Press(MenuButton.Down, MenuPhase.Press);
            page.Take();
            Assert.True(page.IsSearching);
            stop();
            await Until(page, () => !page.IsSearching);
            Assert.Contains("stopped", page.News);
        }
    }

    [Fact]
    public async Task Nothing_goes_on_when_the_player_leaves_and_the_count_starts_again_when_they_are_back()
    {
        var (started, ended) = (0, 0);
        var page = new ImportPage(SongsNote.Folder, Game, new ImportTools(_saved.Add, (folders, leave) =>
        {
            if (Interlocked.Increment(ref started) == 3) return new(folders.Select(folder => new SongPlace(folder, 1, 1)).ToList(), Array.Empty<CareerCount>());
            leave.WaitHandle.WaitOne(20000);
            Interlocked.Increment(ref ended);
            throw new OperationCanceledException(leave);
        }, (_, stop, leave) =>
        {
            stop.WaitHandle.WaitOne(20000);
            leave.WaitHandle.WaitOne(20000); // still reads what it has found
            throw new OperationCanceledException(leave);
        }, () => Path.GetDirectoryName(Song("Music", "One"))!, _opened.Add));
        page.Enter();
        await Until(page, () => started == 1);
        page.Press(MenuButton.Up, MenuPhase.Press);
        Assert.True(page.Take()); // another folder, so the first count is of no use any more
        await Until(page, () => started == 2 && ended == 1);
        while (page.Line.Kind != ImportKind.Search) page.Press(MenuButton.Down, MenuPhase.Press);
        page.Take();
        Assert.False(page.IsStopping);
        page.Take();
        Assert.True(page.IsStopping);
        page.Leave();
        for (var i = 0; ended < 2 && i < 1000; i++) await Task.Delay(10);
        Assert.Equal((2, 2), (started, ended));
        Assert.Null(page.Careers);

        await Until(page, () => page.Careers is not null && !page.IsSearching); // also when the game opens the page again by itself
        Assert.False(page.IsProblem);
        Assert.Equal(3, started);
    }

    [Fact]
    public async Task What_goes_wrong_on_the_way_is_said_and_the_page_carries_on()
    {
        _wait = _ => throw new IOException("The disk is gone.");
        var page = NewPage();
        page.Press(MenuButton.Down, MenuPhase.Press);
        page.Take();
        await Until(page, () => !page.IsSearching);
        Assert.True(page.IsProblem);
        Assert.Contains("The disk is gone.", page.News);
        Assert.Contains(page.Lines, line => line.Kind == ImportKind.Search);
    }

    [Fact]
    public void A_folder_can_be_copied_in_any_of_the_ways_of_Windows()
    {
        var folder = Path.GetDirectoryName(Song("My Songs", "One"))!;
        var file = Path.Combine(folder, "list.txt");
        File.WriteAllText(file, "");
        foreach (var text in new[] { folder, $"\"{folder}\"", $" {folder}\\ ", new Uri(folder).AbsoluteUri, file })
        {
            _saved.Clear();
            Assert.True(Copy(text), text);
            Assert.Equal(new[] { folder.Replace('\\', '/') }, _saved);
        }

        _saved.Clear();
        Assert.All(new[] { "", "hello", "Songs", $"{folder}\n{folder}", Path.Combine(_pc, "gone"), "http://example.com", new string('x', 5000), "C:\\\0" }, text => Assert.False(Copy(text), text));
        Assert.Empty(_saved);

        bool Copy(string text)
        {
            _copied = text;
            var page = NewPage();
            page.Press(MenuButton.Up, MenuPhase.Press);
            Assert.Equal(ImportKind.Copied, page.Line.Kind);
            var did = page.Take();
            Assert.Equal(!did, page.IsProblem);
            return did;
        }
    }

    [Fact]
    public void The_folder_that_the_mod_made_stays_if_there_are_songs_in_it_and_none_is_added_twice()
    {
        Song("Game", SongsNote.Folder, "One");
        _copied = Path.GetDirectoryName(Song("Other", "Two"))!;
        var page = NewPage();
        page.Press(MenuButton.Up, MenuPhase.Press);
        Assert.True(page.Take());
        Assert.Equal($"{SongsNote.Folder} | {_copied.Replace('\\', '/')}", _saved[^1]);
        while (page.Line.Kind != ImportKind.Copied) page.Press(MenuButton.Down, MenuPhase.Press);
        Assert.False(page.Take());
        Assert.Contains("already", page.News);
        Assert.Single(_saved);
    }

    private ImportPage NewPage() => new(SongsNote.Folder, Game, new ImportTools(_saved.Add,
        (folders, _) => new(folders.Select(folder => new SongPlace(folder, 1, 1)).ToList(), new[] { new CareerCount("Game", 1, 3) }),
        (count, stop, _) =>
        {
            count(1);
            _wait?.Invoke(stop);
            return _found;
        }, () => _copied, _opened.Add));

    private static async Task Until(ImportPage page, Func<bool> isSo)
    {
        for (var i = 0; i < 1000; i++)
        {
            page.Update();
            if (isSo()) return;
            await Task.Delay(10);
        }

        Assert.Fail("It took too long.");
    }

    private string Song(params string[] path)
    {
        var folder = Path.Combine(path.Prepend(_pc).ToArray());
        Directory.CreateDirectory(folder);
        File.WriteAllText(Path.Combine(folder, "song.ini"), "[song]");
        return folder;
    }
}
