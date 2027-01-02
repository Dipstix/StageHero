using System.Text;
using StageHero.Careers;
using StageHero.Loader;
using StageHero.Songs;
using Xunit;

namespace StageHero.Tests;

/// <summary>The player has the songs of a game as charts that were made up here, and more copies of some.</summary>
public sealed class SongCopiesTests : IDisposable
{
    private const string Power = "\n0 = S 2 96";
    private const string Whole = "[EasySingle]\n{\n0 = N 0 0\n}\n[MediumSingle]\n{\n0 = N 0 0\n}\n[HardSingle]\n{\n0 = N 0 0\n}\n[ExpertSingle]\n{\n0 = N 0 0" + Power + "\n}";
    private const string WithBoss = Whole + "\n[EasyDoubleRhythm]\n{\n0 = N 0 0\n}\n[MediumDoubleRhythm]\n{\n0 = N 0 0\n}\n[HardDoubleRhythm]\n{\n0 = N 0 0\n}\n[ExpertDoubleRhythm]\n{\n0 = N 0 0\n}";
    private const string OnlyExpert = "[ExpertSingle]\n{\n0 = N 0 0\n}";

    private static readonly (string Title, string Artist)[] Known = SongsOf(GhSetlists.Gh1);

    private readonly string _folder = Path.Combine(Path.GetTempPath(), $"StageHero-{Guid.NewGuid():N}");

