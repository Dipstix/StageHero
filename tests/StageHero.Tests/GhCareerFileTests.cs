using StageHero.Careers;
using StageHero.Play;
using StageHero.Songs;
using Xunit;

namespace StageHero.Tests;

/// <summary>A career that is only a file, and the first one that is: that of Guitar Hero: Metallica.</summary>
public sealed class GhCareerFileTests : IDisposable
{
    private static readonly GhCareer Metallica = GhCareer.All.Single(career => career.FileName == "guitar-hero-metallica.json");

    private readonly string _folder = Path.Combine(Path.GetTempPath(), "StageHero-" + Guid.NewGuid());

    public void Dispose()
    {
        if (Directory.Exists(_folder)) Directory.Delete(_folder, recursive: true);
    }

    [Fact]
    public void Metallica_has_the_stages_of_the_original_and_the_bonus_club_last()
    {
        var (whole, usual) = (Metallica.Versions[0], Metallica.Versions[1]);
        Assert.Equal(new[] { 2, 5, 5, 10, 10, 8, 8, 1, 3 }, whole.Tiers.Select(tier => tier.Titles.All.Count()));
        Assert.Equal(whole.Tiers.Take(8).Select(tier => tier.Titles.All.Count()), usual.Tiers.Select(tier => tier.Titles.All.Count()));
        Assert.Same(whole, usual.Longer);
        Assert.Equal("The Ice Cave", Metallica.Tiers[7].Title);
    }

    [Theory]
    [InlineData(1, 1)]
    [InlineData(2, 3)]
    [InlineData(3, 3)]
    [InlineData(4, 7)]
    [InlineData(5, 7)]
    [InlineData(6, 5)]
    [InlineData(7, 5)]
    [InlineData(8, 1)]
    [InlineData(9, 2)]
    public void About_three_quarters_of_a_tier_open_the_next_on_every_difficulty(int tier, int songs)
    {
        foreach (var level in Enum.GetValues<Level>())
        {
            var career = Career(level: level);
            Assert.Equal(songs, career.SongsNeeded(career.Stages[tier - 1]));
        }
    }

    [Fact]
    public void The_last_song_of_a_tier_is_its_encore_and_only_the_last_one_has_to_be_played()
    {
        var career = Career();
        Assert.Equal(new[] { 1, 2, 3, 4, 5, 6, 7, 9 }, career.Stages.Where(career.HasEncore).Select(stage => stage.Number));
        foreach (var stage in career.Stages)
        {
            Assert.True(career.IsOpen(stage));
            if (career.HasEncore(stage)) Assert.NotNull(career.WhyLocked(stage.Slots[^1]));
            foreach (var slot in stage.Slots.Take(career.SongsNeeded(stage))) career.Pass(slot.Song, 3);
            if (career.HasEncore(stage)) Assert.Null(career.WhyLocked(stage.Slots[^1]));
            Assert.Equal(stage.Number < 9, career.IsCleared(stage));
        }

        career.Pass(career.Stages[8].Slots[^1].Song, 3);
        Assert.All(career.Stages, stage => Assert.True(career.IsCleared(stage)));
    }

    [Fact]
    public void Without_the_three_bonus_songs_the_career_ends_in_the_ice()
    {
        var career = Career(1);
        Assert.Equal(8, career.Stages.Count);
        Assert.Equal(8, career.Campaign.Stages.Count);
        foreach (var slot in career.Slots.Where(slot => slot.Kind == SlotKind.Song).ToList()) career.Pass(slot.Song, 3);
        Assert.All(career.Stages, stage => Assert.True(career.IsCleared(stage)));
    }

    [Theory]
    [InlineData(0, 1)]
    [InlineData(1, 0)]
    public void Progress_stays_when_the_bonus_songs_come_or_go(int before, int after)
    {
        var played = Book(before);
        var song = played[Level.Hard].Stages[3].Slots[8].Song;
        Assert.Equal("stagehero_ghm_4.9", song.Id);
        played.SongEnded(song, Level.Hard, new SongEnd(Failed: false, Practice: false, Bot: false, AsChosen: true, SpeedPercentage: 100, Stars: 4));

        var again = Book(after);

        Assert.True(again.IsSaved);
        Assert.Equal(4, again[Level.Hard].Stars(song));
    }

