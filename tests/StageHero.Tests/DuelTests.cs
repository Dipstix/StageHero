using StageHero.Careers;
using StageHero.Play;
using StageHero.Songs;
using Xunit;

namespace StageHero.Tests;

public sealed class DuelTests
{
    [Theory]
    [InlineData(DuelResult.Lost, false, true)] // they carried on
    [InlineData(DuelResult.Won, true, true)]
    [InlineData(DuelResult.Won, false, false)] // the song ends with the win
    [InlineData(DuelResult.None, false, false)]
    public void Notes_go_on_counting_when_the_song_outlasts_the_battle(DuelResult result, bool inLastPart, bool counts) => Assert.Equal(counts, Duel.PlaysOn(result, inLastPart));

    private const double Frame = 0.05;
    private const double Lead = 2;

    /// <summary>With every attack there is, and round numbers.</summary>
    private static readonly Rival Boss = new(
        "Rival", Enum.GetValues<Attack>().Where(attack => attack != Attack.DeathDrain).ToArray(), DrainAt: 1000,
        Slips: Always(0.4), SlipsOnBrokenString: Always(0.2), PushSeconds: Always(0.5), TapSeconds: Always(0.5), Gain: Always(0.01), Loss: Always(0.04));

    private double _time;
    private Tally _player;
    private Tally _rival;

    private static ByLevel Always(double value) => new(value, value, value, value);

    private static double GainOn(Level level) => new ByLevel(0.0145, 0.01, 0.00875, 0.0075)[level];

    private static double LossOn(Level level) => new ByLevel(0.02, 0.01, 0.01335, 0.0187)[level];

    /// <summary>A battle that has just begun.</summary>
    private Duel New(Level level = Level.Hard, int seed = 1, Rival? boss = null)
    {
        (_time, _player, _rival) = (0, default, default);
        var duel = new Duel(boss ?? Boss, level, seed);
        Step(duel);
        return duel;
    }

    private void Step(Duel duel, bool fires = false, int pushes = 0, params int[] taps)
    {
        _time += Frame;
        duel.Update(new DuelMoment(_time, _player, _rival, Lead, fires, taps, pushes));
    }

    private void Wait(Duel duel, double seconds)
    {
        for (var end = _time + seconds - Frame / 2; _time < end;) Step(duel);
    }

    private void WinPhrase(Duel duel, bool fires = false)
    {
        _player = _player with { Phrases = _player.Phrases + 1 };
        Step(duel, fires);
    }

    private void BossWinsPhrase(Duel duel)
    {
        _rival = _rival with { Phrases = _rival.Phrases + 1 };
        Step(duel);
    }

    /// <summary>A battle in which only this attack can be won, and the last one can come again.</summary>
    private Duel With(Attack attack, Level level = Level.Hard, int seed = 1) => New(level, seed, Boss with { Attacks = new[] { attack } });

    /// <summary>One side has just used this attack.</summary>
    private Duel After(Attack attack, bool byPlayer, Level level = Level.Hard, int seed = 1)
    {
        var duel = With(attack, level, seed);
        if (byPlayer) WinPhrase(duel, fires: true);
        else
        {
            BossWinsPhrase(duel);
            while (duel.Rival.Held.Count > 0) Step(duel);
        }

        return duel;
    }

    [Theory]
    [InlineData(Level.Easy)]
    [InlineData(Level.Medium)]
    [InlineData(Level.Hard)]
    [InlineData(Level.Expert)]
    public void Both_start_in_the_middle_and_hits_help_while_misses_and_stray_strums_do_not(Level level)
    {
        var duel = New(level);
        Assert.Equal((0.5, 0.5), (duel.Player.Health, duel.Rival.Health));

        _player = new Tally(5, 0, 0, 0);
        _rival = new Tally(5, 2, 0, 0);
        Step(duel);
        Assert.Equal(0.5 + 5 * GainOn(level), duel.Player.Health, 6);
        Assert.Equal(0.5 + 5 * 0.01 - 2 * 0.04, duel.Rival.Health, 6);

        _player = _player with { Missed = 1, Stray = 1 };
        Step(duel);
        Assert.Equal(0.5 + 5 * GainOn(level) - 2 * LossOn(level), duel.Player.Health, 6);

        _player = _player with { Hit = 500 };
        Step(duel);
        Assert.Equal(1, duel.Player.Health);
    }

    [Fact]
    public void For_the_player_everything_counts_more_in_the_red_and_less_in_the_green()
    {
        var duel = New();
        _player = _player with { Hit = 40 };
        Step(duel);
        var green = duel.Player.Health;
        _player = _player with { Missed = 1 };
        Step(duel);
        Assert.Equal(green - 0.85 * LossOn(Level.Hard), duel.Player.Health, 6);

        _player = _player with { Missed = 45 };
        Step(duel);
        var red = duel.Player.Health;
        Assert.InRange(red, 0.05, 1 / 3.0);
        _player = _player with { Hit = 41 };
        Step(duel);
        Assert.Equal(red + 1.35 * GainOn(Level.Hard), duel.Player.Health, 6);
    }

