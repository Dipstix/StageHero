using StageHero.Achievements;
using StageHero.Careers;
using StageHero.Songs;
using Xunit;

namespace StageHero.Tests;

public sealed class GhAchievementTests : IDisposable
{
    private readonly string _folder = Path.Combine(Path.GetTempPath(), $"StageHero tests {Guid.NewGuid()}");
    private readonly List<string> _errors = new();

    /// <summary>Whoever does all that there is to do has them all, so none of them asks for something that cannot be.</summary>
    [Theory]
    [InlineData(0, 5)]
    [InlineData(1, 27)]
    [InlineData(2, 24)]
    public void Each_of_them_can_be_reached(int game, int count)
    {
        var (book, keeper) = Open(game);
        Assert.Equal($"0 of {count}", keeper.Summary);
        var songs = book[Level.Easy].Slots.ToList();
        for (var i = 0; i < 10; i++) Fail(songs[0], Level.Easy, 0.95);
        if (game == 2) // go on without a boss, and beat them later
        {
            foreach (var slot in songs.Where(slot => slot.Stage <= 2 && slot.Kind != SlotKind.Boss)) Pass(slot, Level.Easy, 3);
            var boss = songs.First(slot => slot.Kind == SlotKind.Boss);
            for (var i = 0; i < CareerBook.LossesToSkip; i++) book.BattleLost(boss.Song, Level.Easy);
            book.Skip(boss, Level.Easy);
            keeper.Happened();
            Assert.True(Has("gh3.skip"));
        }

        foreach (var level in Enum.GetValues<Level>()) foreach (var slot in songs) Pass(slot, level, 5, new(500_000, 2000, 2000, 0, 0, 0, true));
        for (var i = 0; i < 200; i++) Pass(songs[0], Level.Easy, 5, new(500_000, 2000, 2000, 0, 0, 0, true));

        Assert.Equal($"{count} of {count}", keeper.Summary);
        Assert.Empty(_errors);

        void Pass(Slot slot, Level level, int stars, SongNumbers numbers = default) =>
            keeper.SongEnded(book.SongEnded(slot.Song, level, End(stars) with { Numbers = numbers }), Array.Empty<Feat>(), SongPlayed.Of(book, slot.Song, level, numbers));
        void Fail(Slot slot, Level level, double part) => keeper.SongFailed(SongPlayed.Of(book, slot.Song, level, default, part));
        bool Has(string id)
        {
            keeper.Enter();
            return keeper.Page!.Lines.Single(line => line.Achievement.Id == id).IsDone;
        }
    }

    [Theory]
    [InlineData(99, 249_999, 1, "")]
    [InlineData(100, 0, 1, "gh3.streak.100")]
    [InlineData(999, 250_000, 1, "gh3.streak.100 gh3.streak.250 gh3.streak.500 gh3.score.250")]
    [InlineData(0, 500_000, 0, "gh3.score.250 gh3.score.500 gh3.notes.all")]
    public void The_numbers_of_one_song(int streak, int score, int missed, string expected) =>
        Assert.Equal(expected, Ids(Gh3(stage: 1) with { Numbers = new(score, streak, 800, missed, 3, 1, false) }));

    /// <summary>It is the encore of the seventh tier, whatever the player's copy is called.</summary>
    [Fact]
    public void Some_are_for_one_certain_song()
    {
        Assert.Equal("Cult of Personality", GhSetlists.Gh3.Tiers[6].Encore!.Value.Title);
        var cult = Gh3(stage: 7) with { Kind = SlotKind.Encore, Numbers = new(200_000, 50, 800, 9, 0, 0, false) };
        Assert.Equal("gh3.power", Ids(cult));
        Assert.Equal("", Ids(cult with { Numbers = cult.Numbers with { StarPowers = 1 } }));
        Assert.Equal("", Ids(cult with { Stage = 6 }));

        Assert.Equal("Bark at the Moon", GhSetlists.Gh1.Tiers[5].Songs[4].Title);
        var moon = Gh3(stage: 6) with { Career = "guitar-hero-1", Place = 5, Level = Level.Expert };
        Assert.Equal("gh1.moon", Ids(moon));
        Assert.Equal("", Ids(moon with { Level = Level.Hard }));
        Assert.Equal("", Ids(moon with { Place = 4 }));
    }

    [Fact]
    public void A_song_only_counts_for_its_own_game()
    {
        var song = Gh3(stage: 1) with { Numbers = new(100_000, 100, 800, 9, 0, 1, true) };
        Assert.Equal("gh3.streak.100", Ids(song));
        Assert.Equal("gh2.streak.100 gh2.score.100 gh2.lefty", Ids(song with { Career = "guitar-hero-2" }));
        Assert.Equal("", Ids(song with { Career = "the-last-signal" }));
    }

    [Fact]
    public void A_failed_song_only_counts_as_that()
    {
        var song = Gh3(stage: 1) with { Numbers = new(900_000, 3000, 3000, 0, 0, 0, true), FailedAt = 0.89 };
        Assert.Equal("", Ids(song));
        Assert.Equal("gh3.fail.late", Ids(song with { FailedAt = 0.9 }));
        Assert.Equal("gh2.fail.easy", Ids(song with { Career = "guitar-hero-2" }));
        Assert.Equal("", Ids(song with { Career = "guitar-hero-2", Level = Level.Medium }));
    }

