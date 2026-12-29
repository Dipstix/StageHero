using StageHero.Careers;
using StageHero.Play;
using StageHero.Songs;
using Xunit;

namespace StageHero.Tests;

public sealed class BossTests
{
    private const double SongEnd = 220; // the rounds of the last boss start at 0, 60, 120 and 180

    private double _time = -1;

    private static Boss BossOf(int stage) => Story.TheLastSignal[stage - 1] is var story ? new Boss(story.BossName!, story.Gimmick!) : null!;

    /// <summary>Plays up to a time, 20 frames per second. One note is hit each half second unless told otherwise.</summary>
    private List<(double Time, BossTurn Turn)> Play(BossFight fight, double until, Func<double, Playing>? player = null)
    {
        var turns = new List<(double, BossTurn)>();
        for (; _time < until; _time += 0.05) turns.Add((_time, fight.Update(_time, (player ?? Perfect)(_time))));
        return turns;
    }

    /// <summary>What was shown, in order.</summary>
    private static List<Cue> AlertsIn(IEnumerable<(double Time, BossTurn Turn)> turns)
    {
        var cues = new List<Cue>();
        Cue? last = null;
        foreach (var (_, turn) in turns)
        {
            if (turn.Alert?.Cue is { } cue && cue != last) cues.Add(cue);
            last = turn.Alert?.Cue;
        }

        return cues;
    }

    private static Playing Perfect(double time) => new(Notes(time), 200, Notes(time), true, false);

    private static Playing Hopeless(double time) => new(Notes(time), 200, 0, false, false);

    private static int Notes(double time) => Math.Max(0, (int)(time * 2));

    [Fact]
    public void Every_boss_has_a_trick_of_its_own() =>
        Assert.Equal(Enum.GetValues<Trick>().Where(trick => trick is not (Trick.FastNotes or Trick.Overtime)), Story.TheLastSignal.Select(stage => stage.Gimmick!.Trick).Append(Story.LastStand.Trick).OrderBy(trick => trick)); // those two are only for players who keep their notes

    [Fact]
    public void A_boss_says_who_they_are_and_what_they_do_and_then_makes_way()
    {
        for (var stage = 1; stage <= 7; stage++)
        {
            _time = -1;
            var fight = new BossFight(BossOf(stage), SongEnd);

            Assert.All(Play(fight, 0), each => Assert.Null(each.Turn.Announcement));
            Assert.All(Play(fight, stage == 7 ? 2.9 : 5.9), each => Assert.Equal((BossOf(stage).Gimmick.Name, BossOf(stage).Gimmick.Rule), (each.Turn.Announcement!.Title, each.Turn.Announcement.Detail)));
            if (stage < 7) Assert.All(Play(fight, SongEnd).Skip(3), each => Assert.Null(each.Turn.Announcement));
        }
    }

    [Fact]
    public void A_pause_shows_the_rule_of_the_round()
    {
        var turns = Play(new BossFight(BossOf(7), SongEnd), SongEnd);

        Assert.Equal(new[] { "Final Broadcast", "Short Circuit", "Last Call", "Paid Crowd", "Silence" }, turns.Select(each => each.Turn.Rule.Title).Distinct());
        Assert.All(turns, each => Assert.NotEmpty(each.Turn.Rule.Detail));
    }

    [Theory]
    [InlineData(Side.Power, Cue.Bell, Cue.Safe, Cue.PowerLost)]
    [InlineData(Side.Crowd, Cue.Overtime, Cue.PaidAgain, Cue.CrowdWon)]
    [InlineData(Side.Both, Cue.LightsOut, Cue.Silence, Cue.LightBack, Cue.LightBackForGood)]
    public void A_signal_is_where_it_matters(Side side, params Cue[] cues) =>
        Assert.Equal(cues, Enum.GetValues<Cue>().Where(cue => new Alert(cue, 0, 1).Side == side));

    [Fact]
    public void Only_what_helps_the_player_is_good_news() =>
        Assert.Equal(new[] { Cue.Safe, Cue.CrowdWon, Cue.LightBack, Cue.LightBackForGood }, Enum.GetValues<Cue>().Where(cue => new Alert(cue, 0, 1).IsGood));

