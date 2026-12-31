using StageHero.Careers;
using StageHero.Songs;
using Xunit;

namespace StageHero.Tests;

/// <summary>What the page says at each step of a stage, in both careers.</summary>
public class CareerWordsTests
{
    private Career _career = new(Campaign.TheLastSignal, TestSongs.Make(95), Level.Hard);

    [Fact]
    public void A_stage_with_a_boss()
    {
        Says("9 songs until the boss", "9 songs to go", "Pass any 9 of these 12 songs to face Noise-Complaint Keith.");
        Assert.Equal("Locked", CareerWords.Status(_career, _career.Stages[1]));
        Assert.Equal("Lives next door. Owns a decibel meter.", CareerWords.About(_career, _career.Stages[0]));

        Pass(5);
        Says("4 more songs until the boss", "4 more songs to go", "Pass 4 more songs in this stage to face Noise-Complaint Keith.");

        Pass(4);
        Says("Noise-Complaint Keith is waiting", "Boss is waiting", "Noise-Complaint Keith is waiting for you at the end of this stage.");
        Assert.Equal("\"That's it. I'm pulling the plug!\"", CareerWords.About(_career, _career.Stages[0]));
        Assert.Equal("Pass this song to beat Noise-Complaint Keith and open stage 2.", CareerWords.Goal(_career, Slot(1, SlotKind.Boss)));

        Pass(1, SlotKind.Boss);
        Says("Noise-Complaint Keith beaten", "Boss beaten", "Noise-Complaint Keith is beaten. Pass 4 more songs to complete this stage.");
        Assert.Equal("Still writes it all down. With stars now.", CareerWords.About(_career, _career.Stages[0]));

        Pass(3);
        Says("Noise-Complaint Keith beaten", "Boss beaten", "Noise-Complaint Keith is beaten. Pass 1 more song to complete this stage.");
        Assert.Equal("The secret song is open. Pass it to complete this stage.", CareerWords.Goal(_career, Slot(1, SlotKind.Secret)));

        Pass(1, SlotKind.Secret);
        Says("Noise-Complaint Keith beaten", "Boss beaten", "Every song in this stage is passed. Play any of them again for more stars.");
    }

    [Fact]
    public void A_stage_with_only_an_encore()
    {
        _career = Gh3Songs.Career(Level.Hard);
        Says("4 songs to go", "4 songs to go", "Pass all 4 songs to open tier 2 and the encore.", "Pass 4 songs to open tier 2 and the encore.");

        Pass(4);
        Says("Cleared", "Cleared", "The crowd wants an encore. It is at the end of this tier. Tier 2 is open too.", "The crowd is calling you back!");
        Assert.Equal("The crowd wants an encore. Tier 2 is open too.", CareerWords.Goal(_career, Slot(1, SlotKind.Encore)));

        Pass(1, SlotKind.Encore);
        Says("Cleared", "Cleared", "Every song in this tier is passed. Play any of them again for more stars.", "Encore played. Some of them are still clapping.");
    }