    [Theory]
    [InlineData(Level.Easy, 200)]
    [InlineData(Level.Medium, 100)]
    [InlineData(Level.Hard, 0)]
    [InlineData(Level.Expert, 0)]
    public void At_the_start_of_the_song_nobody_can_lose_on_the_lower_difficulties(Level level, double until)
    {
        var duel = New(level);
        if (until > 0)
        {
            _time = until - 1;
            _player = _rival = new Tally(0, 500, 0, 0);
            Step(duel);
            Assert.Equal(DuelResult.None, duel.Result);
            Assert.InRange(duel.Player.Health, 0.2, 0.25);
            Assert.InRange(duel.Rival.Health, 0.2, 0.25);
        }

        _time = until;
        _player = new Tally(0, 1000, 0, 0);
        Step(duel);
        Assert.NotNull(duel.Stand);
        GiveUp(duel);
        Assert.Equal(DuelResult.Lost, duel.Result);
    }

    [Fact]
    public void A_fourth_attack_takes_the_place_of_the_newest()
    {
        var duel = New();
        for (var i = 0; i < 3; i++) WinPhrase(duel);
        var held = duel.Player.Held.ToList();
        WinPhrase(duel);
        Assert.Equal(3, duel.Player.Held.Count);
        Assert.Equal(held.Take(2), duel.Player.Held.Take(2));
        Assert.NotEqual(held[2], duel.Player.Held[2]);
        Assert.Equal(_time, duel.Player.WonAt);
    }

    [Fact]
    public void The_same_attack_is_never_won_twice_in_a_row_and_never_death_drain()
    {
        var duel = New();
        for (var i = 0; i < 200; i++)
        {
            var (last, next) = (duel.Player.LastDealt, duel.Player.Held.Cast<Attack?>().LastOrDefault());
            WinPhrase(duel);
            Assert.NotEqual(last, duel.Player.Held[^1]);
            Assert.NotEqual(next, duel.Player.Held[^1]);
            Assert.NotEqual(Attack.DeathDrain, duel.Player.Held[^1]);
            if (i % 3 == 0) Step(duel, fires: true);
        }
    }

    [Theory]
    [InlineData(Level.Hard, true)]
    [InlineData(Level.Expert, false)]
    public void There_is_no_difficulty_above_expert(Level level, bool expected)
    {
        var duel = New(level);
        var won = new HashSet<Attack>();
        for (var i = 0; i < 200; i++)
        {
            WinPhrase(duel);
            won.Add(duel.Player.Held[^1]);
        }

        Assert.Equal(expected, won.Contains(Attack.DifficultyUp));
        Assert.Equal(expected ? 6 : 5, won.Count);
    }

    [Fact]
    public void The_newest_attack_goes_first()
    {
        var duel = New();
        for (var i = 0; i < 3; i++) WinPhrase(duel);
        var held = duel.Player.Held.ToList();

        Step(duel, fires: true);
        Assert.Equal(held.Take(2), duel.Player.Held);
        Assert.Equal(held[2], duel.Rival.Strikes.Single().Attack);
        Assert.Equal(new Shot(held[2], true, _time), duel.LastShot);
        Assert.Equal(_time + Duel.BoltSeconds, duel.Rival.HitAt, 6);
        Assert.Null(duel.Call); // the player has done what it said
    }

    [Fact]
    public void The_player_is_told_what_to_do()
    {
        var duel = New();
        Assert.Equal(new Call("Knock out Rival!", true, _time, CallSound.None), duel.Call! with { Detail = null });
        Assert.Contains("Tilt", duel.Call.Detail);
        WinPhrase(duel);
        Assert.Equal(new Call($"Tilt for {Duel.NameOf(duel.Player.Held[0]).ToLowerInvariant()}!", true, _time), duel.Call);
    }

    [Theory]
    [InlineData(Attack.AmpOverload, 7.5, Duel.BoltSeconds)]
    [InlineData(Attack.LeftyFlip, 5, Duel.BoltSeconds)]
    [InlineData(Attack.DoubleNotes, 5, 0.6)]
    [InlineData(Attack.DifficultyUp, 6.4, 0.6)] // five of them with other notes
    public void These_are_over_after_a_while(Attack attack, double seconds, double start)
    {
        var duel = After(attack, byPlayer: true);
        var strike = duel.Rival.Strikes.Single();
        Assert.Equal((Math.Round(start, 6), seconds, 0), (Math.Round(strike.Start - _time, 6), Math.Round(strike.End - strike.Start, 6), strike.Left));
        Assert.False(duel.Rival.Suffers(attack, strike.Start - 0.01));
        Wait(duel, strike.End - _time - 0.1);
        Assert.True(duel.Rival.Suffers(attack, _time));
        Wait(duel, 0.2);
        Assert.Empty(duel.Rival.Strikes);
    }

