using StageHero.Achievements;
using StageHero.Songs;

namespace StageHero.Careers;

/// <summary>
/// What there is to go for in the careers of the Guitar Hero games. Each is only there with the songs for it. The second and the third
/// game had achievements on the Xbox 360, and those for one player that make sense here have the same names and goals. The first one had
/// none, so its own are ours, and so are the names of the awards that were called after somebody.
/// </summary>
public static class GhAchievements
{
    private const string First = "Guitar Hero", Second = "Guitar Hero II", Third = "Guitar Hero III";

    private static readonly Level[] Levels = Enum.GetValues<Level>();

    /// <param name="career">The key of the campaign.</param>
    public static IEnumerable<Achievement> Of(string career) => career switch
    {
        "guitar-hero-1" => OfFirst(new(career, First, "gh1")),
        "guitar-hero-2" => OfSecond(new(career, Second, "gh2")),
        "guitar-hero-3" => OfThird(new(career, Third, "gh3")),
        _ => Array.Empty<Achievement>(),
    };

    private static IEnumerable<Achievement> OfFirst(Game game) => new[]
    {
        game.Complete("Where it began", Level.Easy), game.Complete("Back in my day", Level.Expert),
        game.FiveStars("Thirty times five", Level.Easy),
        game.Song("moon", "Howl along", "Pass Bark at the Moon on Expert.", song => song is { Level: Level.Expert, Stage: 6, Place: 5 }),
        game.EveryNote("No plastic was harmed"),
    };

    private static IEnumerable<Achievement> OfSecond(Game game) => new[]
    {
        game.Tier("Roadie", 2), game.Tier("New Kid", 3), game.Tier("Young Gun", 4), game.Tier("Axe Grinder", 5),
        game.Tier("Shredder", 6), game.Tier("Rock Star", 7), game.Tier("Guitar Hero", 8),
        game.Complete("Easy Tour Champ", Level.Easy), game.Complete("Medium Tour Champ", Level.Medium), game.Complete("Hard Tour Champ", Level.Hard), game.Complete("Expert Tour Champ", Level.Expert),
        game.Encores("One more song", 8),
        game.FiveStars("Sandbox Hero", Level.Easy), game.FiveStars("Most Likely to Succeed", Level.Medium), game.FiveStars("Guitarmaggedon", Level.Hard), game.FiveStars("Start a Real Band Already", Level.Expert),
        game.Streak("Warm fingers", 100), game.Streak("Hot fingers", 500), game.Streak("No fingerprints left", 1000),
        game.Score("100K Club", 100_000), game.Score("200K Club", 200_000), game.Score("300K Club", 300_000), game.Score("400K Club", 400_000), game.Score("Champagne Room VIP", 500_000),
        game.EveryNote("Perfectionist"),
        game.Song("lefty", "The other way round", "Pass a song of {0} with Lefty Flip on.", song => song.Numbers.IsLefty),
        game.Fail("easy", "Long Road Ahead", "Fail a song of {0} on Easy.", song => song.Level == Level.Easy),
    };

