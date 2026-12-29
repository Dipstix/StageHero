using System.Globalization;
using System.Text.RegularExpressions;
using StageHero.Songs;
using Xunit;

namespace StageHero.Tests;

public class SongTests
{
    [Fact]
    public void The_log_does_not_name_the_account_of_the_player()
    {
        const string home = "C:\\Users\\Someone";
        Assert.Equal("Saved in %USERPROFILE%\\AppData\\career.json, %USERPROFILE%/x and {\"%USERPROFILE%\\\\y\"}", HomeFolder.Hide("Saved in c:\\users\\someone\\AppData\\career.json, C:/Users/Someone/x and {\"C:\\\\Users\\\\Someone\\\\y\"}", home + "\\"));
        Assert.Equal("C:\\Games", HomeFolder.Hide("C:\\Games", "C:\\"));
        Assert.Equal("C:\\Games", HomeFolder.Hide("C:\\Games", ""));
    }

    [Fact]
    public void Songs_are_sorted_by_the_chosen_difficulty()
    {
        var songs = new[] { Make("a", hard: 3, expert: 1), Make("b", hard: 1, expert: 3), Make("c", hard: 2, expert: 2) };

        Assert.Equal("b c a", Ids(SongOrder.EasiestFirst(songs, Level.Hard)));
        Assert.Equal("a c b", Ids(SongOrder.EasiestFirst(songs, Level.Expert)));
    }

    [Fact]
    public void Songs_that_cannot_be_played_at_the_difficulty_are_left_out()
    {
        var songs = new[] { Make("a", hard: null), Make("b", hard: 1), Make("c", hard: float.NaN), Make("d", hard: 0) };

        Assert.Equal("d b", Ids(SongOrder.EasiestFirst(songs, Level.Hard)));
    }

    [Fact]
    public void Equal_ratings_are_sorted_by_title_and_then_id()
    {
        var songs = new[] { Make("1", title: "Beta", hard: 1), Make("3", title: "Alpha", hard: 1), Make("2", title: "alpha", hard: 1) };

        Assert.Equal("2 3 1", Ids(SongOrder.EasiestFirst(songs, Level.Hard)));
        Assert.Equal("2 3 1", Ids(SongOrder.EasiestFirst(songs.Reverse(), Level.Hard)));
    }

    [Theory]
    [InlineData(Level.Easy, 1f)]
    [InlineData(Level.Medium, 2f)]
    [InlineData(Level.Hard, 3f)]
    [InlineData(Level.Expert, 4f)]
    public void Each_difficulty_has_its_own_rating(Level level, float rating) =>
        Assert.Equal(rating, new Song("a", "A", "B", 60, 1, 2, 3, 4).Rating(level));

    [Theory]
    [InlineData(1f, 2f, null)]
    [InlineData(null, 2f, null)] // one song without a guitar part is fine
    [InlineData(0f, 0f, "no two songs have different ratings on ")] // what a misread rating looked like in the real game
    [InlineData(1f, -1f, "'b' is rated -1 on ")]
    [InlineData(1f, 101f, "'b' is rated 101 on ")]
    [InlineData(1f, float.NaN, "'b' is rated NaN on ")]
    public void Misread_ratings_are_noticed_at_any_difficulty(float? first, float? second, string? problem)
    {
        foreach (var level in Enum.GetValues<Level>())
        {
            float? At(Level at, float? rating, float other) => at == level ? rating : other;
            Song With(string id, float? rating, float other) => new(id, id, "Artist", 200, At(Level.Easy, rating, other), At(Level.Medium, rating, other), At(Level.Hard, rating, other), At(Level.Expert, rating, other));

            Assert.Equal(problem is null ? null : problem + level, SongOrder.FindMisreading(new[] { With("a", first, 5), With("b", second, 6) }, Level.Hard));
        }
    }

    [Fact]
    public void Only_the_difficulty_being_sorted_by_must_have_ratings()
    {
        var songs = new[] { Make("a", hard: 1), Make("b", hard: 2) };

        Assert.Null(SongOrder.FindMisreading(songs, Level.Hard));
        Assert.Equal("no two songs have different ratings on Expert", SongOrder.FindMisreading(songs, Level.Expert));
    }

    [Theory]
    [InlineData(Level.Hard, "1 Easy one 1.00|2 Middle 2.00|3 Tough 3.00")]
    [InlineData(Level.Expert, "1 Tough 4.00|2 Easy one 5.00|3 Expert only 6.00|4 Middle 7.00")]
    public void The_page_lists_the_playable_songs_in_order(Level level, string expected)
    {
        var songs = new[]
        {
            Make("a", title: "Tough", hard: 3, expert: 4), Make("b", title: "Expert only", hard: null, expert: 6),
            Make("c", title: "Easy one", hard: 1, expert: 5), Make("d", title: "Middle", hard: 2, expert: 7),
        };

        var page = SongListPage.Format(songs, level, "");

        var rows = Regex.Matches(page, "<tr><td>(.*?)</td><td>(.*?)</td>.*<td class=\"sorted\">(.*?)</td>").Select(row => $"{row.Groups[1]} {row.Groups[2]} {row.Groups[3]}");
        Assert.Equal(expected, string.Join('|', rows));
        Assert.Contains("<th>#</th><th>Song</th><th>Artist</th><th>Length</th><th>Easy</th><th>Medium</th><th>Hard</th><th>Expert</th>", page);
        Assert.Contains($"Sorted by the <b>{level}</b> column", page);
        Assert.Contains($"<p>{expected.Split('|').Length} songs.", page);
    }

    [Fact]
    public void The_page_survives_symbols_and_other_languages()
    {
        var before = CultureInfo.CurrentCulture;
        CultureInfo.CurrentCulture = new CultureInfo("de-DE"); // writes 1,5 for one and a half
        try
        {
            var page = SongListPage.Format(new[] { new Song("x1", "<i>Rock & \"Roll\"", "Æon", 3725.9, null, 1.5f, 2.345f, 4) }, Level.Hard, "From <here>.");

            Assert.Contains("<tr><td>1</td><td>&lt;i&gt;Rock &amp; &quot;Roll&quot;</td><td>&#198;on</td><td>62:05</td><td></td><td>1.50</td><td class=\"sorted\">2.35</td><td>4.00</td></tr>", page);
            Assert.Contains("From &lt;here&gt;.", page);
            Assert.Contains("<meta charset=\"utf-8\">", page); // without it, browsers garble titles in other alphabets
        }
        finally { CultureInfo.CurrentCulture = before; }
    }

    private static Song Make(string id, float? hard, float? expert = null, string title = "Same") => new(id, title, "Artist", 200, null, null, hard, expert);

    private static string Ids(IEnumerable<Song> songs) => string.Join(' ', songs.Select(song => song.Id));

    [Theory]
    [InlineData("custom_0a1b2c3d4e5f6071", true)]
    [InlineData("stagehero_gh3_1.1", true)]
    [InlineData("oliviarodrigo_balladofahomeschooledgirl", false)]
    public void Songs_that_were_added_to_the_game_are_recognised(string id, bool isCustom) => Assert.Equal(isCustom, Song.IsCustom(id));
}