    [Theory]
    [InlineData(Attack.DoubleNotes, 0.6)] // the boss does not have to see them first
    [InlineData(Attack.DifficultyUp, Lead)]
    public void The_notes_change_once_for_each_time(Attack attack, double after)
    {
        var duel = After(attack, byPlayer: true);
        var strike = duel.Rival.Strikes.Single();
        Assert.Equal(_time + after, strike.NotesFrom, 6);
        Assert.Equal(new NoteChange(attack, strike.NotesFrom, strike.End), duel.Rival.NoteChanges.Dequeue());

        // Again while the first is still on: it goes on from there, and no note is changed twice.
        Wait(duel, 0.3);
        Use(duel, attack, byPlayer: true);
        var longer = duel.Rival.Strikes.Single();
        Assert.Equal(strike.End + 5, longer.End, 6);
        Assert.Equal(new NoteChange(attack, strike.End, longer.End), duel.Rival.NoteChanges.Single());
    }

    [Theory]
    [InlineData(Attack.DoubleNotes)]
    [InlineData(Attack.DifficultyUp)]
    public void The_player_never_gets_other_notes_that_can_be_seen_already(Attack attack)
    {
        var duel = After(attack, byPlayer: false);
        var strike = duel.Player.Strikes.Single();
        Assert.Equal((strike.Start, 5), (strike.NotesFrom, Math.Round(strike.End - strike.Start, 6)));
        Assert.InRange(strike.Start - _time, Lead - Frame, Lead);
        Assert.Equal(new NoteChange(attack, strike.Start, strike.End), duel.Player.NoteChanges.Single());
    }

    [Theory]
    [InlineData(Level.Easy, 3, 2)]
    [InlineData(Level.Medium, 4, 2)]
    [InlineData(Level.Hard, 5, 3)]
    [InlineData(Level.Expert, 6, 3)]
    public void A_broken_string_and_the_whammy_bar_wait_until_they_are_repaired(Level level, int taps, int pushes)
    {
        var duel = After(Attack.BrokenString, byPlayer: false, level);
        var strike = duel.Player.Strikes.Single();
        Assert.Equal(taps, strike.Left);
        Assert.InRange(strike.Lane, 0, Duel.FretsOn(level) - 1);
        Wait(duel, 60);
        Assert.True(duel.Player.Suffers(Attack.BrokenString, _time));
        Step(duel, taps: (strike.Lane + 1) % 5); // another fret
        for (var i = 1; i < taps; i++) Step(duel, taps: strike.Lane);
        Assert.Equal(1, duel.Player.Strikes.Single().Left);
        Step(duel, taps: strike.Lane);
        Assert.Empty(duel.Player.Strikes);

        duel = After(Attack.WhammyBar, byPlayer: false, level);
        Assert.Equal(pushes, duel.Player.Strikes.Single().Left);
        Wait(duel, 60);
        for (var i = 0; i < pushes; i++)
        {
            Assert.True(duel.Player.Suffers(Attack.WhammyBar, _time));
            Step(duel, pushes: 1);
        }

        Assert.Empty(duel.Player.Strikes);
    }

    [Theory]
    [InlineData(Level.Easy, 6, 3)]
    [InlineData(Level.Medium, 8, 4)]
    [InlineData(Level.Hard, 10, 5)]
    [InlineData(Level.Expert, 12, 6)]
    public void The_boss_needs_more_to_repair_than_the_player(Level level, int taps, int pushes)
    {
        Assert.Equal(taps, After(Attack.BrokenString, byPlayer: true, level).Rival.Strikes.Single().Left);
        Assert.Equal(pushes, After(Attack.WhammyBar, byPlayer: true, level).Rival.Strikes.Single().Left);
    }

    [Fact]
    public void Another_broken_string_is_another_fret_until_there_are_none_left()
    {
        var duel = With(Attack.BrokenString, Level.Easy);
        for (var i = 1; i <= 3; i++)
        {
            Use(duel, Attack.BrokenString, byPlayer: false);
            Assert.Equal(i, duel.Player.Strikes.Select(strike => strike.Lane).Distinct().Count());
        }

        Use(duel, Attack.BrokenString, byPlayer: false);
        Assert.Equal(new[] { 3, 3, 6 }, duel.Player.Strikes.Select(strike => strike.Left).OrderBy(left => left));
    }

    /// <summary>Sends an attack off at once.</summary>
    private void Use(Duel duel, Attack attack, bool byPlayer)
    {
        var side = byPlayer ? duel.Player : duel.Rival;
        side.Take(attack, _time);
        if (!byPlayer) side.Take(attack, _time); // the boss does not wait with two
        Step(duel, fires: byPlayer);
        while (side.Next() is not null) { }
    }