    private static IEnumerable<Achievement> OfThird(Game game) => new[]
    {
        game.Complete("Easy Rider", Level.Easy), game.Complete("Medium Rare", Level.Medium), game.Complete("Always Hard", Level.Hard), game.Complete("Right Hand of God", Level.Expert),
        game.Make("tour.all", "Solo Career", "Complete {0} on all four difficulties.", Levels.Length, record => record.Complete(game.Career)),
        game.Encores("They won't go home", 7),
        game.Make("bosses", "Triple bill", "Win all three guitar battles of {0}.", 3, record => record.Beaten(Gh3Story.Tiers.Select(tier => tier.Figure))),
        game.Make("skip", "Tail Between Your Legs", "Skip a guitar battle of {0}.", 1, record => record.HasSkipped(game.Career) ? 1 : 0),
        game.FiveStars("Axe Grinder", Level.Easy), game.FiveStars("Rock Guru", Level.Medium), game.FiveStars("Shredder", Level.Hard), game.FiveStars("Guitar Hero", Level.Expert),
        game.Streak("Bronze Streaker", 100), game.Streak("Silver Streaker", 250), game.Streak("Gold Streaker", 500), game.Streak("Streak Master", 1000),
        game.Score("First Big Score", 250_000), game.Score("Half a Mill'", 500_000), // the next one was for 750,000, which no song of the career is worth
        game.EveryNote("Perfectionist"),
        game.Song("power", "Who Needs the Power", "Score 200,000 in Cult of Personality without Star Power.", song => song is { Stage: 7, Kind: SlotKind.Encore, Numbers: { Score: >= 200_000, StarPowers: 0 } }),
        game.Make("notes", "Too Many to Count", "Hit 250,000 notes in songs of {0} that you pass.", 250_000, record => record.Counted(Counters.Notes(game.Career))),
        game.Make("points", "100 Million!?! Gulp!?!", "Score 100,000,000 points in all in songs of {0}.", 100_000_000, record => record.Counted(Counters.Points(game.Career))),
        game.Fail("late", "Almost Got It", "Fail a song of {0} with less than a tenth of it to go.", song => song.FailedAt >= 0.9),
        game.Make("fails", "Blowin' It", "Fail the same song of {0} ten times.", 10, record => record.MostCounted(Counters.Fails(game.Career))),
    };

    /// <summary>Makes the achievements of one game. In what they say, {0} is its name.</summary>
    /// <param name="Code">What their ids begin with.</param>
    private sealed record Game(string Career, string Name, string Code)
    {
        public Achievement Make(string id, string name, string about, int goal, Func<PlayerRecord, int> now) => new($"{Code}.{id}", Name, name, string.Format(about, Name), goal, now);

        /// <summary>A harder career is worth the easier ones too.</summary>
        public Achievement Complete(string name, Level level) => Make($"tour.{Id(level)}", name, $"Complete {{0}} on {From(level)}.", 1, record => record.Complete(Career, level));

        public Achievement FiveStars(string name, Level level) => Make($"five.{Id(level)}", name, $"Get five stars in every song of {{0}} on {From(level)}.", 1, record => record.AllFiveStars(Career, level) ? 1 : 0);

        public Achievement Tier(string name, int number) => Make($"tier.{number}", name, $"Open tier {number} of {{0}}.", 1, record => record.StageOf(Career) >= number ? 1 : 0);

        public Achievement Encores(string name, int count) => Make("encores", name, $"Pass all {count} encores of {{0}}. Any difficulty will do.", count, record => record.EncoresOf(Career));

        public Achievement Streak(string name, int notes) => Song($"streak.{notes}", name, $"Hit {Text(notes)} notes in a row in a song of {{0}}.", song => song.Numbers.LongestStreak >= notes);

        public Achievement Score(string name, int points) => Song($"score.{points / 1000}", name, $"Score {Text(points)} points in a song of {{0}}.", song => song.Numbers.Score >= points);

        public Achievement EveryNote(string name) => Song("notes.all", name, "Hit every note of a song of {0}.", song => song.Numbers is { NotesHit: > 0, NotesMissed: 0 });

        /// <summary>For passing one song in some way.</summary>
        public Achievement Song(string id, string name, string about, Func<SongPlayed, bool> when) => Once(id, name, about, song => song.IsPassed && when(song));

        public Achievement Fail(string id, string name, string about, Func<SongPlayed, bool> when) => Once($"fail.{id}", name, about, song => !song.IsPassed && when(song));

        private Achievement Once(string id, string name, string about, Func<SongPlayed, bool> when) => Make(id, name, about, 1, _ => 0) with { When = song => song.Career == Career && when(song) };

        private static string Id(Level level) => level.ToString().ToLowerInvariant();

        private static string From(Level level) => level switch { Level.Easy => "any difficulty", Level.Expert => "Expert", _ => $"{level} or harder" };

        private static string Text(int number) => number.ToString("N0", System.Globalization.CultureInfo.InvariantCulture);
    }
}
