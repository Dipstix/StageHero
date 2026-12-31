using System.Net;
using System.Text;
using StageHero.Careers;
using StageHero.Play;
using StageHero.Updates;
using Xunit;

namespace StageHero.Tests;

public class ReleaseVersionTests
{
    [Fact]
    public void Versions_are_compared_as_numbers()
    {
        var versions = new[] { "0.9.1", "0.10.0", "0.11.0", "0.11.1", "v1.0.0", "1.0.10", "2.0.0" }.Select(text => ReleaseVersion.Read(text)!.Value).ToList();
        for (var i = 0; i < versions.Count; i++)
        {
            for (var j = 0; j < versions.Count; j++) Assert.Equal(i > j, versions[i].IsNewerThan(versions[j]));
        }

        Assert.Equal("1.0.0", versions[4].ToString()); // without the v
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("v")]
    [InlineData("1.2")]
    [InlineData("1.2.3.4")]
    [InlineData("1.2.3-beta")]
    [InlineData("1.2.3\n")]
    [InlineData(" 1.2.3")]
    [InlineData("vv1.2.3")]
    [InlineData("V1.2.3")]
    [InlineData("1.-2.3")]
    [InlineData("1.+2.3")]
    [InlineData("1..3")]
    [InlineData("01.2.3")]
    [InlineData("1.2.999999")]
    [InlineData("99999999999999999999.1.1")]
    [InlineData("١.٢.٣")] // digits, but not ours
    [InlineData("<b>1.2.3</b>")]
    public void Anything_else_is_no_version(string? text) => Assert.Null(ReleaseVersion.Read(text));

    [Fact]
    public void A_huge_text_is_no_version() => Assert.Null(ReleaseVersion.Read(new string('1', 10_000_000)));
}

/// <summary>None of these uses the internet: the connection is always one of our own.</summary>
public class GitHubReleaseTests
{
    [Fact]
    public async Task It_only_takes_the_number()
    {
        var latest = await Ask(@"{""url"":""https://example.com"",""tag_name"":""v0.12.0"",""name"":""Press here"",""body"":""tag_name: v9.9.9"",""assets"":[{""tag_name"":""v8.8.8""}]}");
        Assert.Equal(new ReleaseVersion(0, 12, 0), latest);
    }

    [Fact]
    public async Task The_question_says_nothing_about_the_player()
    {
        HttpRequestMessage? asked = null;
        await Ask(@"{""tag_name"":""v0.12.0""}", see: question => asked = question);
        Assert.Equal((HttpMethod.Get, "https://api.github.com/repos/Dipstix/StageHero/releases/latest"), (asked!.Method, asked.RequestUri!.AbsoluteUri));
        var header = Assert.Single(asked.Headers);
        Assert.Equal(("User-Agent", "StageHero"), (header.Key, Assert.Single(header.Value)));
        Assert.Null(asked.Content);

        using var connection = GitHubRelease.Connection();
        Assert.False(connection.UseCookies);
        Assert.False(connection.AllowAutoRedirect);
        Assert.Null(connection.Credentials);
        Assert.Null(connection.ActivityHeadersPropagator);
    }

    [Theory]
    [InlineData("")]
    [InlineData("hello")]
    [InlineData("null")]
    [InlineData("[]")]
    [InlineData("{}")]
    [InlineData(@"{""tag_name"":12}")]
    [InlineData(@"{""tag_name"":null}")]
    [InlineData(@"{""tag_name"":""latest""}")]
    [InlineData(@"{""tag_name"":""v0.12.0""} and more")]
    [InlineData(@"{""tag_name"":""v0.12.0"" ")]
    public async Task A_strange_answer_is_no_answer(string text) => await Assert.ThrowsAnyAsync<Exception>(() => Ask(text));

    [Theory]
    [InlineData(HttpStatusCode.NotFound)]
    [InlineData(HttpStatusCode.Forbidden)] // asked too often
    [InlineData(HttpStatusCode.Moved)]
    [InlineData(HttpStatusCode.InternalServerError)]
    public async Task Only_a_good_answer_counts(HttpStatusCode status) => await Assert.ThrowsAsync<InvalidDataException>(() => Ask(@"{""tag_name"":""v0.12.0""}", status));

    [Fact]
    public async Task It_does_not_read_a_huge_answer()
    {
        var endless = new Endless();
        await Assert.ThrowsAsync<InvalidDataException>(() => GitHubRelease.Ask(new Fake((_, _) => Task.FromResult(new HttpResponseMessage { Content = new StreamContent(endless) })), GitHubRelease.Patience, default));
        Assert.InRange(endless.Given, GitHubRelease.MostBytes, GitHubRelease.MostBytes + 1);
    }