    [Theory]
    [InlineData(1, 60)]
    [InlineData(1, 176.2)]
    [InlineData(7, 150)]
    [InlineData(7, 342)]
    public void The_lights_only_go_out_after_a_warning_and_are_back_at_the_end(int stage, double end)
    {
        var lastStand = stage == 7 ? end - Math.Min(40, end / 4) : end;
        var turns = Play(new BossFight(BossOf(stage), end), end);
        var starts = Enumerable.Range(1, turns.Count - 1).Where(i => turns[i].Time < lastStand && turns[i].Turn.Darkness > 0 && turns[i - 1].Turn.Darkness == 0).ToList();

        Assert.NotEmpty(starts);
        Assert.All(starts, i => Assert.Equal(Cue.LightsOut, turns[i - 10].Turn.Alert?.Cue));
        Assert.Equal(0, turns[^1].Turn.Darkness);
    }

    [Fact]
    public void The_bell_takes_half_the_power_of_a_player_who_does_not_use_it()
    {
        var turns = Play(new BossFight(BossOf(3), SongEnd), SongEnd);
        var losses = turns.Where(each => each.Turn.PowerLoss > 0).ToList();

        Assert.Equal(0.5, losses[0].Turn.PowerLoss);
        Assert.InRange(losses[0].Time, 21.9, 22.2);
        Assert.InRange(losses[1].Time - losses[0].Time, 29.9, 30.1); // once for each bell
        Assert.Equal(Cue.PowerLost, losses[0].Turn.Alert?.Cue);
        Assert.Equal(new int?[] { 6, 5, 4, 3, 2, 1 }, turns.Where(each => each.Time < losses[0].Time).Select(each => each.Turn.Alert?.Count).OfType<int?>().Distinct());
        Assert.Equal(Cue.Bell, turns.First(each => each.Turn.Alert is not null).Turn.Alert!.Cue);
    }

    [Fact]
    public void Using_the_power_at_any_time_while_the_bell_counts_is_enough()
    {
        var turns = Play(new BossFight(BossOf(3), SongEnd), 45, time => Perfect(time) with { PowerIsOn = time is > 18 and < 19 });

        Assert.All(turns, each => Assert.Equal(0, each.Turn.PowerLoss));
        Assert.Equal(Cue.Safe, turns.First(each => each.Time > 18.5).Turn.Alert?.Cue);
        Assert.Null(turns.First(each => each.Time > 20).Turn.Alert);
    }

    [Fact]
    public void Everything_counts_double_in_overtime()
    {
        var turns = Play(new BossFight(BossOf(4), SongEnd), SongEnd);
        var overtime = turns.Where(each => each.Turn.CrowdPerHit == 2).ToList();

        Assert.All(overtime, each => Assert.Equal((2, "Overtime"), (each.Turn.CrowdPerSlip, each.Turn.Sign.Name)));
        Assert.Equal(("10", Cue.Overtime), (overtime[0].Turn.Sign.Status, overtime[0].Turn.Alert?.Cue));
        Assert.InRange(overtime.Count(each => each.Turn.Alert is not null) * 0.05, 10, 11); // each time only at the start
        Assert.InRange(overtime.TakeWhile(each => each.Time < 31).Average(each => each.Turn.Sign.Part), 0.49, 0.51);
        Assert.InRange(overtime[^1].Turn.Sign.Part, 0, 0.02); // it runs out
        Assert.All(turns.Except(overtime), each => Assert.Equal((1, 1, "", null), (each.Turn.CrowdPerHit, each.Turn.CrowdPerSlip, each.Turn.Sign.Status, each.Turn.Alert)));
        Assert.InRange(overtime.Count * 0.05, 69, 71); // seven shifts of ten seconds
    }

    [Fact]
    public void A_paid_crowd_is_won_with_ten_in_a_row_until_it_is_paid_again()
    {
        var turns = Play(new BossFight(BossOf(6), SongEnd), 65);

        Assert.True(At(4.2).CrowdLoss > 0);
        Assert.Equal(0.5, At(4.2).CrowdPerHit);
        Assert.Equal(("8 / 10", 0.8), (At(4.2).Sign.Status, At(4.2).Sign.Part));
        Assert.Equal((1, 0, Cue.CrowdWon), (At(5.5).CrowdPerHit, At(5.5).CrowdLoss, At(5.5).Alert!.Cue));
        Assert.Equal(new Sign("Paid Crowd", "10 / 10", 1, SignKind.Done), At(5.5).Sign); // for a moment
        Assert.Equal("", At(7).Sign.Status);
        Assert.Equal((0.5, Cue.PaidAgain), (At(31).CrowdPerHit, At(31).Alert!.Cue));
        Assert.Equal(("", "0 / 15"), (At(40).Sign.Status, At(60.1).Sign.Status)); // it takes more each time

        BossTurn At(double time) => turns.Last(each => each.Time <= time).Turn;
    }