    [Fact]
    public void The_boss_waits_a_moment_with_one_attack_and_not_at_all_with_two()
    {
        var duel = New();
        BossWinsPhrase(duel);
        var wonAt = _time;
        while (duel.LastShot is null) Step(duel);
        Assert.InRange(_time - wonAt, 1.6, 1.75);
        Assert.False(duel.LastShot.ByPlayer);

        duel = New();
        BossWinsPhrase(duel);
        BossWinsPhrase(duel);
        Assert.Equal(_time, duel.LastShot!.At);
        Assert.Single(duel.Rival.Held);
    }

    [Fact]
    public void Half_a_minute_before_the_end_there_is_one_warning()
    {
        var duel = New();
        _time = 969.86;
        Step(duel);
        Assert.Equal("Knock out Rival!", duel.Call!.Text);
        Step(duel);
        Step(duel);
        var warning = duel.Call;
        Assert.Equal(new Call("30 seconds left!", false, _time, CallSound.LastCall), warning! with { At = _time, Detail = null });
        Step(duel);
        Assert.Same(warning, duel.Call);
    }

    [Fact]
    public void An_attack_does_not_take_the_last_warning_away()
    {
        var duel = New();
        WinPhrase(duel);
        _time = 970;
        Step(duel);
        var warning = duel.Call;
        Step(duel, fires: true);
        Assert.Equal(_time, duel.LastShot!.At);
        Assert.Same(warning, duel.Call);
    }

    [Fact]
    public void The_boss_never_misses_without_an_attack() => Assert.Equal(0, MissesIn1000(New(), 1));

    [Theory]
    [InlineData(Attack.AmpOverload, 480)]
    [InlineData(Attack.DoubleNotes, 480)]
    [InlineData(Attack.DifficultyUp, 480)]
    [InlineData(Attack.LeftyFlip, 480)]
    [InlineData(Attack.WhammyBar, 1000)]
    public void Under_an_attack_the_boss_misses(Attack attack, int expected)
    {
        var duel = After(attack, byPlayer: true);
        Assert.Equal(0, MissesIn1000(duel, 1)); // it has not hit yet
        _time = duel.Rival.Strikes.Single().Start;
        Assert.InRange(MissesIn1000(duel, 1), expected - 50, expected + 50);
    }

    [Fact]
    public void With_a_broken_string_the_boss_misses_all_notes_on_that_fret_and_some_others()
    {
        var duel = After(Attack.BrokenString, byPlayer: true);
        var lane = duel.Rival.Strikes[0].Lane;
        Wait(duel, 0.2);
        Assert.Equal(1000, MissesIn1000(duel, 1 << lane));
        Assert.InRange(MissesIn1000(duel, 1 << (lane + 1) % 5), 190, 290);

        while (duel.Rival.Strikes[0].Left >= 3) Step(duel);
        Assert.Equal(1000, MissesIn1000(duel, 1 << lane));
        Assert.Equal(0, MissesIn1000(duel, 1 << (lane + 1) % 5)); // nearly repaired
    }

    [Fact]
    public void The_boss_misses_a_chord_if_any_of_its_frets_goes_wrong()
    {
        var duel = After(Attack.AmpOverload, byPlayer: true);
        Wait(duel, 0.2);
        Assert.InRange(MissesIn1000(duel, 0b11), 730 - 50, 730 + 50);
        Assert.InRange(MissesIn1000(duel, 0), 430, 530); // an open note
    }

    [Theory]
    [InlineData(Attack.BrokenString, 4.5)] // ten taps, the first one at once
    [InlineData(Attack.WhammyBar, 2)] // five pushes
    public void The_boss_repairs_at_a_steady_pace(Attack attack, double seconds)
    {
        var duel = After(attack, byPlayer: true);
        var start = duel.Rival.Strikes.Single().Start;
        while (duel.Rival.Strikes.Count > 0) Step(duel);
        Assert.InRange(_time - start, seconds - 0.1, seconds + 0.6);
    }

    /// <summary>The player falls, and does not get up again.</summary>
    private void GiveUp(Duel duel)
    {
        Wait(duel, LastStand.BreathSeconds);
        _player = _player with { Missed = _player.Missed + LastStand.MostSlips };
        Step(duel);
    }

    private Duel Down(Level level = Level.Hard, Rival? boss = null)
    {
        var duel = New(level, boss: boss);
        _player = _player with { Missed = 100 };
        _time = Math.Max(_time, 300); // on the lower difficulties nobody can fall before that
        Step(duel);
        return duel;
    }

    private void Play(Duel duel, int hits = 0, int slips = 0)
    {
        _player = _player with { Hit = _player.Hit + hits, Missed = _player.Missed + slips };
        Step(duel);
    }