    [Fact]
    public async Task It_does_not_wait_for_long()
    {
        var silent = new Fake(async (_, stop) =>
        {
            await Task.Delay(Timeout.Infinite, stop);
            return new HttpResponseMessage();
        });
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => GitHubRelease.Ask(silent, TimeSpan.FromMilliseconds(20), default));
    }

    private static Task<ReleaseVersion> Ask(string answer, HttpStatusCode status = HttpStatusCode.OK, Action<HttpRequestMessage>? see = null) => GitHubRelease.Ask(new Fake((question, _) =>
    {
        see?.Invoke(question);
        return Task.FromResult(new HttpResponseMessage(status) { Content = new StringContent(answer, Encoding.UTF8, "application/json") });
    }), GitHubRelease.Patience, default);

    private sealed class Fake : HttpMessageHandler
    {
        private readonly Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>> _answer;

        public Fake(Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>> answer) => _answer = answer;

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) => _answer(request, cancellationToken);
    }

    private sealed class Endless : MemoryStream
    {
        public int Given { get; private set; }

        public override ValueTask<int> ReadAsync(Memory<byte> buffer, CancellationToken cancellationToken = default)
        {
            var count = Math.Min(buffer.Length, 10_000);
            buffer.Span[..count].Fill((byte)' ');
            Given += count;
            return new ValueTask<int>(count);
        }
    }
}

[Collection(Alone.Name)]
public sealed class UpdateKeeperTests : IDisposable
{
    private static readonly DateTimeOffset Noon = new(2030, 1, 1, 12, 0, 0, TimeSpan.Zero);

    private readonly string _folder = Path.Combine(Path.GetTempPath(), $"StageHero-{Guid.NewGuid():N}");
    private readonly Messages _notice = new();
    private readonly List<string> _log = new(), _errors = new(), _opened = new();
    private DateTimeOffset _now = Noon;
    private int _asked;
    private bool _isOn = true;

    private string FilePath => Path.Combine(_folder, UpdateBook.FileName);

    public void Dispose()
    {
        if (Directory.Exists(_folder)) Directory.Delete(_folder, recursive: true);
    }

    [Fact]
    public void It_tells_about_a_newer_version()
    {
        Assert.Equal("Stage Hero 0.12.0 is out. You have 0.11.0.", Started("0.12.0").LineBeside(""));
        Assert.Equal("", _notice.Text); // it is only on the first page
    }

    [Theory]
    [InlineData("0.11.0")]
    [InlineData("0.10.0")]
    [InlineData("0.9.1")]
    public void It_says_nothing_about_the_same_or_an_older_one(string latest)
    {
        var keeper = Started(latest);
        Assert.Null(keeper.LineBeside(""));
        Assert.False(keeper.Enter(""));
        Assert.Null(keeper.Page);
    }

    [Fact]
    public void Other_news_goes_first()
    {
        var keeper = Started("0.12.0");
        Assert.Null(keeper.LineBeside("The bosses paid up."));
        Assert.False(keeper.Enter("The bosses paid up.")); // the player cannot see what the button is for
        Assert.NotNull(keeper.LineBeside(""));
        Assert.True(keeper.Enter(""));
    }

    [Fact]
    public void GitHub_is_asked_once_a_day_and_its_answer_stays()
    {
        Started("0.12.0");
        _now = Noon.AddHours(23.9);
        Assert.NotNull(Started("0.13.0").LineBeside(""));
        Assert.Equal(1, _asked);

        _now = Noon.AddHours(24);
        Assert.Contains("0.13.0", Started("0.13.0").LineBeside(""));
        Assert.Equal(2, _asked);
    }

    [Fact]
    public void A_release_that_is_taken_back_is_forgotten()
    {
        Started("0.12.0");
        _now = Noon.AddDays(1);
        Assert.Null(Started("0.11.0").LineBeside(""));
    }

    [Fact]
    public void One_that_fails_is_silent_and_tried_again_the_next_day()
    {
        Assert.Null(Started(null).LineBeside(""));
        Assert.Null(Started("0.12.0").LineBeside(""));
        Assert.Equal((1, ""), (_asked, _notice.Text));
        Assert.Equal("Could not find out whether there is a newer Stage Hero (HttpRequestException). It is tried again another day.", _log[0]);
        Assert.Empty(_errors);

        _now = Noon.AddDays(1);
        Assert.NotNull(Started("0.12.0").LineBeside(""));
        _now = Noon.AddDays(2);
        Assert.NotNull(Started(null).LineBeside("")); // what is known stays known
    }

    [Fact]
    public void A_clock_that_was_turned_back_does_not_stop_it_for_years()
    {
        _now = Noon.AddYears(30);
        Started("0.11.0");
        _now = Noon;
        Assert.NotNull(Started("0.12.0").LineBeside(""));
        Started("0.12.0");
        Assert.Equal(2, _asked);
    }