    [Fact]
    public void A_paid_crowd_starts_counting_again_after_a_miss_and_waits_for_the_first_note()
    {
        var turns = Play(new BossFight(BossOf(6), SongEnd), 9, time => time < 3 ? default : new Playing((int)(time * 2), 200, time < 6 ? 8 : (int)((time - 6) * 2), false, false));

        Assert.All(turns.Where(each => each.Time < 3), each => Assert.Equal(0, each.Turn.CrowdLoss));
        Assert.StartsWith("8 /", turns.Last(each => each.Time < 6).Turn.Sign.Status);
        Assert.StartsWith("5 /", turns[^1].Turn.Sign.Status);
    }

    [Fact]
    public void A_crowd_that_is_not_won_yet_is_not_paid_again() =>
        Assert.Equal("5 / 10", Play(new BossFight(BossOf(6), SongEnd), 33.02, time => new((int)time, 200, time < 28 ? 0 : (int)(time - 28), false, false))[^1].Turn.Sign.Status);

    [Fact]
    public void There_is_no_second_silence_when_the_song_is_nearly_over()
    {
        var silence = Play(new BossFight(BossOf(7), SongEnd), SongEnd, time => new(1, 50, Math.Max(0, (int)(time - 191)), false, false)).Where(each => each.Turn.Sign.Name == "Silence").ToList();

        Assert.Equal(new[] { Cue.Silence, Cue.LightBackForGood }, silence.Select(each => each.Turn.Alert?.Cue).OfType<Cue>().Distinct());
    }

    [Fact]
    public void Stage_Power_keeps_a_paid_crowd_from_leaving() =>
        Assert.All(Play(new BossFight(BossOf(6), SongEnd), 20, time => Hopeless(time) with { PowerIsOn = true }), each => Assert.Equal(0, each.Turn.CrowdLoss));

    [Fact]
    public void The_last_boss_has_three_rounds_and_a_last_stand()
    {
        var turns = Play(new BossFight(BossOf(7), SongEnd), SongEnd);

        Assert.Equal(new[] { "Short Circuit", "Last Call", "Paid Crowd", "Silence" }, turns.Select(each => each.Turn.Sign.Name).Distinct());
        Assert.Equal(new[] { "Final Broadcast", "Short Circuit", "Last Call", "Paid Crowd", "Silence" }, turns.Select(each => each.Turn.Announcement?.Title).OfType<string>().Distinct());
        Assert.InRange(turns.First(each => each.Turn.Announcement?.Title == "Last Call").Time, 55.9, 56.1); // the player can read it first
        Assert.Equal("Last Call", turns.First(each => each.Time > 60.1).Turn.Sign.Name);
    }

    [Fact]
    public void A_perfect_player_breaks_the_silence_twice_and_has_some_light_at_the_end()
    {
        var silence = Play(new BossFight(BossOf(7), SongEnd), SongEnd, time => Quick(time)).Where(each => each.Turn.Sign.Name.StartsWith("Silence")).ToList();

        Assert.Equal(new[] { Cue.Silence, Cue.LightBack, Cue.Silence, Cue.LightBackForGood }, AlertsIn(silence));
        Assert.InRange(SongEnd - silence.First(each => each.Turn.Alert?.Cue == Cue.LightBackForGood).Time, 6, 14);
        Assert.Equal(0, silence[^1].Turn.Darkness);
        Assert.Equal(new[] { "Silence", "Silence again" }, silence.Select(each => each.Turn.Sign.Name).Distinct());

        // Four notes per second, like the hard part of a hard song.
        static Playing Quick(double time) => new((int)(time * 4), (int)((SongEnd - time) * 4), Math.Max(0, (int)(time * 4)), false, false);
    }

    [Fact]
    public void The_silence_stays_as_dark_as_it_gets_until_most_of_the_streak_is_there()
    {
        var turns = Play(new BossFight(BossOf(7), SongEnd), SongEnd).Where(each => each.Time is > 181 and < 199.9).ToList(); // 40 of 50 come at 200

        Assert.All(turns, each => Assert.Equal(1, each.Turn.Darkness, 6));

        _time = -1;
        Assert.Equal(1, Play(new BossFight(BossOf(7), SongEnd), SongEnd, Hopeless)[^1].Turn.Darkness, 3);
    }