    public void Dispose() => Directory.Delete(_folder, true);

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(2)]
    public void A_copy_without_the_part_of_the_boss_is_not_for_a_battle(int boss)
    {
        var titles = GhSetlists.Gh3.Tiers.Where(tier => tier.Boss is not null).Select(tier => tier.Boss![0]).ToList();
        AddAll(GhSetlists.Gh3, except: titles[boss]);
        Add("a longer version", (titles[boss], ""), ("notes.chart", Whole));
        Add("bosses/not on easy", (titles[boss], ""), ("notes.chart", WithBoss.Replace("[EasyDoubleRhythm]", "[EasyDoubleGuitar]")));

        var without = Choose(2);
        Add("bosses/good", (titles[boss], ""), ("notes.chart", WithBoss));
        var with = Choose(2);

        Assert.Equal(new[] { "Its notes.chart has no part for the boss on every difficulty." }, without.Unreadable.Select(copy => copy.Error).Distinct());
        Assert.Equal((2, titles[boss]), (without.Unreadable.Count, Assert.Single(without.Missing)));
        Assert.All(with.Songs.Where(song => song.Folder.Id.EndsWith("boss")), song => Assert.True(song.Chart.Second!.HasEveryLevel));
        Assert.Equal(GhSetlists.Gh3.SongCount, with.Songs.Count);
    }

    [Theory]
    [InlineData("DoubleRhythm", "Expert", false)] // the bass is only for Expert, so the boss needs the other
    [InlineData("DoubleRhythm", "Easy Medium Hard Expert", false)]
    [InlineData("DoubleGuitar", "Easy Medium Hard Expert", true)] // no rhythm guitar
    public void The_boss_plays_the_rhythm_guitar_if_there_is_one(string rhythm, string bassLevels, bool isBass)
    {
        var bass = string.Concat(bassLevels.Split(' ').Select(level => $"\n[{level}DoubleBass]\n{{\n0 = N 0 0\n}}"));
        AddAll(GhSetlists.Gh3, bossChart: WithBoss.Replace("DoubleRhythm", rhythm) + bass);

        var copies = Choose(2);

        var bosses = copies.Songs.Where(song => song.Folder.Id.EndsWith("boss")).ToList();
        Assert.Equal(3, bosses.Count);
        Assert.All(bosses, song => Assert.Equal(isBass, song.Folder.ReadChart().SecondIsBass)); // also when it is played
    }

    [Fact]
    public void A_boss_song_without_phrases_for_attacks_is_not_for_a_battle()
    {
        AddAll(GhSetlists.Gh3, bossChart: WithBoss.Replace(Power, ""));

        var copies = Choose(2);

        Assert.Null(copies.Tiers);
        Assert.Equal("Its notes.chart has no Stage Power phrases, and without those nobody can win a battle.", Assert.Single(copies.Unreadable.Select(copy => copy.Error).Distinct()));
        Assert.Equal(3, copies.Unreadable.Count);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void The_note_says_what_the_longer_version_lacks(bool isCommonBroken)
    {
        var (longer, shorter) = (SongsOf(GhSetlists.Gh2), SongsOf(GhSetlists.Gh2OnPlayStation));
        var only = longer.Except(shorter).First();
        var common = longer.First(shorter.Contains);
        AddAll(GhSetlists.Gh2, except: only.Title);
        if (isCommonBroken)
        {
            Add("only", only, ("notes.mid", "not a song"));
            Directory.Delete(FolderOf(common.Title), true);
            Add("common", common, ("notes.mid", "not a song"));
        }

        var note = SongsNote.Write(new[] { Choose(1).ForNote("Game II") });

        if (isCommonBroken)
        {
            Assert.Contains("Game II: 39 of 40 songs", note);
            Assert.Contains($"cannot be read: {common.Title}, in {InFolder("common")}", note);
            Assert.Contains($"For all 48 songs: {only.Title} cannot be read, in {InFolder("only")}", note);
        }
        else
        {
            Assert.Contains("Game II: all 40 songs. Ready to play!", note);
            Assert.Contains($"For all 48 songs, missing: {only.Title}", note);
        }
    }

    [Fact]
    public void A_bad_copy_for_the_longer_version_leaves_the_shorter_one_and_the_player_hears_of_it()
    {
        var (longer, shorter) = (GhSetlists.Gh2, GhSetlists.Gh2OnPlayStation);
        var (only, artist) = SongsOf(longer).First(song => !SongsOf(shorter).Contains(song));
        AddAll(longer, except: only);
        Add("broken", (only, artist), ("notes.mid", "not a song"));

        var copies = Choose(1);
        var note = SongsNote.Write(new[] { copies.ForNote("Game II") });

        Assert.Equal((shorter.Code, shorter.SongCount), (copies.Version.Code, copies.Songs.Count));
        Assert.Equal(only, Assert.Single(copies.ForLonger));
        Assert.Contains("Game II: all 40 songs. Ready to play!", note);
        Assert.Contains($"For all 48 songs: {only} cannot be read, in {InFolder("broken")}: Its notes.mid cannot be read. This is not a MIDI file.", note);
    }

    [Theory]
    [InlineData("\uFFFE")]
    [InlineData("\uFFFF\uFDD0\0")]
    [InlineData("\U0001F3B8")]
    public void A_strange_sign_in_any_title_does_no_harm(string sign)
    {
        AddAll(GhSetlists.Gh1);
        Add("another song", ($"Strange {sign}", $"Somebody {sign}"), ("notes.chart", Whole));

        Assert.Equal(Known.Length, Choose().Songs.Count);
        Assert.Null(GhSetlists.Gh1.Find(new AddedSong[] { new("half a letter", "A \uD83C", "", Artist: "\uDFB8") }, out _));
    }

    [Fact]
    public void One_old_letter_does_not_change_the_others()
    {
        AddAll(GhSetlists.Gh1, except: "Ace of Spades");
        Add("mine", ("Ace of Spades", ""), ("notes.chart", Whole));
        var text = Encoding.UTF8.GetBytes("[song]\nname = Ace of Spades\nartist = Motörhead\ncharter = Ren").Append((byte)0xE9);
        File.WriteAllBytes(Path.Combine(InFolder("mine"), "song.ini"), text.ToArray());

        var song = Choose().Songs.Single(song => song.Folder.Title == "Ace of Spades").Folder;

        Assert.Equal(("Motörhead", "René"), (song.Artist, song.Ini.Text("charter")));
    }

    [Fact]
    public void A_chart_that_is_only_for_expert_does_not_switch_a_career_off()
    {
        AddAll(GhSetlists.Gh1);
        Add("a fan chart", Known[0], ("notes.chart", OnlyExpert));

        var copies = Choose();

        Assert.Equal(Known.Length, copies.Songs.Count);
        Assert.Equal((InFolder("game/0"), "stagehero_gh1_1.1"), (Path.GetDirectoryName(copies.Songs[0].Folder.Recordings[Recording.Backing][0]), copies.Tiers![0].Songs[0]));
        Assert.Equal((InFolder("a fan chart"), "Its notes.chart has no guitar part for every difficulty."), (Assert.Single(copies.BadCopies).Path, copies.BadCopies[0].Error));
        Assert.Empty(copies.Unreadable);
        Assert.Empty(copies.Missing);
    }

    [Fact]
    public void Without_a_good_copy_it_says_what_is_wrong_with_each()
    {
        AddAll(GhSetlists.Gh1, except: Known[0].Title);
        Add("one", Known[0], ("notes.chart", OnlyExpert));
        Add("two", Known[0], ("notes.mid", "not a song"));
        Add("a fan chart", Known[1], ("notes.chart", OnlyExpert)); // this one has a good copy

        var copies = Choose();

        Assert.Null(copies.Tiers);
        Assert.Equal((Known[0].Title, 0), (Assert.Single(copies.Missing), copies.NotThere.Count));
        Assert.Equal(new[] { $"{InFolder("one")}: Its notes.chart has no guitar part for every difficulty.", $"{InFolder("two")}: Its notes.mid cannot be read. This is not a MIDI file." }, copies.Unreadable.Select(copy => copy.ToString()).OrderBy(text => text));
    }

    [Fact]
    public void Nothing_is_read_if_a_song_is_not_there_at_all()
    {
        AddAll(GhSetlists.Gh1, except: Known[0].Title);
        Add("a fan chart", Known[1], ("notes.chart", OnlyExpert));

        var copies = Choose();

        Assert.Equal(Known[0].Title, Assert.Single(copies.NotThere));
        Assert.Empty(copies.BadCopies);
    }

    [Theory]
    [InlineData("not a song", Whole, true)]
    [InlineData("not a song", OnlyExpert, false)]
    public void A_broken_midi_file_does_not_hide_a_good_chart_in_the_same_folder(string midi, string chart, bool isGood)
    {
        AddAll(GhSetlists.Gh1, except: Known[0].Title);
        Add("both", Known[0], ("notes.mid", midi), ("notes.chart", chart));

        var copies = Choose();

        Assert.Equal(isGood, copies.Tiers is not null);
        if (isGood) Assert.Single(copies.Songs[0].Folder.ReadChart().Lead!.Levels[0]); // also when it is played
        else Assert.Equal("Its notes.mid cannot be read. This is not a MIDI file. Its notes.chart has no guitar part for every difficulty.", Assert.Single(copies.Unreadable).Error);
    }

    [Fact]
    public void It_stops_reading_when_nobody_wants_to_know_any_more()
    {
        AddAll(GhSetlists.Gh3);
        var songs = SongSearch.In(_folder, warning => Assert.Fail(warning));
        Assert.ThrowsAny<OperationCanceledException>(() => SongCopies.For(GhCareer.All[0], songs, new CancellationToken(canceled: true)));
    }

    private static (string Title, string Artist)[] SongsOf(GhSetlist list) => list.Tiers.SelectMany(tier => tier.Encore is { } encore ? tier.Songs.Append(encore) : tier.Songs).ToArray();

    private SongCopies Choose(int career = 0) => SongCopies.For(GhCareer.All[career], SongSearch.In(_folder, warning => Assert.Fail(warning)));

    private string InFolder(string name) => Path.Combine(_folder, name.Replace('/', Path.DirectorySeparatorChar));

    private string FolderOf(string title) => Path.GetDirectoryName(Directory.GetFiles(_folder, "song.ini", SearchOption.AllDirectories).Single(file => File.ReadAllText(file).Contains($"name = {title}\n")))!;

    private void AddAll(GhSetlist list, string? except = null, string bossChart = WithBoss)
    {
        foreach (var (song, i) in SongsOf(list).Select((song, i) => (song, i)).Where(song => song.song.Title != except)) Add($"game/{i}", song, ("notes.chart", Whole));
        foreach (var boss in list.Tiers.Select(tier => tier.Boss?[0]).Where(boss => boss is not null && boss != except)) Add($"bosses/{boss}", (boss!, ""), ("notes.chart", bossChart));
    }

    private void Add(string name, (string Title, string Artist) song, params (string Name, string Text)[] files)
    {
        var folder = Directory.CreateDirectory(InFolder(name)).FullName;
        foreach (var (file, text) in files.Append(("song.ini", $"[song]\nname = {song.Title}\nartist = {song.Artist}")).Append(("song.ogg", ""))) File.WriteAllText(Path.Combine(folder, file), text);
    }
}
