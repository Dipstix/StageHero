using StageHero.Audio;
using StageHero.Backdrops;
using StageHero.Careers;
using StageHero.Play;
using StageHero.Songs;
using Xunit;

namespace StageHero.Tests;

public sealed class StorySoundTests
{
    public static IEnumerable<object[]> Sounds => Enum.GetValues<StoryEffect>().Select(effect => new object[] { effect });

    [Theory]
    [MemberData(nameof(Sounds))]
    public void Every_sound_is_there_as_a_short_file_without_notes(StoryEffect effect)
    {
        var (rate, channels, seconds, words) = Read(effect);
        Assert.Equal(2, channels);
        Assert.InRange(rate, 22050, 44100);
        if (StoryEffects.IsPlace(effect)) Assert.InRange(seconds, 10, 20);
        else if (effect == StoryEffect.CoinCount) Assert.InRange(seconds, 1, 2);
        else Assert.InRange(seconds, 0.2, 4.1);
        Assert.DoesNotContain("title", words, StringComparison.OrdinalIgnoreCase); // nothing about where or when it was made
        Assert.DoesNotContain("date=", words, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("\\", words);
    }

    [Fact]
    public void All_sounds_together_are_small() => Assert.InRange(Enum.GetValues<StoryEffect>().Sum(effect =>
    {
        using var file = StoryEffects.Open(effect);
        return file.Length;
    }), 200_000, 1_500_000);

    [Fact]
    public void Each_star_of_a_row_is_a_little_higher_and_other_sounds_stay_as_they_are()
    {
        var stars = Enumerable.Range(0, 5).Select(nth => StoryEffects.PitchOf(StoryEffect.Star, nth)).ToList();
        Assert.Equal(stars.Distinct().OrderBy(pitch => pitch), stars);
        Assert.Equal((1f, stars[^1]), (stars[0], StoryEffects.PitchOf(StoryEffect.Star, 9)));
        Assert.InRange(stars[^1], 1.5f, 1.8f);
        Assert.All(Enumerable.Range(0, 5), nth => Assert.Equal(1f, StoryEffects.PitchOf(StoryEffect.Trophy, nth)));
        var lines = SceneDirections.Always.Where(cue => cue.Sound == StoryEffect.Line).Select(cue => cue.Pitch).ToList();
        Assert.Equal(4, lines.Distinct().Count()); // not like a machine
        Assert.All(lines, pitch => Assert.InRange(pitch, 0.9f, 1.1f));
    }

    [Fact]
    public void Every_scene_has_a_place_and_sounds_that_come_in_its_lines()
    {
        Assert.Equal(SceneDirections.All.Count, SceneDirections.All.Select(direction => direction.Place).Distinct().Count());
        var used = SceneDirections.All.SelectMany(direction => direction.Sounds.Select(cue => cue.Sound).Concat(direction.Places)).Concat(SceneDirections.Always.Select(cue => cue.Sound)).Concat(StoryEffects.Rewards).Distinct().ToList();
        Assert.Equal(Enum.GetValues<StoryEffect>().OrderBy(effect => effect), used.OrderBy(effect => effect)); // none is made for nothing
        Assert.All(SceneDirections.All, direction => Assert.True(StoryEffects.IsPlace(direction.Place)));
        Assert.All(SceneDirections.All.SelectMany(direction => direction.Sounds), cue => Assert.False(StoryEffects.IsPlace(cue.Sound)));
    }

    [Fact]
    public void Each_sound_belongs_to_a_sentence_that_is_there_and_two_loud_ones_do_not_begin_together()
    {
        for (var i = 0; i < SceneDirections.All.Count; i++)
        {
            var (run, direction) = (Run(i), SceneDirections.All[i]);
            Assert.All(direction.Sounds.Where(cue => cue.Moment > 0), cue => Assert.InRange(cue.Sentence, 0, run.SentencesOf(cue.Moment - 1).Count - 1));
            var starts = direction.Sounds.Select(cue => run.PlannedStartOf(cue.Moment, cue.Sentence) + cue.After).ToList();
            Assert.Equal(starts.OrderBy(start => start), starts); // in the order in which they are heard
            Assert.All(starts.Zip(starts.Skip(1)), pair => Assert.InRange(pair.Second - pair.First, 0.5, 30));
            Assert.All(starts, start => Assert.InRange(start, 0, run.StartOf(run.BandMoment)));
        }
    }

    [Fact]
    public void Each_sound_comes_once_and_at_its_time()
    {
        var run = Run(3);
        var timer = new CueTimer();
        var heard = new List<(StoryEffect Sound, double At)>();
        for (var now = 100d; now < 130; now += 0.05) timer.Update(run, SceneDirections.All[3], now, cue => heard.Add((cue.Sound, now - 100)));

        Assert.Equal(new[] { StoryEffect.Title, StoryEffect.HandBell, StoryEffect.Onions, StoryEffect.Sniff, StoryEffect.Container, StoryEffect.ShipHorns, StoryEffect.Count, StoryEffect.Next }, heard.Select(each => each.Sound).Where(sound => sound != StoryEffect.Line));
        Assert.Equal(4, heard.Count(each => each.Sound == StoryEffect.Line));
        Assert.Equal(run.PlannedStartOf(4, 1) + 0.5, heard.Single(each => each.Sound == StoryEffect.ShipHorns).At, 1); // "At the same second."
        Assert.True(run.PlannedStartOf(4, 1) > run.PlannedStartOf(4, 0) + 1);
    }

    [Fact]
    public void Who_does_not_wait_does_not_hear_all_sounds_at_once()
    {
        var run = Run(3);
        var timer = new CueTimer();
        var heard = new List<StoryEffect>();
        timer.Update(run, SceneDirections.All[3], 101, cue => heard.Add(cue.Sound));
        run.GoOn(101.1);
        for (var now = 101.1; now < 130; now += 0.05) timer.Update(run, SceneDirections.All[3], now, cue => heard.Add(cue.Sound));
        Assert.Equal(new[] { StoryEffect.Title, StoryEffect.Next }, heard);
    }

    [Fact]
    public void A_sound_that_was_about_to_come_in_a_line_does_not_come_after_the_player_hurried()
    {
        for (var i = 0; i < SceneDirections.All.Count; i++)
        {
            foreach (var cue in SceneDirections.All[i].Sounds.Where(cue => cue.After > 0))
            {
                var run = Run(i);
                var timer = new CueTimer();
                var heard = new List<StoryEffect>();
                var hurried = 100 + run.PlannedStartOf(cue.Moment, cue.Sentence) + cue.After - 0.02;
                for (var now = 100d; now < hurried; now += 0.05) timer.Update(run, SceneDirections.All[i], now, each => heard.Add(each.Sound));
                run.GoOn(hurried);
                for (var now = hurried; now < 150; now += 0.05) timer.Update(run, SceneDirections.All[i], now, each => heard.Add(each.Sound));
                Assert.DoesNotContain(cue.Sound, heard);
                Assert.Equal(StoryEffect.Next, heard[^1]);
            }
        }
    }

    [Fact]
    public void Before_the_last_boss_everything_goes_quiet_and_the_end_begins_with_the_last_chord()
    {
        var (quiet, end) = (SceneDirections.All[6], SceneDirections.All[7]);
        var run = Run(6);
        var stops = 100 + run.StartOf(4);
        Assert.Equal((StoryEffect.Festival, true), (quiet.PlaceAt(run, stops - 0.1), quiet.HasMusic(run, stops - 0.1)));
        Assert.Equal((null, false), (quiet.PlaceAt(run, stops + 0.1), quiet.HasMusic(run, stops + 0.1)));
        run.GoOn(101);
        Assert.Null(quiet.PlaceAt(run, 101));

        run = Run(7);
        Assert.Equal((false, true), (end.HasMusic(run, 101), end.HasMusic(run, 100.1 + run.StartOf(2))));
        Assert.Equal((StoryEffect.Everywhere, StoryEffect.Ovation), (end.PlaceAt(run, 101), end.PlaceAt(run, 130))); // the hum turns out to be applause
        run.GoOn(101);
        Assert.Equal((StoryEffect.Ovation, true), (end.PlaceAt(run, 101), end.HasMusic(run, 101)));
        Assert.All(SceneDirections.All.Take(6), direction => Assert.True(direction.HasMusic(Run(0), 100)));
    }

    [Fact]
    public void The_song_of_a_scene_is_the_one_that_comes_next()
    {
        var career = new Career(Campaign.TheLastSignal, TestSongs.Make(95), Level.Hard);
        var (first, second) = (career.Stages[0], career.Stages[1]);
        ScenePage Page(int scene) => new(LastSignalScenes.All[scene], null, scene < 7 ? career.Stages[scene] : null, scene, 7);

        Assert.Equal(first.Slots[0].Song, StoryMusic.For(career, Page(0), null, null, first.Slots[0]));
        Assert.Equal(second.Slots[0].Song, StoryMusic.For(career, Page(1), null, second.Slots[0], first.Slots[9])); // the list is still at the boss, and goes there after the scene
        Assert.Equal(second.Slots[4].Song, StoryMusic.For(career, Page(1), null, null, second.Slots[4])); // the player reads it once more
        Assert.Equal(first.Slots[2].Song, StoryMusic.For(career, Page(0), first.Slots[2].Song, null, first.Slots[2]));
        Assert.Equal(first.Slots[0].Song, StoryMusic.For(career, Page(7), null, null, career.Stages[6].Slots[3])); // it ends with the song that it began with
    }

    [Fact]
    public void A_song_that_is_still_a_secret_is_not_heard()
    {
        var career = new Career(Campaign.TheLastSignal, TestSongs.Make(95), Level.Hard);
        var hidden = career.Slots.First(career.IsHidden);
        var page = new ScenePage(LastSignalScenes.All[1], null, career.Stages[hidden.Stage - 1], 1, 7);
        var song = StoryMusic.For(career, page, null, hidden, hidden);
        Assert.NotEqual(hidden.Song, song);
        Assert.Contains(career.Stages[hidden.Stage - 1].Slots, slot => slot.Song == song && !career.IsHidden(slot));
    }

    /// <summary>Reads what an .ogg file says about itself: its first page, the notes after it, and how many samples there are at its end.</summary>
    private static (int Rate, int Channels, double Seconds, string Words) Read(StoryEffect effect)
    {
        using var stream = StoryEffects.Open(effect);
        using var copy = new MemoryStream();
        stream.CopyTo(copy);
        var file = copy.ToArray();
        var text = System.Text.Encoding.Latin1.GetString(file);
        Assert.StartsWith("OggS", text);
        var first = text.IndexOf("\u0001vorbis", StringComparison.Ordinal);
        var rate = BitConverter.ToInt32(file, first + 12);
        var samples = BitConverter.ToInt64(file, text.LastIndexOf("OggS", StringComparison.Ordinal) + 6);
        var notes = text.IndexOf("\u0003vorbis", StringComparison.Ordinal);
        return (rate, file[first + 11], samples / (double)rate, text[notes..text.IndexOf("\u0005vorbis", StringComparison.Ordinal)]);
    }

    private static SceneRun Run(int scene) => new(new[] { new ScenePage(LastSignalScenes.All[scene], null, null, scene, 7) }, 100);
}