    [Theory]
    [InlineData("")]
    [InlineData("{")]
    [InlineData("null")]
    [InlineData(@"{""Version"":1,""Checked"":""yesterday""}")]
    [InlineData(@"{""Version"":1}")]
    [InlineData(@"{""Version"":99,""Checked"":""2030-01-01T11:00:00+00:00""}")]
    [InlineData(@"{""Version"":1,""Checked"":""2029-01-01T11:00:00+00:00"",""Latest"":""see example.com"",""Dismissed"":""all""}")]
    public void A_broken_file_counts_as_none(string text)
    {
        Directory.CreateDirectory(_folder);
        File.WriteAllText(FilePath, text);
        Assert.Contains("0.12.0", Started("0.12.0").LineBeside(""));
        Started("0.12.0");
        Assert.Equal((1, ""), (_asked, _notice.Text)); // and the new one works
    }

    [Fact]
    public void What_is_in_the_file_is_never_shown_as_it_is()
    {
        Directory.CreateDirectory(_folder);
        File.WriteAllText(FilePath, @"{""Version"":1,""Checked"":""2030-01-01T11:00:00+00:00"",""Latest"":""9.9.9 at example.com""}");
        Assert.Null(Started("0.12.0").LineBeside(""));
        Assert.Equal(0, _asked);
    }

    [Fact]
    public void Nothing_is_asked_if_that_cannot_be_remembered()
    {
        File.WriteAllText(_folder, ""); // a file where the folder should be
        try
        {
            Assert.Null(Started("0.12.0").LineBeside(""));
            Assert.Equal((0, ""), (_asked, _notice.Text));
        }
        finally { File.Delete(_folder); }
    }

    [Fact]
    public void It_waits_until_the_game_has_started_and_never_asks_during_a_song()
    {
        var keeper = Keeper("0.12.0");
        keeper.Update(isIdle: false, songIsOn: false);
        keeper.Update(isIdle: true, songIsOn: true);
        Thread.Sleep(50);
        Assert.Equal(0, _asked);
        Assert.False(File.Exists(FilePath));
        Finish(keeper);
        Assert.Equal(1, _asked);
    }

    [Fact]
    public void A_song_stops_the_question()
    {
        var asked = new ManualResetEventSlim();
        var keeper = Keeper(async stop =>
        {
            asked.Set();
            await Task.Delay(Timeout.Infinite, stop);
            return default;
        });
        keeper.Update(isIdle: true, songIsOn: false);
        Assert.True(asked.Wait(10_000));
        Assert.Null(keeper.LineBeside("")); // the page does not wait for it
        Finish(keeper, songIsOn: true);
        Assert.Contains("(TaskCanceledException)", Assert.Single(_log));
    }

    [Fact]
    public void Red_only_hides_it_until_the_next_start()
    {
        var keeper = Started("0.12.0");
        Assert.True(keeper.Enter(""));
        Assert.Null(keeper.LineBeside("")); // the player has seen it and gone back
        Assert.NotNull(Started("0.12.0").LineBeside(""));
    }

    [Fact]
    public void Each_site_opens_our_own_page()
    {
        foreach (var hasCampaigns in new[] { false, true })
        {
            _opened.Clear();
            var keeper = Started("0.12.0", hasCampaigns);
            keeper.Enter("");
            foreach (var site in new[] { "Nexus Mods", "Thunderstore", "GitHub" })
            {
                Assert.Equal(site, keeper.Page!.Line.Title);
                Assert.Equal(ModPage.Updates, keeper.Take());
                Assert.Equal($"{site} is open in your browser.", _notice.Text);
                keeper.Page.Press(MenuButton.Down, MenuPhase.Press);
            }

            Assert.Equal(new[]
            {
                "https://www.nexusmods.com/stagetour/mods/33",
                hasCampaigns ? "https://thunderstore.io/c/stage-tour/p/Stix/Stage_Hero_Own_Songs/" : "https://thunderstore.io/c/stage-tour/p/Stix/Stage_Hero/",
                "https://github.com/Dipstix/StageHero/releases/latest",
            }, _opened);
        }
    }

    [Fact]
    public void Without_a_browser_the_player_hears_where_the_address_is()
    {
        var keeper = Started("0.12.0", open: _ => throw new InvalidOperationException());
        keeper.Enter("");
        Assert.Equal(ModPage.Updates, keeper.Take());
        Assert.Equal(UpdateTexts.NoBrowser, _notice.Text);
        Assert.Single(_errors);
    }