    /// <summary>A song with a place that the list knows is found by it, whatever its title is.</summary>
    [Theory]
    [InlineData("ghm_4.10", true)]
    [InlineData("ghm_4.9", true)]
    [InlineData("ghm_4.0", false)]
    [InlineData("ghm_4.13", false)]
    [InlineData("ghm_4.100", false)]
    [InlineData("gh1_4.10", false)]
    public void A_place_can_have_two_digits(string place, bool isOne)
    {
        var tier = Enumerable.Range(1, 12).Select(number => ($"Song {number}", "A band")).ToArray();
        var list = new GhSetlist("A game", "ghm", "ghm", Enumerable.Range(1, 4).Select(number => new GhTier(tier.Select(song => ($"{song.Item1} of {number}", song.Item2)).ToArray())).ToList());
        var songs = list.Tiers.SelectMany((each, t) => each.Songs.Select((song, n) => new AddedSong($"{t + 1}.{n + 1}", song.Title, "", Artist: song.Artist))).Where(song => !place.EndsWith("_" + song.Id)).Append(new("mine", "Another title", place)).ToList();
        Assert.Equal(isOne, list.Find(songs, out _)?.SelectMany(each => each.All).Contains("mine") ?? false);
    }

    /// <summary>The box next to the list has one line for it.</summary>
    [Fact]
    public void What_is_said_about_a_tier_fits_in_its_line() => Assert.All(GhCareer.All.SelectMany(career => career.Tiers).Where(tier => tier.BossName is null), tier => Assert.InRange(tier.About.Length, 1, 51));

    [Fact]
    public void Another_game_needs_only_a_file()
    {
        var career = GhCareerFile.Read("a-game", @"{ ""name"": ""A Game"", ""about"": ""Short."", ""code"": ""abc"", ""game"": ""abc"", ""partToGoOn"": 0.5, ""tiers"": [ { ""title"": ""One"", ""about"": ""First."", ""venue"": 2, ""songs"": [""A | B"", ""C | D""], ""encore"": ""E | F"" } ] }");
        Assert.Equal(("a-game.json", "A Game", 1, 3), (career.FileName, career.Name, career.Versions.Count, career.Versions[0].SongCount));
        Assert.Equal(("One", 2), (career.Tiers[0].Title, career.Tiers[0].Venue));
        Assert.Equal(1, career.SongsBeforeEnd(Level.Expert, 2));
    }

    [Fact]
    public void A_song_without_an_artist_is_a_mistake_in_the_file() =>
        Assert.Throws<InvalidDataException>(() => GhCareerFile.Read("a-game", @"{ ""name"": ""A"", ""about"": """", ""code"": ""a"", ""game"": ""a"", ""partToGoOn"": 1, ""tiers"": [ { ""title"": ""One"", ""about"": """", ""venue"": 1, ""songs"": [""No artist""] } ] }"));

    [Fact]
    public void A_tier_with_one_song_says_so_in_good_words()
    {
        var career = Career();
        Assert.Equal("Pass this song to open tier 2 and the encore.", CareerWords.Goal(career, career.Stages[0].Slots[0]));
        Assert.Equal("Pass 1 song to open tier 2 and the encore.", CareerWords.NextStep(career, career.Stages[0]));
    }

    [Fact]
    public void The_menu_shows_four_careers_at_a_time_and_moves_with_the_player()
    {
        var menu = new CampaignMenu(6);
        var first = new List<int>();
        for (var i = 0; i < 10; i++)
        {
            first.Add(menu.First);
            menu.Press(MenuButton.Down, MenuPhase.Press);
        }

        Assert.Equal(new[] { 0, 0, 0, 0, 1, 2, 2, 2, 2, 2 }, first);
        Assert.Equal((0, 0), (menu.Selected, menu.First)); // round to the start again
    }

    private Career Career(int version = 0, Level level = Level.Hard) => new(CampaignOf(version), SongsOf(version), level);

    private CareerBook Book(int version) => new(CampaignOf(version), SongsOf(version), CampaignOf(version).FileIn(_folder), error => throw new InvalidOperationException(error));

    private static Campaign CampaignOf(int version) => Metallica.With(Metallica.Versions[version].Tiers.Select((tier, i) => Metallica.Versions[version].IdsOf(tier.Titles, i)).ToList());

    private static IReadOnlyList<Song> SongsOf(int version) => CampaignOf(version).Songs!.SelectMany(tier => tier.All).Select(id => new Song(id, id, "", 60, 5, 5, 5, 5)).ToList();
}