    [Theory]
    [InlineData(1.7)]
    [InlineData(3)]
    [InlineData(4)]
    [InlineData(6)]
    public void Everything_the_crowd_does_in_the_third_round_is_shown(double notesPerSecond)
    {
        var turns = Play(new BossFight(BossOf(7), SongEnd), 180, time => new(1, 200, Math.Max(0, (int)(time * notesPerSecond)), false, false)).Where(each => each.Time > 120).ToList();

        Assert.Equal(new[] { Cue.CrowdWon, Cue.PaidAgain, Cue.CrowdWon }, AlertsIn(turns).Where(cue => cue != Cue.LightsOut));
    }

    [Fact]
    public void Going_far_back_in_small_steps_starts_the_battle_where_it_ends()
    {
        var fight = new BossFight(BossOf(3), SongEnd);
        Play(fight, 100);
        for (_time = 100; _time > 10; _time -= 0.2) Assert.Equal(0, fight.Update(_time, Perfect(_time)).PowerLoss);

        Assert.Null(fight.Update(10, Perfect(10)).Alert);
        Assert.Equal(Cue.Bell, Play(fight, 16.2)[^1].Turn.Alert?.Cue);
    }

    [Theory]
    [InlineData(Level.Easy, "0 / 5", "0 / 7")]
    [InlineData(Level.Medium, "0 / 8", "0 / 11")]
    [InlineData(Level.Expert, "0 / 10", "0 / 15")]
    public void A_paid_crowd_wants_fewer_hits_on_the_lower_difficulties(Level level, string first, string again)
    {
        var turns = Play(new BossFight(BossOf(6), SongEnd, level: level), 31, time => new((int)time, 200, time is < 5 or > 28 ? 0 : 20, false, false));
        Assert.Equal((first, again), (turns.First(each => each.Turn.Sign.Status != "").Turn.Sign.Status, turns[^1].Turn.Sign.Status));
    }

    [Fact]
    public void Going_back_in_the_song_starts_the_round_again()
    {
        var fight = new BossFight(BossOf(6), SongEnd);
        Assert.Equal("", Play(fight, 20)[^1].Turn.Sign.Status);

        _time = 1;
        Assert.Equal("0 / 10", fight.Update(1, new Playing(0, 200, 0, false, false)).Sign.Status);
    }

    [Theory]
    [InlineData(3, 40)]
    [InlineData(3, 19)]
    [InlineData(4, 40)]
    [InlineData(6, 45)]
    [InlineData(7, 80)]
    [InlineData(7, 215)]
    public void After_a_pause_the_boss_waits_until_the_song_is_back_where_it_was(int stage, double pausedAt)
    {
        var fight = new BossFight(BossOf(stage), SongEnd);
        var before = Play(fight, pausedAt)[^1];

        _time = before.Time - 2.5;
        Assert.All(Play(fight, before.Time - 0.01), each => Assert.Equal(before.Turn with { CrowdLoss = 0, PowerLoss = 0 }, each.Turn));

        var after = Play(fight, pausedAt + 3)[^1].Turn;
        _time = -1;
        Assert.Equal(Play(new BossFight(BossOf(stage), SongEnd), pausedAt + 3)[^1].Turn.Sign, after.Sign); // as if there had been no pause
    }

    [Fact]
    public void The_bell_does_not_ring_for_a_player_without_enough_power() =>
        Assert.All(Play(new BossFight(BossOf(3), SongEnd), SongEnd, Hopeless), each => Assert.Equal((0, null), (each.Turn.PowerLoss, each.Turn.Alert)));

    [Fact]
    public void The_bell_does_not_count_for_a_player_who_comes_in_late()
    {
        var fight = new BossFight(BossOf(3), SongEnd);
        _time = 45;

        Assert.Equal(0, fight.Update(45, Perfect(45)).PowerLoss);
    }

    [Fact]
    public void The_silence_asks_for_less_when_there_are_few_notes_left()
    {
        var fight = new BossFight(BossOf(7), SongEnd);

        Assert.Equal("0 / 15", fight.Update(181, new Playing(100, 45, 80, false, false)).Sign.Status);
    }
}
