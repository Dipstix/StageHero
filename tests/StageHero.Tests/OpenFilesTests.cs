using StageHero.Loader;
using Xunit;

namespace StageHero.Tests;

public class OpenFilesTests
{
    private static readonly IReadOnlyDictionary<Recording, IReadOnlyList<string>> Song = new Dictionary<Recording, IReadOnlyList<string>>
    {
        [Recording.Backing] = new[] { "song" },
        [Recording.Drums] = new[] { "drums_1", "drums_2" },
        [Recording.Crowd] = new[] { "crowd" },
    };

    [Fact]
    public void A_good_song_keeps_all_its_files()
    {
        var open = OpenFiles.Of(Song, file => file == "drums_2" ? 900u : 800u);
        Assert.Equal(new[] { "song", "drums_1", "drums_2", "crowd" }, open.Files.Values.SelectMany(files => files));
        Assert.Equal((900u, 0), (open.Length, open.LeftOut.Count));
    }

    [Fact]
    public void A_song_plays_without_a_file_that_is_no_good()
    {
        var open = OpenFiles.Of(Song, file => file is "crowd" or "drums_1" ? throw new InvalidOperationException("error 19") : 800u);
        Assert.Equal(new[] { Recording.Backing, Recording.Drums }, open.Files.Keys);
        Assert.Equal("drums_2", Assert.Single(open.Files[Recording.Drums]));
        Assert.Equal(new[] { ("drums_1", "error 19"), ("crowd", "error 19") }, open.LeftOut);
    }

    [Fact]
    public void A_song_without_any_good_file_says_why()
    {
        Assert.Contains("error 19", Assert.Throws<InvalidOperationException>(() => OpenFiles.Of(Song, _ => throw new InvalidOperationException("error 19"))).Message);
        Assert.Throws<InvalidOperationException>(() => OpenFiles.Of(new Dictionary<Recording, IReadOnlyList<string>>(), _ => 1));
    }
}