    [Theory]
    [InlineData(Level.Easy, 5)]
    [InlineData(Level.Medium, 6)]
    [InlineData(Level.Hard, 8)]
    [InlineData(Level.Expert, 10)]
    public void An_empty_rock_meter_is_a_last_stand_and_a_few_hits_bring_the_player_back(Level level, int needed)
    {
        var duel = Down(level);
        Assert.Equal((DuelResult.None, 0.0, needed), (duel.Result, duel.Player.Health, duel.Stand!.Needed));
        Assert.Equal(("Last stand!", $"Hit {needed} notes to get back up!"), (duel.Call!.Text, duel.Call.Detail));

        Wait(duel, 20); // a part without notes takes nothing away
        Play(duel, hits: needed - 1, slips: LastStand.MostSlips - 1);
        Assert.Equal((DuelResult.None, 0.0, needed - 1), (duel.Result, duel.Player.Health, duel.Stand!.Done));
        Play(duel, hits: 1);
        Assert.Null(duel.Stand);
        Assert.Equal((DuelResult.None, "You're back!", true), (duel.Result, duel.Call!.Text, duel.Call.IsGood));
        Assert.InRange(duel.Player.Health, 1 / 3.0, 0.4);
    }

    [Fact]
    public void Mistakes_right_after_the_fall_do_not_count()
    {
        var duel = Down();
        Play(duel, slips: 50);
        Assert.Equal(DuelResult.None, duel.Result);
        GiveUp(duel);
        Assert.Equal(DuelResult.Lost, duel.Result);
        Assert.Null(duel.Stand);
    }

    [Fact]
    public void Another_last_stand_has_to_be_earned()
    {
        var duel = Down();
        Play(duel, hits: 8);
        Play(duel, slips: 100);
        Assert.Equal(DuelResult.Lost, duel.Result);

        duel = Down();
        Play(duel, hits: 8);
        while (duel.Player.Health < LastStand.EarnedAt) Play(duel, hits: 1);
        Play(duel, slips: 100);
        Assert.Equal(DuelResult.None, duel.Result);
        Assert.NotNull(duel.Stand);
    }

    [Fact]
    public void In_a_last_stand_the_attacks_on_the_player_are_gone_and_the_boss_waits()
    {
        var duel = New(boss: Boss with { Attacks = new[] { Attack.WhammyBar, Attack.BrokenString } }); // both stay until they are repaired
        BossWinsPhrase(duel);
        Wait(duel, 3);
        Assert.NotEmpty(duel.Player.Strikes);
        Play(duel, slips: 100);
        Assert.Empty(duel.Player.Strikes);

        BossWinsPhrase(duel);
        BossWinsPhrase(duel);
        Wait(duel, 10);
        Assert.Equal(2, duel.Rival.Held.Count);
        Assert.Empty(duel.Player.Strikes);

        Play(duel, hits: 8);
        Wait(duel, LastStand.CalmSeconds - 0.2);
        Assert.Empty(duel.Player.Strikes);
        Wait(duel, 0.5);
        Assert.NotEmpty(duel.Player.Strikes);
    }

    [Fact]
    public void The_player_can_win_from_a_last_stand()
    {
        var duel = Down();
        _rival = new Tally(0, 100, 0, 0);
        Step(duel);
        Assert.Equal(DuelResult.Won, duel.Result);
        Assert.Null(duel.Stand);
    }

    [Fact]
    public void Death_drain_ends_a_last_stand()
    {
        var duel = Down();
        _time = 1000;
        Step(duel);
        Step(duel);
        Assert.Equal(DuelResult.Lost, duel.Result);
    }

    [Fact]
    public void A_pause_in_a_last_stand_counts_nothing_twice()
    {
        var duel = Down();
        Wait(duel, 2);
        Play(duel, hits: 3, slips: 4);
        var (done, left) = (duel.Stand!.Done, duel.Stand.Left);
        _time -= 2.5;
        Wait(duel, 2.6);
        Assert.Equal((done, left), (duel.Stand!.Done, duel.Stand.Left));
    }

    private int MissesIn1000(Duel duel, int lanes) => Enumerable.Range(0, 1000).Count(_ => duel.BossMisses(_time, lanes));

    [Fact]
    public void Whoever_has_nothing_left_has_lost()
    {
        var duel = New();
        _rival = new Tally(0, 13, 0, 0);
        Step(duel);
        Assert.Equal((DuelResult.Won, 0.0, "You rock!"), (duel.Result, duel.Rival.Health, duel.Call!.Text));

        duel = New();
        _player = new Tally(0, 50, 0, 0);
        Step(duel);
        GiveUp(duel);
        Assert.Equal((DuelResult.Lost, 0.0, "Rival rocks!"), (duel.Result, duel.Player.Health, duel.Call!.Text));

        _rival = new Tally(0, 100, 0, 0); // too late
        Step(duel);
        Assert.Equal(DuelResult.Lost, duel.Result);
    }

    [Fact]
    public void If_nobody_has_won_by_then_the_boss_does()
    {
        var duel = New();
        _player = new Tally(100, 0, 0, 1);
        Step(duel);
        Assert.Equal(1, duel.Player.Health);
        _time = 1000 - 2 * Frame;
        Step(duel);
        Step(duel);
        Step(duel);
        Assert.Equal(DuelResult.None, duel.Result);
        Assert.True(duel.Player.Suffers(Attack.DeathDrain, _time));
        Assert.Equal(("Death drain!", CallSound.DeathDrain), (duel.Call!.Text, duel.Call.Sound));
        Assert.True(duel.IsDraining);

        var startedAt = _time;
        while (duel.Result == DuelResult.None) Step(duel, fires: true);
        Assert.InRange(_time - startedAt, 6.5, 8);
        Assert.Equal(DuelResult.Lost, duel.Result);
        Assert.Single(duel.Player.Held); // it was too late to use it
    }