    [Theory]
    [InlineData(false, "Jon Protello beaten", "A fuller rock meter at the end gives more stars.", "The crowd wants an encore. It is at the end of this tier. Tier 3 is open too.")]
    [InlineData(true, "Jon Protello skipped", "You skipped Jon Protello. Come back any time!", "You skipped Jon Protello, but can still win this battle.")]
    public void A_stage_with_a_guitar_battle_before_the_encore(bool skips, string status, string nextStep, string goal)
    {
        _career = Gh3Songs.Career(Level.Hard);
        Pass(4);
        Says("4 songs until the boss", "4 songs to go", "Pass all 4 songs to face Jon Protello.", "Pass 4 songs to get your shot at the boss.", number: 2);

        Pass(4, number: 2);
        Says("Jon Protello is waiting", "Boss is waiting", "Jon Protello is waiting for you at the end of this tier.", "Stage Power phrases give attacks. Tilt to send them!", number: 2);
        var boss = Slot(2, SlotKind.Boss);
        Assert.Equal("Knock out Jon Protello before time runs out. That opens tier 3 and the encore.", CareerWords.Goal(_career, boss));

        Assert.False(_career.EncoreIsWaiting(_career.Stages[1]));
        if (skips) _career.Skip(boss);
        else Pass(1, SlotKind.Boss, number: 2);
        Assert.Equal(goal, CareerWords.Goal(_career, boss));
        Assert.Equal(status, CareerWords.Status(_career, _career.Stages[1]));
        Assert.Equal(("End of tier 2", "The encore", "One more song", "The crowd is calling you back!"), CareerWords.Ending(_career, _career.Stages[1]));
        Assert.True(_career.EncoreIsWaiting(_career.Stages[1]) && _career.IsOpen(_career.Stages[2]));

        Pass(1, SlotKind.Encore, number: 2);
        Assert.False(_career.EncoreIsWaiting(_career.Stages[1]));
        Assert.Equal(skips ? "You skipped Jon Protello, but can still win this battle." : "Every song in this tier is passed. Play any of them again for more stars.", CareerWords.Goal(_career, boss));
        Assert.Equal(status, CareerWords.Status(_career, _career.Stages[1]));
        Assert.Equal(nextStep, CareerWords.NextStep(_career, _career.Stages[1]));
    }

    [Fact]
    public void The_last_boss_is_the_end_of_the_career()
    {
        _career = Gh3Songs.Career(Level.Hard);
        foreach (var slot in _career.Slots.SkipLast(1).ToList()) _career.Pass(slot.Song, 3);

        Assert.Equal("Knock out Hal Fyre before time runs out.", CareerWords.Goal(_career, _career.Slots.Last()));
    }

    [Fact]
    public void A_boss_whose_song_the_game_dropped_is_not_promised_or_beaten()
    {
        var boss = Slot(1, SlotKind.Boss).Song.Id;
        _career = new Career(Campaign.TheLastSignal, TestSongs.Make(95).Where(song => song.Id != boss).ToList(), Level.Hard, _career.Save());
        Says("9 songs to go", "9 songs to go", "Pass any 9 of these 12 songs to open stage 2.");
        Assert.Equal("Pass 9 songs in stage 1 to open stage 2.", _career.WhyLocked(_career.Stages[1].Slots[0]));
        var stage = _career.Stages[0];
        Assert.Equal(("stage 1", stage.Title, "The songs", "Pass 9 songs to open stage 2."), CareerWords.Ending(_career, stage));
        Assert.Equal("The boss's song is missing. So is the boss.", CareerWords.About(_career, stage));

        Pass(7);
        Assert.Equal("Passed! 1 more song to open stage 2.", Pass(1).Text);
        Assert.StartsWith("Passed! Stage 2 is open", Pass(1).Text);
        Says("Cleared", "Cleared", "Pass 4 more songs to complete this stage.", "Play any song again for more stars.");
    }

    [Fact]
    public void An_empty_list_has_nothing_to_go_for() => Assert.Equal("", CareerWords.Goal(_career, null));

    private void Says(string status, string brief, string goal, string? nextStep = null, int number = 1)
    {
        var stage = _career.Stages[number - 1];
        Assert.Equal(status, CareerWords.Status(_career, stage));
        Assert.Equal(brief, CareerWords.Status(_career, stage, brief: true));
        Assert.Equal(goal, CareerWords.Goal(_career, stage.Slots[0]));
        if (nextStep is not null) Assert.Equal(nextStep, CareerWords.NextStep(_career, stage));
    }

    private Slot Slot(int stage, SlotKind kind) => _career.Stages[stage - 1].Slots.First(slot => slot.Kind == kind);

    /// <summary>Passes the next songs of a stage that are not passed yet.</summary>
    private CareerNews Pass(int count, SlotKind kind = SlotKind.Song, int number = 1) =>
        _career.Stages[number - 1].Slots.Where(slot => slot.Kind == kind && _career.Stars(slot.Song) is null).Take(count).ToList().ConvertAll(slot => _career.Pass(slot.Song, 3)).Last();
}