    /// <summary>In the old games each difficulty was for itself. Here nobody has to go back to an easier one, except to do all four.</summary>
    [Fact]
    public void A_harder_career_is_worth_the_easier_ones()
    {
        var (book, keeper) = Open(2);
        foreach (var slot in book[Level.Hard].Slots.ToList()) book.SongEnded(slot.Song, Level.Hard, End(slot.Kind == SlotKind.Boss ? 3 : 5));
        keeper.Enter();
        var done = keeper.Page!.Lines.Where(line => line.IsDone).Select(line => line.Achievement.Name).ToList();
        Assert.Equal(new[] { "Easy Rider", "Medium Rare", "Always Hard", "They won't go home", "Triple bill", "Axe Grinder", "Rock Guru", "Shredder" }, done);
        Assert.Equal("1 of 4", keeper.Page.Lines.Single(line => line.Achievement.Name == "Solo Career").Count);
    }

    [Fact]
    public void What_is_counted_from_song_to_song_is_still_there_after_a_restart()
    {
        var (book, keeper) = Open(2);
        var (one, two) = (book[Level.Easy].Slots.First().Song, book[Level.Easy].Slots.ElementAt(1).Song);
        for (var i = 0; i < 6; i++) keeper.SongFailed(SongPlayed.Of(book, one, Level.Easy, default, 0.2));
        for (var i = 0; i < 9; i++) keeper.SongFailed(SongPlayed.Of(book, two, i % 2 == 0 ? Level.Easy : Level.Hard, default, 0.2));
        keeper.SongEnded(book.SongEnded(one, Level.Easy, End(3)), Array.Empty<Feat>(), SongPlayed.Of(book, one, Level.Easy, new(123_456, 20, 700, 9, 0, 1, false)));

        (book, keeper) = Open(2);
        keeper.Enter();
        Assert.Equal("9 of 10", Count("fails"));
        Assert.Equal("700 of 250,000", Count("notes"));
        Assert.Equal("123,456 of 100,000,000", Count("points"));
        keeper.SongFailed(SongPlayed.Of(book, two, Level.Easy, default, 0.2));
        Assert.True(keeper.Toasts.Update(0.05, mayCome: true));
        Assert.Equal(("Blowin' It", "Fail the same song of Guitar Hero III ten times."), (keeper.Toasts.Now!.Name, keeper.Toasts.Now.About));
        Assert.Empty(_errors);

        string Count(string id) => keeper.Page!.Lines.Single(line => line.Achievement.Id == $"gh3.{id}").Count;
    }

    /// <summary>A file from a version that did not count, and one with a number that somebody has changed.</summary>
    [Theory]
    [InlineData("", "0 of 250,000")]
    [InlineData(",\"Counts\":{\"notes.guitar-hero-3\":-5}", "0 of 250,000")]
    [InlineData(",\"Counts\":{\"notes.guitar-hero-3\":2147483647}", "")]
    public void Any_number_in_the_file_will_do(string counts, string expected)
    {
        Directory.CreateDirectory(_folder);
        File.WriteAllText(Path.Combine(_folder, AchievementBook.FileName), $"{{\"Version\":1,\"Done\":[]{counts}}}");
        var (book, keeper) = Open(2);
        var song = book[Level.Easy].Slots.First().Song;
        keeper.Enter();
        Assert.Equal(expected, keeper.Page!.Lines.Single(line => line.Achievement.Id == "gh3.notes").Count);
        keeper.SongEnded(book.SongEnded(song, Level.Easy, End(3)), Array.Empty<Feat>(), SongPlayed.Of(book, song, Level.Easy, new(10, 10, 10, 0, 0, 0, false))); // not too much to add to
        Assert.Empty(_errors);
        Assert.True(keeper.Works);
    }

    public void Dispose()
    {
        if (Directory.Exists(_folder)) Directory.Delete(_folder, true);
    }

    /// <summary>What passing or failing this song brings, whichever game it is of.</summary>
    private static string Ids(SongPlayed song) =>
        string.Join(' ', GhCareer.All.SelectMany(career => GhAchievements.Of(Path.GetFileNameWithoutExtension(career.FileName))).Where(each => each.When?.Invoke(song) == true).Select(each => each.Id));

    private static SongPlayed Gh3(int stage) => new("guitar-hero-3", "a song", stage, SlotKind.Song, 1, Level.Easy, default);

    private static SongEnd End(int stars) => new(Failed: false, Practice: false, Bot: false, AsChosen: true, SpeedPercentage: 100, Stars: stars);

    private (CareerBook Book, AchievementKeeper Keeper) Open(int game)
    {
        var career = GhCareer.All[game];
        var campaign = career.With(career.Versions[0].Tiers.Select((tier, i) => career.Versions[0].IdsOf(tier.Titles, i)).ToList());
        var songs = campaign.Songs!.SelectMany(tier => tier.All).Select(id => new Song(id, id, "", 60, 5, 5, 5, 5)).ToList();
        var book = new CareerBook(campaign, songs, campaign.FileIn(_folder), _errors.Add);
        var keeper = new AchievementKeeper(_folder, GhAchievements.Of(campaign.Key).ToList(), () => new[] { book }, () => default, _errors.Add);
        keeper.Open();
        return (book, keeper);
    }
}
