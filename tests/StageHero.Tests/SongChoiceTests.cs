using StageHero.Careers;
using StageHero.Loader;
using StageHero.Songs;
using Xunit;

namespace StageHero.Tests;

/// <summary>The player has every song of the first game as a chart that was made up here, and more copies of the first one.</summary>
public sealed class SongChoiceTests : IDisposable
{
    private const string Whole = "[EasySingle]\n{\n0 = N 0 0\n}\n[MediumSingle]\n{\n0 = N 0 0\n}\n[HardSingle]\n{\n0 = N 0 0\n}\n[ExpertSingle]\n{\n0 = N 0 0\n}";
    private const string OnlyExpert = "[ExpertSingle]\n{\n0 = N 0 0\n}";

    private static readonly GhCareer Career = GhCareer.All[0];
    private static readonly (string Title, string Artist)[] Known = GhSetlists.Gh1.Tiers.SelectMany(tier => tier.Songs).ToArray();

    private readonly string _folder = Path.Combine(Path.GetTempPath(), $"StageHero-{Guid.NewGuid():N}");

    public SongChoiceTests()
    {
        foreach (var (song, i) in Known.Select((song, i) => (song, i)).Skip(1)) Add($"game/{i}", song, ("notes.chart", Whole));
    }

    public void Dispose() => Directory.Delete(_folder, true);

    [Fact]
    public void A_chart_that_is_only_for_expert_does_not_switch_a_career_off()
    {
        Add("game/0", Known[0], ("notes.chart", Whole));
        Add("a fan chart", Known[0], ("notes.chart", OnlyExpert));

        var choice = Choose();

        Assert.Equal(Known.Length, choice.Songs.Count);
        Assert.Equal((InFolder("game/0"), "stagehero_gh1_1.1"), (Path.GetDirectoryName(choice.Songs[0].Folder.Recordings[Recording.Backing]), choice.Tiers![0].Songs[0]));
        Assert.Equal((InFolder("a fan chart"), "Its notes.chart has no guitar part for every difficulty."), (Assert.Single(choice.BadCopies).Path, choice.BadCopies[0].Error));
        Assert.Empty(choice.Unreadable);
        Assert.Empty(choice.Missing);
    }

    [Fact]
    public void Without_a_good_copy_it_says_what_is_wrong_with_each()
    {
        Add("one", Known[0], ("notes.chart", OnlyExpert));
        Add("two", Known[0], ("notes.mid", "not a song"));
        Add("a fan chart", Known[1], ("notes.chart", OnlyExpert)); // this one has a good copy

        var choice = Choose();

        Assert.Null(choice.Tiers);
        Assert.Equal((Known[0].Title, 0), (Assert.Single(choice.Missing), choice.NotThere.Count));
        Assert.Equal(new[] { $"{InFolder("one")}: Its notes.chart has no guitar part for every difficulty.", $"{InFolder("two")}: Its notes.mid cannot be read. This is not a MIDI file." }, choice.Unreadable.Select(copy => copy.ToString()).OrderBy(text => text));
    }

    [Fact]
    public void Nothing_is_read_if_a_song_is_not_there_at_all()
    {
        Add("a fan chart", Known[1], ("notes.chart", OnlyExpert));

        var choice = Choose();

        Assert.Equal(Known[0].Title, Assert.Single(choice.NotThere));
        Assert.Empty(choice.BadCopies);
    }

    [Theory]
    [InlineData("not a song", Whole, true)]
    [InlineData("not a song", OnlyExpert, false)]
    public void A_broken_midi_file_does_not_hide_a_good_chart_in_the_same_folder(string midi, string chart, bool isGood)
    {
        Add("both", Known[0], ("notes.mid", midi), ("notes.chart", chart));

        var choice = Choose();

        Assert.Equal(isGood, choice.Tiers is not null);
        if (isGood) Assert.Single(choice.Songs[0].Folder.ReadChart().Lead!.Levels[0]); // also when it is played
        else Assert.Equal("Its notes.mid cannot be read. This is not a MIDI file. Its notes.chart has no guitar part for every difficulty.", Assert.Single(choice.Unreadable).Error);
    }

    private SongChoice Choose() => SongChoice.For(Career, SongSearch.In(_folder, warning => Assert.Fail(warning)));

    private string InFolder(string name) => Path.Combine(_folder, name.Replace('/', Path.DirectorySeparatorChar));

    private void Add(string name, (string Title, string Artist) song, params (string Name, string Text)[] files)
    {
        var folder = Directory.CreateDirectory(InFolder(name)).FullName;
        foreach (var (file, text) in files.Append(("song.ini", $"[song]\nname = {song.Title}\nartist = {song.Artist}")).Append(("song.ogg", ""))) File.WriteAllText(Path.Combine(folder, file), text);
    }
}