    [Theory]
    [InlineData(Level.Hard)]
    [InlineData(Level.Expert)]
    public void A_boss_who_keeps_the_notes_wins_other_attacks_and_the_player_still_all(Level level)
    {
        foreach (var rival in new[] { Gh3Story.Protello, Gh3Story.Chopula, Gh3Story.Fyre })
        {
            var (his, mine) = (new HashSet<Attack>(), new HashSet<Attack>());
            for (var seed = 0; seed < 30; seed++)
            {
                var duel = New(level, seed, rival with { KeepsNotes = true, DrainAt = 1000 });
                for (var i = 0; i < 12; i++)
                {
                    BossWinsPhrase(duel); // now and then before the last one is sent
                    his.UnionWith(duel.Rival.Held);
                    WinPhrase(duel);
                    mine.UnionWith(duel.Player.Held);
                    Wait(duel, i % 3);
                }
            }

            Assert.DoesNotContain(his, Duel.ChangesNotes);
            Assert.Equal(rival.Attacks.Where(attack => !Duel.ChangesNotes(attack)).OrderBy(attack => attack), his.OrderBy(attack => attack));
            Assert.Equal(rival.Attacks.Where(attack => attack != Attack.DifficultyUp || level != Level.Expert).OrderBy(attack => attack), mine.OrderBy(attack => attack));
        }
    }

    [Fact]
    public void After_a_pause_nothing_counts_twice()
    {
        var duel = New();
        _player = new Tally(10, 0, 0, 1);
        Step(duel);
        var (health, back) = (duel.Player.Health, _time);
        _time -= 2.5;
        _player = new Tally(2, 0, 0, 0);
        Step(duel);
        _player = new Tally(10, 0, 0, 1);
        while (_time < back) Step(duel);
        Assert.Equal(health, duel.Player.Health);
        Assert.Single(duel.Player.Held);
    }

    [Fact]
    public void A_song_that_starts_again_is_followed_from_there()
    {
        var duel = New();
        _player = new Tally(10, 0, 0, 1);
        Wait(duel, 5);
        _time -= 4; // more than after a pause
        _player = default;
        Step(duel);
        _player = new Tally(0, 1, 0, 0);
        var before = duel.Player.Health;
        Step(duel);
        Assert.True(duel.Player.Health < before);
    }

    [Fact]
    public void Taps_and_pushes_right_after_a_pause_are_not_lost()
    {
        var duel = After(Attack.WhammyBar, byPlayer: false);
        Wait(duel, 3);
        var left = duel.Player.Strikes.Single().Left;
        _time -= 2.5;
        Step(duel, pushes: 1);
        Step(duel, pushes: 1);
        Assert.Equal(left, duel.Player.Strikes.Single().Left);
        Wait(duel, 2.6);
        Assert.Equal(left - 2, duel.Player.Strikes.Single().Left);
    }

    [Fact]
    public void If_both_fall_at_the_same_moment_the_boss_wins()
    {
        var duel = New();
        (_player, _rival) = (new Tally(0, 100, 0, 0), new Tally(0, 100, 0, 0));
        Step(duel);
        Assert.Equal(DuelResult.Lost, duel.Result);
    }

