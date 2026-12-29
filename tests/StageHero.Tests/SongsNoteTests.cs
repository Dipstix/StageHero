using StageHero.Loader;
using Xunit;

namespace StageHero.Tests;

public class SongsNoteTests
{
    [Fact]
    public void It_says_what_is_there_and_what_is_missing()
    {
        var note = SongsNote.Write(new CareerSongs[] { new("Game I", 3, Array.Empty<string>()), new("Game II", 3, new[] { "One Song" }), new("Game III", 2, new[] { "A", "B" }) }, 0, Array.Empty<string>());

        Assert.Contains("Game I: all 3 songs. Ready to play!", note);
        Assert.Contains("Game II: 2 of 3 songs", note);
        Assert.Contains("missing: One Song", note);
        Assert.Contains("Game III: 0 of 2 songs", note);
        Assert.DoesNotContain("missing: A", note); // whoever does not have that game needs no list of all its songs
    }

    [Fact]
    public void It_names_songs_that_cannot_be_read()
    {
        var note = SongsNote.Write(new CareerSongs[] { new("Game I", 3, Array.Empty<string>()) }, 4, new[] { @"C:\Songs\Broken: Its notes.mid is damaged." });

        Assert.Contains(@"C:\Songs\Broken: Its notes.mid is damaged.", note);
        Assert.Contains("4 folders have a notes.chart", note);
    }
}
