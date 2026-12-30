using StageHero.Loader;
using Xunit;

namespace StageHero.Tests;

public class SongsNoteTests
{
    private static readonly BadCopy[] AllGood = Array.Empty<BadCopy>();

    [Fact]
    public void It_says_what_is_there_and_what_is_missing()
    {
        var note = SongsNote.Write(new CareerSongs[] { new("Game I", 3, Array.Empty<string>(), AllGood, 0, Array.Empty<string>(), AllGood), new("Game II", 3, new[] { "One Song" }, AllGood, 0, Array.Empty<string>(), AllGood), new("Game III", 2, new[] { "A", "B" }, AllGood, 0, Array.Empty<string>(), AllGood) });

        Assert.Contains("Game I: all 3 songs. Ready to play!", note);
        Assert.Contains("Game II: 2 of 3 songs", note);
        Assert.Contains("missing: One Song", note);
        Assert.Contains("Game III: 0 of 2 songs", note);
        Assert.DoesNotContain("missing: A", note); // whoever does not have that game needs no list of all its songs
    }

    [Fact]
    public void It_names_songs_that_cannot_be_read()
    {
        var copies = new BadCopy[] { new("A Song", @"C:\Songs\Broken", "Its notes.mid cannot be read."), new("A Song", @"C:\Songs\Fan", "Its notes.chart cannot be read.") };
        var note = SongsNote.Write(new CareerSongs[] { new("Game I", 3, new[] { "Another Song" }, copies, 0, Array.Empty<string>(), AllGood) });

        Assert.Contains("Game I: 1 of 3 songs", note); // two copies of one song
        Assert.Contains(@"cannot be read: A Song, in C:\Songs\Broken: Its notes.mid cannot be read.", note);
        Assert.Contains(@"cannot be read: A Song, in C:\Songs\Fan: Its notes.chart cannot be read.", note);
        Assert.DoesNotContain("missing: A Song", note);
    }
}