    [Fact]
    public void A_dismissed_version_stays_quiet_until_an_even_newer_one()
    {
        var keeper = Started("0.12.0");
        Choose(keeper, UpdateChoice.NotThisVersion);
        Assert.Equal("You will not hear about 0.12.0 again.", _notice.Text);
        Assert.Empty(_opened);
        _now = Noon.AddDays(1);
        Assert.Null(Started("0.12.0").LineBeside(""));
        _now = Noon.AddDays(2);
        Assert.Contains("0.12.1", Started("0.12.1").LineBeside(""));
    }

    [Fact]
    public void Off_for_good_means_that_nothing_is_asked()
    {
        Choose(Started("0.12.0"), UpdateChoice.Never);
        Assert.False(_isOn);
        Assert.Contains(@"set Check = true in BepInEx\config\com.stagehero.mod.cfg", _notice.Text);

        _now = Noon.AddDays(5);
        var file = File.ReadAllText(FilePath);
        var keeper = Keeper("0.13.0");
        for (var i = 0; i < 5; i++) keeper.Update(isIdle: true, songIsOn: false);
        Thread.Sleep(50);
        Assert.Equal((1, file), (_asked, File.ReadAllText(FilePath)));
        Assert.Null(keeper.LineBeside(""));

        _isOn = true; // the player has changed their mind
        Assert.Contains("0.13.0", Started("0.13.0").LineBeside(""));
    }

    [Fact]
    public void The_strum_bar_goes_round_the_page()
    {
        var page = new UpdatePage(new ReleaseVersion(0, 12, 0), hasCampaigns: false);
        Assert.Equal(new[] { "Nexus Mods", "Thunderstore", "GitHub", "Not this version", "Never tell me again" }, page.Lines.Select(line => line.Title));
        Assert.True(page.Press(MenuButton.Up, MenuPhase.Press));
        Assert.Equal(UpdateChoice.Never, page.Line.Choice);
        Assert.False(page.Press(MenuButton.Down, MenuPhase.Repeat)); // holding it stops at the end
        Assert.True(page.Press(MenuButton.Down, MenuPhase.Press));
        Assert.Equal(0, page.Selected);
        Assert.False(page.Press(MenuButton.Orange, MenuPhase.Press));
    }

    [Fact]
    public void The_buttons_do_what_they_do_on_every_page()
    {
        var page = new MenuPage(IsOpen: true, ModPage.Updates);
        Assert.Equal((MenuStep.TakeInUpdates, MenuStep.MoveInUpdates, MenuStep.BackToStart),
            (page.StepFor(0, MenuButton.Green, MenuPhase.Press), page.StepFor(0, MenuButton.Down, MenuPhase.Press), page.StepFor(0, MenuButton.Red, MenuPhase.Press)));
        Assert.Equal(MenuStep.MoveInUpdates, page.StepFor(0, MenuButton.Green, MenuPhase.Hold));
    }

    /// <summary>What the player has after a start of the game.</summary>
    /// <param name="latest">What GitHub would say, or null if there is no internet.</param>
    private UpdateKeeper Started(string? latest, bool hasCampaigns = false, Action<string>? open = null)
    {
        var keeper = Keeper(latest, hasCampaigns, open);
        Finish(keeper);
        return keeper;
    }

    private UpdateKeeper Keeper(string? latest, bool hasCampaigns = false, Action<string>? open = null) =>
        Keeper(_ => latest is null ? throw new HttpRequestException() : Task.FromResult(ReleaseVersion.Read(latest)!.Value), hasCampaigns, open);

    private UpdateKeeper Keeper(Func<CancellationToken, Task<ReleaseVersion>> ask, bool hasCampaigns = false, Action<string>? open = null) =>
        new("0.11.0", hasCampaigns, _folder, new UpdateSetting(() => _isOn, () => _isOn = false), stop =>
        {
            Interlocked.Increment(ref _asked);
            return ask(stop);
        }, open ?? _opened.Add, _notice, _log.Add, _errors.Add, () => _now);

    /// <summary>Lets it work until it has written its line in the log.</summary>
    private void Finish(UpdateKeeper keeper, bool songIsOn = false)
    {
        var before = _log.Count;
        var isDone = SpinWait.SpinUntil(() =>
        {
            keeper.Update(isIdle: true, songIsOn);
            return _log.Count > before;
        }, 10_000);
        Assert.True(isDone);
    }

    private static void Choose(UpdateKeeper keeper, UpdateChoice choice)
    {
        Assert.True(keeper.Enter(""));
        while (keeper.Page!.Line.Choice != choice) keeper.Page.Press(MenuButton.Down, MenuPhase.Press);
        Assert.Equal(ModPage.Start, keeper.Take());
    }

    private sealed class Messages : INotice
    {
        public string Text { get; private set; } = "";

        public void Show(string text, Tone tone, double seconds = 6) => Text = text;

        public void Clear() => Text = "";
    }
}
