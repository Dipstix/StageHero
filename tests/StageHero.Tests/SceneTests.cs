using StageHero.Careers;
using StageHero.Play;
using StageHero.Songs;
using Xunit;

namespace StageHero.Tests;

public sealed class SceneTests : IDisposable
{
    private static readonly IReadOnlyList<Scene> Scenes = Campaign.TheLastSignal.Scenes!;

    private readonly string _folder = Path.Combine(Path.GetTempPath(), $"StageHero-{Guid.NewGuid():N}");

    private string File => Path.Combine(_folder, "career.json");

    public void Dispose()
    {
        if (Directory.Exists(_folder)) Directory.Delete(_folder, true);
    }

    [Fact]
    public void The_opening_comes_before_the_first_song_and_then_never_again()
    {
        var book = Open();
        var opening = book[Level.Hard].DueScene!;
        Assert.Equal((Scenes[0], null, "Noise-Complaint Keith"), (opening.Scene, opening.Before, opening.Next!.BossName));

        book.SceneTold(Level.Hard);

        Assert.Null(book[Level.Hard].DueScene);
        Assert.Null(book.TakeNews()); // there is nothing to say about it
        Assert.Null(Open()[Level.Hard].DueScene);
        Assert.Equal(Scenes[0], Open()[Level.Expert].DueScene!.Scene); // each difficulty is a career of its own
    }

    [Fact]
    public void Each_beaten_boss_leads_to_the_next_scene_once()
    {
        var book = Open();
        book.SceneTold(Level.Hard);
        foreach (var stage in book[Level.Hard].Stages)
        {
            foreach (var slot in stage.Slots.Where(slot => slot.Kind == SlotKind.Song)) Pass(book, slot);
            Assert.Null(book[Level.Hard].DueScene);

            Pass(book, stage.Slots.Single(slot => slot.Kind == SlotKind.Boss));
            book = Open(); // the player may have closed the game before the scene
            var page = book[Level.Hard].DueScene!;
            Assert.Equal((Scenes[stage.Number], Scenes[stage.Number - 1].Band, stage.Number < 7 ? stage.Number + 1 : null), (page.Scene, page.Before, page.Next?.Number));

            Assert.Equal((stage.Number, 7), (page.Cleared, page.Stages));

            book.SceneTold(Level.Hard);
            Assert.Null(book[Level.Hard].DueScene);
            Pass(book, stage.Slots.Single(slot => slot.Kind == SlotKind.Boss)); // for more stars
            Assert.Null(Open()[Level.Hard].DueScene);
        }
    }

    [Fact]
    public void The_news_about_the_song_waits_until_after_the_scene()
    {
        var book = Open();
        book.SceneTold(Level.Hard);
        ClearFirstStage(book);

        book.SceneTold(Level.Hard);
        Assert.Contains("Stage 2 is open", book.TakeNews()!.Text);
    }

    /// <summary>The file of a player from before there was a story: they have beaten Keith.</summary>
    [Fact]
    public void A_career_from_before_the_story_goes_on_with_the_next_scene()
    {
        var book = Open();
        ClearFirstStage(book);
        var file = System.IO.File.ReadAllText(File);
        Assert.Contains("\"Told\": 0", file);
        System.IO.File.WriteAllText(File, file.Replace("\"Told\": 0", "\"Unknown\": 0"));

        book = Open();
        Assert.Null(book[Level.Hard].DueScene);
        Assert.Equal(Scenes[0], book[Level.Easy].DueScene!.Scene); // they have not begun this one

        foreach (var slot in book[Level.Hard].Stages[1].Slots.Where(slot => slot.Kind != SlotKind.Secret)) Pass(book, slot);
        Assert.Equal(Scenes[2], book[Level.Hard].DueScene!.Scene);
    }

