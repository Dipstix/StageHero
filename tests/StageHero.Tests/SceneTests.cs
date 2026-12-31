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
        var opening = book.DueScene(Level.Hard)!;
        Assert.Equal((Scenes[0], null, "Noise-Complaint Keith"), (opening.Scene, opening.Before, opening.Next!.BossName));

        book.SceneTold(Level.Hard);

        Assert.Null(book.DueScene(Level.Hard));
        Assert.Null(book.TakeNews()); // there is nothing to say about it
        Assert.Null(Open().DueScene(Level.Hard));
        Assert.Equal(Scenes[0], Open().DueScene(Level.Expert)!.Scene); // each difficulty is a career of its own
    }

    [Fact]
    public void Each_beaten_boss_leads_to_the_next_scene_once()
    {
        var book = Open();
        book.SceneTold(Level.Hard);
        foreach (var stage in book[Level.Hard].Stages)
        {
            foreach (var slot in stage.Slots.Where(slot => slot.Kind == SlotKind.Song)) Pass(book, slot);
            Assert.Null(book.DueScene(Level.Hard));

            Pass(book, stage.Slots.Single(slot => slot.Kind == SlotKind.Boss));
            book = Open(); // the player may have closed the game before the scene
            var page = book.DueScene(Level.Hard)!;
            Assert.Equal((Scenes[stage.Number], Scenes[stage.Number - 1].Band, stage.Number < 7 ? stage.Number + 1 : null), (page.Scene, page.Before, page.Next?.Number));

            Assert.Equal((stage.Number, 7), (page.Cleared, page.Stages));

            book.SceneTold(Level.Hard);
            Assert.Null(book.DueScene(Level.Hard));
            Pass(book, stage.Slots.Single(slot => slot.Kind == SlotKind.Boss)); // for more stars
            Assert.Null(Open().DueScene(Level.Hard));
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

    [Fact]
    public void The_opening_comes_once_while_the_game_is_open_and_not_after_the_first_songs()
    {
        var book = Open();
        book.SceneTold(Level.Hard);
        Assert.Null(book.DueScene(Level.Expert)); // the player only looks at another difficulty

        book = Open();
        Assert.NotNull(book.DueScene(Level.Expert));
        Pass(book, book[Level.Expert].Stages[0].Slots[0], Level.Expert);
        Assert.Null(book.DueScene(Level.Expert));
        Assert.Null(Open().DueScene(Level.Expert));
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
        Assert.Contains("Hold orange and press yellow", book.TakeNews()!.Text);
        Assert.Null(book.TakeNews());
        Assert.Null(Open().TakeNews()); // they hear of it once
        Assert.Equal(System.Text.Json.JsonDocument.Parse(file).RootElement.GetProperty("Standard").GetProperty("Hard").GetProperty("Stars").ToString().Replace(" ", ""),
            System.Text.Json.JsonDocument.Parse(System.IO.File.ReadAllText(File)).RootElement.GetProperty("Standard").GetProperty("Hard").GetProperty("Stars").ToString().Replace(" ", ""));
        Assert.Null(book.DueScene(Level.Hard));
        Assert.Equal(Scenes[0], book.DueScene(Level.Easy)!.Scene); // they have not begun this one

        foreach (var slot in book[Level.Hard].Stages[1].Slots.Where(slot => slot.Kind != SlotKind.Secret)) Pass(book, slot);
        Assert.Equal(Scenes[2], book.DueScene(Level.Hard)!.Scene);
    }

    [Fact]
    public void Who_turns_the_story_on_late_gets_one_scene_and_not_all_that_they_missed()
    {
        var book = Open();
        foreach (var slot in book[Level.Hard].Stages.Take(3).SelectMany(stage => stage.Slots).Where(slot => slot.Kind != SlotKind.Secret).ToList()) Pass(book, slot);

        Assert.Equal(Scenes[3], book.DueScene(Level.Hard)!.Scene);
        book.SceneTold(Level.Hard);
        Assert.Null(book.DueScene(Level.Hard));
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

    /// <summary>They may be half-way, so the opening would be the wrong scene, and it would hide the warning.</summary>
    [Fact]
    public void Who_has_a_career_that_cannot_be_read_gets_the_warning_and_no_scene()
    {
        Directory.CreateDirectory(_folder);
        System.IO.File.WriteAllText(File, "damaged");
        var book = Open();
        Assert.Null(book.DueScene(Level.Hard));
        Assert.StartsWith("Your career could not be read", book.TakeNews()!.Text);
        Assert.Null(book.DueScene(Level.Hard));
        Assert.Equal("damaged", System.IO.File.ReadAllText(File));
    }

    [Fact]
    public void The_warning_that_a_backup_is_used_comes_before_the_scene()
    {
        var book = Open();
        ClearFirstStage(book);
        System.IO.File.WriteAllText(File, "damaged");

        book = Open();
        Assert.Null(book.DueScene(Level.Hard));
        Assert.StartsWith("Your saved career could not be read", book.TakeNews()!.Text);

        Pass(book, book[Level.Hard].Stages[0].Slots.Single(slot => slot.Kind == SlotKind.Boss));
        Assert.Equal(Scenes[1], book.DueScene(Level.Hard)!.Scene);
    }

    [Fact]
    public void A_scene_does_not_make_the_news_say_twice_that_nothing_is_saved()
    {
        var book = Open();
        ClearFirstStage(book);
        var boss = book[Level.Hard].Stages[0].Slots.Single(slot => slot.Kind == SlotKind.Boss);
        Block(() =>
        {
            Pass(book, boss);
            book.SceneTold(Level.Hard);
            var news = book.TakeNews()!;
            Assert.Equal(("Your progress is not being saved! You beat Noise-Complaint Keith! Stage 2 is open: Dropping In", Tone.Problem), (news.Text, news.Tone));
        });
    }

    [Fact]
    public void If_the_scene_saves_what_the_pass_could_not_the_player_hears_nothing_bad()
    {
        var book = Open();
        ClearFirstStage(book);
        Block(() => Pass(book, book[Level.Hard].Stages[1].Slots[0]));
        book.SceneTold(Level.Hard);
        Assert.Equal(Tone.Good, book.TakeNews()!.Tone);
        Assert.NotNull(Open()[Level.Hard].Stars(book[Level.Hard].Stages[1].Slots[0].Song));
    }

    [Fact]
    public void A_warning_about_the_file_is_not_made_longer()
    {
        Directory.CreateDirectory(_folder);
        System.IO.File.WriteAllText(File, "damaged");
        var book = Open();
        book.SceneTold(Level.Hard);
        Assert.StartsWith("Your career could not be read", book.TakeNews()!.Text);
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
            Assert.Equal(5, scene.Lines.Count);
            Assert.All(scene.Lines, line => Assert.InRange(line.Length, 10, 78));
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
        foreach (var i in Enumerable.Range(0, Scenes[0].Lines.Count - 1)) Assert.InRange((ends[i + 1] - ends[i]) / Scenes[0].Lines[i].Length, 0.035, 0.12); // seconds for each letter
        Assert.InRange(ends[^1] - ends[^2], 2, 4.5); // who waits next comes after the fans
        Assert.All(Enumerable.Range(0, Scenes.Count).Select(i => Run(Page(i))), each => Assert.InRange(each.StartOf(each.NextMoment), 12, 23));
    }

    [Fact]
    public void Green_does_not_go_on_before_the_player_has_seen_who_is_next()
    {
        var run = Run(Page(1));
        var there = Enumerable.Range(0, 400).Select(tick => 100 + tick * 0.1).First(run.IsAllThere);
        var visible = Enumerable.Range(0, 400).Select(tick => 100 + tick * 0.1).First(now => run.Line(5, now) >= 1);
        Assert.InRange(there - visible, 0.2, 1);
    }

    /// <summary>"Applause" next to a line that is still to come would spoil it.</summary>
    [Fact]
    public void How_the_band_is_doing_only_changes_after_the_last_line()
    {
        var run = Run(Page(7));
        var changes = Enumerable.Range(0, 400).Select(tick => 100 + tick * 0.1).First(now => run.Band(now) > 0);
        var last = Enumerable.Range(0, 400).Select(tick => 100 + tick * 0.1).First(now => run.Line(4, now) >= 1);
        Assert.InRange(changes - last, 1, 4);
        Assert.Equal((0f, 0f, Scenes[6].Band.Fans), (run.Band(changes - 0.2), run.Signal(changes - 0.2), run.Fans(changes - 0.2)));
        Assert.Equal((1f, 1f), (run.Band(changes + 2), run.Signal(changes + 2)));

        run.GoOn(101);
        Assert.Equal((1f, 1f, 8_000_000_041), (run.Band(101), run.Signal(101), run.Fans(101)));
        Assert.Equal(Scenes[0].Band.Strength, Run(Page(0)).Signal(100)); // nothing to give away yet
    }

    /// <summary>The joke is often in the last sentence, so that waits for its turn.</summary>
    [Fact]
    public void The_sentences_of_a_line_come_one_after_another()
    {
        Assert.Equal(new[] { "You bought a van.", "It only turns left.", "You plan around it." }, SceneRun.Cut("You bought a van. It only turns left. You plan around it."));
        Assert.Equal(new[] { "The amp hums when it's off." }, SceneRun.Cut("The amp hums when it's off."));
        Assert.All(Scenes.SelectMany(scene => scene.Lines), line => Assert.Equal(line, string.Join(" ", SceneRun.Cut(line))));

        var run = Run(Page(2));
        Assert.Equal(2, run.SentencesOf(2).Count);
        var starts = Enumerable.Range(0, 2).Select(i => Enumerable.Range(0, 4000).Select(tick => 100 + tick * 0.01).First(now => run.Sentence(2, i, now) > 0)).ToList();
        Assert.Equal(run.StartOf(3) + 100, starts[0], 1);
        Assert.InRange(starts[1] - starts[0], 1, 2);
        Assert.Equal(1f, run.Line(2, starts[1])); // the line itself is there with its first sentence
    }

    [Fact]
    public void The_title_makes_room_before_the_first_line()
    {
        var run = Run(Page(3));
        Assert.Equal((0f, 1f, 0f), (run.BigTitle(100), run.BigTitle(101), run.BigTitle(100 + run.StartOf(1))));
        run.GoOn(101);
        Assert.Equal(0f, run.BigTitle(101));
    }

    [Fact]
    public void The_moments_of_a_scene_follow_each_other()
    {
        var run = Run(Page(4));
        Assert.Equal((6, 7), (run.BandMoment, run.NextMoment));
        var starts = Enumerable.Range(0, 8).Select(run.StartOf).ToList();
        Assert.Equal(starts.OrderBy(start => start).Distinct(), starts);
        Assert.Equal((0f, 0f, 1f), (run.Room(100 + starts[5]), run.Band(100 + starts[6] - 0.01), run.Room(100 + starts[6]))); // the lines are out of the way when the band comes

        var second = starts[2] + 0.1;
        run.GoOn(100 + second);
        Assert.Equal(new[] { starts[0], starts[1], starts[2], second, second, second, second, second }, Enumerable.Range(0, 8).Select(run.StartOf), new Near());
        Assert.Equal((false, false, true, true), (run.IsSkipped(0), run.IsSkipped(2), run.IsSkipped(3), run.IsSkipped(7)));
    }

    [Fact]
    public void Green_first_brings_everything_and_then_goes_on()
    {
        var run = Run(Page(0), Page(1));
        run.GoOn(101);
        Assert.True(run.IsAllThere(101));
        Assert.Equal((1f, 0L), (run.Line(5, 101), run.Fans(101)));

        run.GoOn(102);
        Assert.Equal((Scenes[1], false, false), (run.Page.Scene, run.IsAllThere(102), run.IsOver));
        Assert.Equal(41, run.Fans(200));
        Assert.True(run.IsAllThere(200));

        run.GoOn(200);
        Assert.True(run.IsOver);
    }

    [Fact]
    public void The_fans_count_up_from_the_scene_before()
    {
        var run = Run(Page(2));
        var counts = Enumerable.Range(0, 1000).Select(tick => run.Fans(100 + tick * 0.02)).ToList();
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

        var without = new SongPicker(new CareerBook(Campaign.TheLastSignal with { Scenes = null }, TestSongs.Make(95), new CareerFile(File, 7), _ => { }), new[] { new Venue(1, "A") }, Level.Hard);
        without.Press(MenuButton.Orange, MenuPhase.Press);
        Assert.False(without.AsksForStory(MenuButton.Yellow, MenuPhase.Press));
    }

    [Fact]
    public void Blue_only_asks_for_another_character_while_orange_is_held()
    {
        var picker = new SongPicker(Open(), new[] { new Venue(1, "A") }, Level.Hard);
        Assert.False(picker.AsksForCharacter(MenuButton.Blue, MenuPhase.Press));
        picker.Press(MenuButton.Orange, MenuPhase.Press);
        Assert.True(picker.AsksForCharacter(MenuButton.Blue, MenuPhase.Press));
        Assert.False(picker.AsksForCharacter(MenuButton.Blue, MenuPhase.Hold));
        Assert.False(picker.AsksForCharacter(MenuButton.Yellow, MenuPhase.Press));
    }

    private sealed class Near : IEqualityComparer<double>
    {
        public bool Equals(double a, double b) => Math.Abs(a - b) < 1e-6;

        public int GetHashCode(double value) => 0;
    }

    private static ScenePage Page(int scene) => new(Scenes[scene], scene == 0 ? null : Scenes[scene - 1].Band, null, scene, 7);

    private static SceneRun Run(params ScenePage[] pages) => new(pages, 100);

    private static void ClearFirstStage(CareerBook book)
    {
        foreach (var slot in book[Level.Hard].Stages[0].Slots.Where(slot => slot.Kind != SlotKind.Secret).ToList()) Pass(book, slot);
    }

    /// <summary>Nothing can be saved during this.</summary>
    private void Block(Action action)
    {
        Directory.CreateDirectory(File + ".tmp"); // where the new file would be written
        action();
        Directory.Delete(File + ".tmp");
    }

    private static void Pass(CareerBook book, Slot slot, Level level = Level.Hard) =>
        book.SongEnded(slot.Song, level, new SongEnd(Failed: false, Practice: false, Bot: false, AsChosen: true, SpeedPercentage: 100, Stars: 3));

    private CareerBook Open(int songs = 95) => new(Campaign.TheLastSignal, TestSongs.Make(songs), new CareerFile(File, 7), error => { });
}