    [Fact]
    public void Death_drain_is_slower_in_the_green_and_faster_in_the_red()
    {
        var duel = New();
        _player = new Tally(100, 0, 0, 0);
        _time = 1000 - 2 * Frame;
        while (!duel.IsDraining) Step(duel);
        double Lost() { var before = duel.Player.Health; Step(duel); return before - duel.Player.Health; }
        var inGreen = Lost();
        while (duel.Player.Health > 0.6) Step(duel);
        var inYellow = Lost();
        while (duel.Player.Health > 0.3) Step(duel);
        Assert.Equal((0.85, 1.35), (Math.Round(inGreen / inYellow, 3), Math.Round(Lost() / inYellow, 3)));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void A_battle_that_the_song_does_not_wait_for_is_lost_unless_it_was_won(bool isWon)
    {
        var duel = New();
        if (isWon)
        {
            _rival = new Tally(0, 100, 0, 0);
            Step(duel);
        }

        duel.RunOut();
        Assert.Equal(isWon ? DuelResult.Won : DuelResult.Lost, duel.Result);
    }

    [Fact]
    public void The_boss_does_not_tap_faster_when_another_string_breaks()
    {
        var duel = New(boss: Boss with { Attacks = new[] { Attack.BrokenString, Attack.LeftyFlip } });
        int Broken() => duel.Rival.Strikes.Count(strike => strike.Attack == Attack.BrokenString);
        int Left() => duel.Rival.Strikes.Sum(strike => strike.Left);
        void WaitForTap() { for (var before = Left(); Left() == before;) Step(duel); }

        while (Broken() < 1) WinPhrase(duel, fires: true);
        do WinPhrase(duel); while (duel.Player.Held[^1] != Attack.BrokenString);
        Wait(duel, 0.3);
        WaitForTap();
        var tappedAt = _time;
        Step(duel, fires: true);
        Assert.Equal(2, Broken());
        Assert.InRange(_time - tappedAt + Duel.BoltSeconds, 0, 0.49); // the new string breaks before the next tap
        WaitForTap();
        Assert.InRange(_time - tappedAt, 0.499, 0.6);
    }

    [Fact]
    public void The_same_attack_again_hits_again()
    {
        var rival = new Duellist();
        rival.Hit(new Strike(Attack.AmpOverload, 10, 10.1, 17.6));
        rival.Hit(new Strike(Attack.AmpOverload, 12, 12.1, 19.6));
        var both = rival.Strikes.Single();
        Assert.Equal((10, 10.1, 25.1), (both.Sent, both.Start, Math.Round(both.End, 6)));
        Assert.Equal(12 + Duel.BoltSeconds, both.HitAt, 6);
        Assert.Equal(both.HitAt, rival.HitAt);
    }

    [Fact]
    public void A_prize_is_never_the_same_as_the_one_it_will_wait_next_to()
    {
        for (var seed = 0; seed < 40; seed++)
        {
            var duel = New(seed: seed);
            for (var i = 0; i < 8; i++)
            {
                WinPhrase(duel);
                var held = duel.Player.Held;
                Assert.All(Enumerable.Range(1, held.Count - 1), place => Assert.NotEqual(held[place - 1], held[place]));
            }
        }
    }

    [Fact]
    public void An_attack_asked_for_right_after_a_pause_is_not_lost()
    {
        var duel = New();
        WinPhrase(duel);
        Wait(duel, 5);
        _time -= 2.5;
        Step(duel, fires: true);
        Assert.Single(duel.Player.Held);
        Wait(duel, 2.6);
        Assert.Empty(duel.Player.Held);
        Assert.Single(duel.Rival.Strikes);
    }

    [Theory]
    [InlineData(0.8, true)]
    [InlineData(1.2, false)]
    public void Asked_for_a_moment_too_early_it_is_sent_as_soon_as_it_is_there(double early, bool isSent)
    {
        var duel = New();
        Step(duel, fires: true);
        Wait(duel, early - Frame);
        WinPhrase(duel);
        Assert.Equal(isSent ? 1 : 0, duel.Rival.Strikes.Count);
        Wait(duel, 2);
        Assert.Equal(isSent ? 0 : 1, duel.Player.Held.Count);
    }

    [Fact]
    public void One_wish_sends_one_attack()
    {
        var duel = New();
        WinPhrase(duel);
        WinPhrase(duel);
        Step(duel, fires: true);
        Step(duel, fires: true); // the guitar went up and the button down
        Wait(duel, 2);
        Assert.Single(duel.Player.Held);
        Step(duel, fires: true);
        Assert.Empty(duel.Player.Held);
    }

    [Fact]
    public void What_runs_out_after_the_end_is_gone_too()
    {
        var duel = After(Attack.LeftyFlip, byPlayer: false);
        while (duel.Player.Strikes.Single().End - _time > 0.5) Step(duel);
        _rival = _rival with { Missed = 100 };
        Step(duel);
        Assert.Equal(DuelResult.Won, duel.Result);
        Assert.Single(duel.Player.Strikes);
        Wait(duel, 0.8);
        Assert.Empty(duel.Player.Strikes);
    }

    [Theory]
    [InlineData(1, 0, 4)] // both start halfway, and one hit makes it more than that
    [InlineData(1, 5, 3)]
    [InlineData(80, 0, 5)]
    public void The_stars_are_for_the_rock_meter(int hit, int missed, int stars)
    {
        var duel = New();
        _player = new Tally(hit, missed, 0, 0);
        _rival = new Tally(0, 20, 0, 0);
        Step(duel);
        Assert.Equal((DuelResult.Won, stars), (duel.Result, duel.Stars));
    }

    [Theory]
    [InlineData("G R Y B O", 5, "GR RY YB BO YO")]
    [InlineData("G R Y B O", 4, "GR RY YB YB O")]
    [InlineData("G R Y B O", 3, "GR RY RY B O")]
    [InlineData("GR GY RY GB RB YB RO YO BO GO", 5, "GRY GYB RYB GRB RBO YBO RBO RYO YBO GO")]
    [InlineData("GR GY RY GB RB YB", 4, "GRY GYB RYB GRB RYB RYB")]
    [InlineData("GR GY RY", 3, "GRY GRY GRY")]
    [InlineData("GRY RBO GRYBO", 5, "GRY RBO GRYBO")]
    public void Double_notes_adds_the_fret_of_the_original(string notes, int frets, string expected)
    {
        Assert.Equal(expected, string.Join(' ', notes.Split(' ').Select(note => Name(Duel.Double(note.Sum(fret => 1 << "GRYBO".IndexOf(fret)), frets)))));
        Assert.Equal(0, Duel.Double(0, frets)); // an open note

        static string Name(int lanes) => string.Concat("GRYBO".Where((_, lane) => (lanes & 1 << lane) != 0));
    }

    [Fact]
    public void An_overloaded_amp_hides_each_note_by_itself_and_never_for_long()
    {
        var flicker = new Flicker(Level.Hard, 3);
        var seen = Enumerable.Range(0, 1000).Select(i => (A: flicker.Hides(1, i * 0.01), B: flicker.Hides(2, i * 0.01))).ToList();
        Assert.InRange(seen.Count(each => each.A), 350, 650);
        Assert.InRange(seen.Count(each => each.A != each.B), 200, 800);

        var (runs, last, length) = (new List<int>(), seen[0].A, 0);
        foreach (var (isHidden, _) in seen)
        {
            if (isHidden != last) (last, length, _) = (isHidden, 0, Add(length));
            length++;
        }

        Assert.All(runs.Skip(1), run => Assert.InRange(run, 14, 26));

        int Add(int run)
        {
            runs.Add(run);
            return run;
        }
    }

    [Fact]
    public void The_guitar_hero_bosses_have_the_attacks_of_the_original()
    {
        var bosses = Gh3Story.Tiers.Select(tier => tier.Rival).OfType<Rival>().ToList();
        Assert.Equal(new[] { "Jon Protello", "Count Chopula", "Hal Fyre" }, bosses.Select(boss => boss.Name));
        Assert.Equal(new[] { 4, 5, 6 }, bosses.Select(boss => boss.Attacks.Distinct().Count()));
        Assert.Equal(new[] { true, true, false }, bosses.Select(boss => boss.CanBeSkipped));
        Assert.All(bosses, boss => Assert.DoesNotContain(Attack.DeathDrain, boss.Attacks));
        Assert.Equal(new[] { 195.2, 226.5, 321.5 }, bosses.Select(boss => boss.DrainAt));
        Assert.Equal(new double?[] { null, null, 333 }, bosses.Select(boss => boss.LastPartAt));
        Assert.Equal(new[] { 0.0055, 0.00275, 0.0035 }, bosses.Select(boss => boss.Gain[Level.Hard])); // Count Chopula has half of the original's
        Assert.Equal(new[] { 0.0275, 0.025, 0.0225 }, bosses.Select(boss => boss.Loss[Level.Hard]));
    }

    /// <summary>With as many notes and phrases as the real battles have on Hard.</summary>
    [Theory]
    [InlineData(0, 620, 15, 5)]
    [InlineData(1, 654, 17, 11)]
    [InlineData(2, 2018, 19, 14)]
    public void A_good_player_usually_wins_and_a_poor_one_does_not(int boss, int notes, int phrases, int bossPhrases)
    {
        var rival = Gh3Story.Tiers.Select(tier => tier.Rival).OfType<Rival>().ElementAt(boss);
        Assert.InRange(Wins(0.03, phrases), 35, 50);
        Assert.InRange(Wins(0.5, phrases / 4), 0, 10);

        int Wins(double slips, int prizes) => Enumerable.Range(0, 50).Count(seed =>
        {
            var duel = New(Level.Hard, seed, rival);
            var dice = new Random(seed + 1000);
            for (var frame = 0; duel.Result == DuelResult.None; frame++)
            {
                var isPlayersTurn = (int)(_time / 6) % 2 == 0; // they take turns
                if (dice.NextDouble() < 2 * notes / rival.DrainAt * Frame)
                {
                    if (isPlayersTurn) _player = dice.NextDouble() < slips || duel.Player.Suffers(Attack.WhammyBar, _time) ? _player with { Missed = _player.Missed + 1 } : _player with { Hit = _player.Hit + 1 };
                    else _rival = duel.BossMisses(_time, 1 << dice.Next(5)) ? _rival with { Missed = _rival.Missed + 1 } : _rival with { Hit = _rival.Hit + 1 };
                }

                _player = _player with { Phrases = (int)(_time / rival.DrainAt * prizes) };
                _rival = _rival with { Phrases = (int)(_time / rival.DrainAt * bossPhrases) };
                var bossIsNext = _time % 12 is > 5 and < 6;
                var broken = duel.Player.Strikes.Where(strike => strike.Attack == Attack.BrokenString).Select(strike => strike.Lane).Take(1).ToArray();
                Step(duel, fires: bossIsNext, pushes: frame % 8 == 0 ? 1 : 0, taps: frame % 4 == 0 ? broken : Array.Empty<int>());
            }

            return duel.Result == DuelResult.Won;
        });
    }
}