    [Fact]
    public void Who_turns_the_story_on_late_gets_one_scene_and_not_all_that_they_missed()
    {
        var book = Open();
        foreach (var slot in book[Level.Hard].Stages.Take(3).SelectMany(stage => stage.Slots).Where(slot => slot.Kind != SlotKind.Secret).ToList()) Pass(book, slot);

        Assert.Equal(Scenes[3], book[Level.Hard].DueScene!.Scene);
        book.SceneTold(Level.Hard);
        Assert.Null(book[Level.Hard].DueScene);
    }

    /// <summary>The songs are only divided for good once the player has passed one.</summary>
    [Fact]
    public void A_career_with_only_the_opening_still_takes_the_songs_of_a_game_update()
    {
        Open().SceneTold(Level.Hard);
        var career = Open(songs: 98)[Level.Hard];
        Assert.Null(career.DueScene);
        Assert.Equal(98, career.Slots.Count());
        Assert.Equal(new Career(Campaign.TheLastSignal, TestSongs.Make(98), Level.Hard).Slots, career.Slots);
    }

    [Fact]
    public void Scenes_can_be_read_again_but_not_before_their_time()
    {
        var book = Open();
        ClearFirstStage(book);
        var career = book[Level.Hard];
        Assert.Equal(Scenes[0], Assert.Single(career.ScenesOf(career.Stages[0])).Scene);
        Assert.Equal(Scenes[1], Assert.Single(career.ScenesOf(career.Stages[1])).Scene);
        Assert.Empty(career.ScenesOf(career.Stages[2]));

        foreach (var slot in career.Slots.Where(slot => slot.Stage > 1 && slot.Kind != SlotKind.Secret).ToList()) Pass(book, slot);
        Assert.Equal(new[] { Scenes[6], Scenes[7] }, career.ScenesOf(career.Stages[6]).Select(page => page.Scene)); // the last one has an end too
    }

    [Fact]
    public void A_career_without_a_story_has_no_scenes_and_does_not_save_any()
    {
        var career = new Career(Campaign.TheLastSignal with { Scenes = null }, TestSongs.Make(95), Level.Hard);
        Assert.Null(career.DueScene);
        Assert.Empty(career.ScenesOf(career.Stages[0]));
        Assert.Null(career.Save().Told);
    }

    [Fact]
    public void When_nothing_can_be_saved_the_story_still_goes_on()
    {
        Directory.CreateDirectory(_folder);
        System.IO.File.WriteAllText(File, "damaged");
        var book = Open();
        _ = book.TakeNews();
        book.SceneTold(Level.Hard);
        Assert.Null(book[Level.Hard].DueScene);
        Assert.Null(book.TakeNews());
        Assert.Equal("damaged", System.IO.File.ReadAllText(File));
    }

    [Fact]
    public void There_is_a_scene_for_the_start_and_one_for_each_stage_and_the_band_grows()
    {
        Assert.Equal(Campaign.TheLastSignal.Stages.Count + 1, Scenes.Count);
        Assert.Equal(Scenes.Select(scene => scene.Band.Fans).OrderBy(fans => fans).Distinct(), Scenes.Select(scene => scene.Band.Fans));
        Assert.All(new[] { 0, 1, 2, 3, 4, 5 }, i => Assert.True(i == 0 || Scenes[i].Band.Strength > Scenes[i - 1].Band.Strength));
        Assert.Equal(0, Scenes[6].Band.Strength); // before the last show it goes quiet
    }

    /// <summary>They have to be read from a couch, in one line and in the game's typeface.</summary>
    [Fact]
    public void The_words_are_short_and_plain()
    {
        foreach (var scene in Scenes)
        {
            Assert.InRange(scene.Lines.Count, 3, 4);
            Assert.All(scene.Lines, line => Assert.InRange(line.Length, 10, 64));
            Assert.InRange(scene.Title.Length, 5, 32);
            Assert.InRange(scene.Place.Length, 5, 60);
            Assert.InRange(scene.Gossip.Length, 5, 70);
            Assert.All(scene.Lines.Append(scene.Title).Append(scene.Place).Append(scene.Gossip).Append(scene.Band.Wheels).Append(scene.Band.Cash).Append(scene.Band.Static),
                text => Assert.All(text, letter => Assert.InRange(letter, ' ', '~')));
        }
    }

    [Fact]
    public void Lines_come_one_by_one_and_slowly_enough_to_read()
    {
        var run = Run(Page(0));
        Assert.Equal(0, run.Line(0, 100));
        var ends = Enumerable.Range(0, Scenes[0].Lines.Count + 1).Select(i => Enumerable.Range(0, 400).Select(tick => 100 + tick * 0.1).First(now => run.Line(i, now) >= 1)).ToList();
        foreach (var i in Enumerable.Range(0, Scenes[0].Lines.Count)) Assert.InRange((ends[i + 1] - ends[i]) / Scenes[0].Lines[i].Length, 0.035, 0.12); // seconds for each letter
        Assert.InRange(ends[^1] - 100, 6, 14);
    }

    [Fact]
    public void Green_first_brings_everything_and_then_goes_on()
    {
        var run = Run(Page(0), Page(1));
        run.GoOn(101);
        Assert.True(run.IsAllThere(101));
        Assert.Equal((1f, 0L), (run.Line(4, 101), run.Fans(101)));

        run.GoOn(102);
        Assert.Equal((Scenes[1], false, false), (run.Page.Scene, run.IsAllThere(102), run.IsOver));
        Assert.Equal(41, run.Fans(200));
        Assert.True(run.IsAllThere(200));

        run.GoOn(200);
        Assert.True(run.IsOver);
    }

    [Fact]
    public void Red_skips_all_of_it()
    {
        var run = Run(Page(0), Page(1));
        run.Skip();
        Assert.True(run.IsOver);
    }

    [Fact]
    public void The_fans_count_up_from_the_scene_before()
    {
        var run = Run(Page(2));
        var counts = Enumerable.Range(0, 60).Select(tick => run.Fans(100 + tick * 0.1)).ToList();
        Assert.Equal((41, 2041), (counts[0], counts[^1]));
        Assert.Equal(counts.OrderBy(count => count), counts);
        Assert.True(counts.Distinct().Count() > 15);
    }

    [Fact]
    public void Yellow_only_asks_for_the_story_while_orange_is_held()
    {
        var picker = new SongPicker(Open(), new[] { new Venue(1, "A"), new Venue(2, "B") }, Level.Hard);
        Assert.False(picker.AsksForStory(MenuButton.Yellow, MenuPhase.Press));
        picker.Press(MenuButton.Orange, MenuPhase.Press);
        Assert.True(picker.AsksForStory(MenuButton.Yellow, MenuPhase.Press));
        Assert.False(picker.AsksForStory(MenuButton.Yellow, MenuPhase.Hold));
        Assert.False(picker.AsksForStory(MenuButton.Blue, MenuPhase.Press));
        picker.Press(MenuButton.Orange, MenuPhase.Release);
        Assert.False(picker.AsksForStory(MenuButton.Yellow, MenuPhase.Press));
    }

    private static ScenePage Page(int scene) => new(Scenes[scene], scene == 0 ? null : Scenes[scene - 1].Band, null, scene, 7);

    private static SceneRun Run(params ScenePage[] pages) => new(pages, 100);

    private static void ClearFirstStage(CareerBook book)
    {
        foreach (var slot in book[Level.Hard].Stages[0].Slots.Where(slot => slot.Kind != SlotKind.Secret).ToList()) Pass(book, slot);
    }

    private static void Pass(CareerBook book, Slot slot) =>
        book.SongEnded(slot.Song, Level.Hard, new SongEnd(Failed: false, Practice: false, Bot: false, AsChosen: true, SpeedPercentage: 100, Stars: 3));

    private CareerBook Open(int songs = 95) => new(Campaign.TheLastSignal, TestSongs.Make(songs), new CareerFile(File, 7), error => { });
}
