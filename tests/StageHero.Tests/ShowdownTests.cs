using StageHero.Careers;
using StageHero.Play;
using StageHero.Songs;
using Xunit;

namespace StageHero.Tests;

public sealed class ShowdownTests
{
    private const double Frame = 0.05;
    private const double End = 200;
    private const int Notes = 500;
    private const double Step = 5.0 / Notes; // what one mistake moves on Hard

    private double _time;
    private Tally _player;
    private Tally _rival;

    private Showdown New(Contender? boss = null, Level level = Level.Hard, int seed = 1)
    {
        (_time, _player, _rival) = (0, default, default);
        var battle = new Showdown("Rival", boss ?? new Contender(0.1), level, Notes, End, seed);
        Next(battle);
        return battle;
    }

    private void Next(Showdown battle, bool power = false, BossTurn? turn = null, bool isOver = false, bool fires = false, int pushes = 0, params int[] taps)
    {
        _time += Frame;
        battle.Update(new ShowdownMoment(_time, _player, _rival, power, turn, taps, isOver, fires, pushes));
    }

    private void Load(Showdown battle, int phrases)
    {
        for (var i = 0; i < phrases; i++)
        {
            _player = _player with { Phrases = _player.Phrases + 1 };
            Next(battle);
        }
    }

    private void Wait(Showdown battle, double seconds, bool power = false)
    {
        for (var end = _time + seconds - Frame / 2; _time < end;) Next(battle, power);
    }

    private static BossTurn Trick(double perHit = 1, double perSlip = 1, double loss = 0, Cue? cue = null) =>
        new(null, cue is { } happens ? new Alert(happens, 0, 1) : null, new Sign("", ""), new Announcement("", ""), CrowdPerHit: perHit, CrowdPerSlip: perSlip, CrowdLoss: loss);

    [Fact]
    public void Every_mistake_moves_the_crowd_to_the_other_side_and_hits_do_not()
    {
        var battle = New();
        _player = _player with { Hit = 50 };
        _rival = _rival with { Hit = 50 };
        Next(battle);
        Assert.Equal(0.5, battle.Crowd);

        _rival = _rival with { Missed = 3 };
        Next(battle);
        Assert.Equal(0.5 + 3 * Step, battle.Crowd, 6);
        Assert.True(battle.LastMove.ToPlayer);

        _player = _player with { Missed = 1, Stray = 1 }; // a stray strum is half a mistake
        Next(battle);
        Assert.Equal(0.5 + 1.5 * Step, battle.Crowd, 6);
        Assert.False(battle.LastMove.ToPlayer);
        Assert.Equal((battle.Crowd, 1 - battle.Crowd), (battle.Player.Health, battle.Rival.Health));
    }

    [Theory]
    [InlineData(1, 0, DuelResult.Won)]
    [InlineData(0, 1, DuelResult.Lost)]
    [InlineData(1, 1, DuelResult.Lost)] // even is not better
    public void Whoever_has_the_crowd_at_the_last_note_wins(int theirs, int yours, DuelResult expected)
    {
        var battle = New();
        (_player, _rival) = (new Tally(0, yours, 0, 0), new Tally(0, theirs, 0, 0));
        Next(battle);
        Assert.Equal(DuelResult.None, battle.Result);
        Next(battle, isOver: true);
        _time += Finale.SettleSeconds;
        Next(battle, isOver: true);
        Assert.Equal(expected, battle.Result);
        Assert.Equal(expected == DuelResult.Won, battle.Call!.IsGood);
    }

    [Fact]
    public void A_last_note_that_is_held_is_played_to_its_end()
    {
        var battle = New();
        _rival = new Tally(0, 1, 0, 0);
        Next(battle, isOver: true); // hit a little early, and the game does not count it yet
        Next(battle);
        _time += 3;
        Next(battle);
        Assert.Equal(DuelResult.None, battle.Result);
        Next(battle, isOver: true);
        Assert.Equal(DuelResult.None, battle.Result);
        _time += Finale.SettleSeconds;
        Next(battle, isOver: true);
        Assert.Equal(DuelResult.Won, battle.Result);
    }

    [Fact]
    public void A_player_without_any_crowd_gets_a_last_stand_and_a_few_hits_bring_some_of_it_back()
    {
        var battle = New();
        _player = _player with { Missed = 50 };
        Next(battle);
        Assert.Equal((DuelResult.None, 0.0, "Last stand!"), (battle.Result, battle.Crowd, battle.Call!.Text));

        _rival = _rival with { Missed = 40 }; // it is the player who has to do it
        _player = _player with { Hit = battle.Stand!.Needed - 1 };
        Next(battle);
        Assert.Equal(0, battle.Crowd);
        _player = _player with { Hit = battle.Stand!.Needed };
        Next(battle);
        Assert.Null(battle.Stand);
        Assert.Equal((DuelResult.None, 0.25, "You're back!"), (battle.Result, battle.Crowd, battle.Call!.Text));

        _player = _player with { Missed = 100 }; // the next one has to be earned
        Next(battle);
        Assert.Equal(DuelResult.Lost, battle.Result);
    }

    [Fact]
    public void A_last_stand_that_the_song_does_not_wait_for_is_lost()
    {
        var battle = New();
        _player = _player with { Missed = 50 };
        Next(battle);
        Next(battle, isOver: true);
        Assert.Equal(DuelResult.Lost, battle.Result);
    }

    private void GiveUp(Showdown battle)
    {
        Wait(battle, LastStand.BreathSeconds + 0.1);
        _player = _player with { Missed = _player.Missed + LastStand.MostSlips };
        Next(battle);
    }

    [Fact]
    public void A_player_who_does_not_get_up_is_out_and_it_stays_that_way()
    {
        var battle = New();
        _player = _player with { Missed = 50 };
        Next(battle);
        GiveUp(battle);
        Assert.Equal((DuelResult.Lost, 0.0), (battle.Result, battle.Crowd));
        _rival = _rival with { Missed = 400 };
        Next(battle, isOver: true);
        Assert.Equal(DuelResult.Lost, battle.Result);
    }

    [Theory]
    [InlineData(Level.Easy, DuelResult.None)]
    [InlineData(Level.Medium, DuelResult.None)]
    [InlineData(Level.Hard, DuelResult.Lost)]
    public void On_the_lower_difficulties_nobody_is_out_at_the_start(Level level, DuelResult expected)
    {
        var battle = New(level: level);
        _player = _player with { Missed = 200 };
        Next(battle);
        Assert.Equal(expected == DuelResult.Lost, battle.Stand is not null);
        Wait(battle, 90);
        _player = _player with { Missed = 400 };
        Next(battle);
        GiveUp(battle);
        Assert.Equal(DuelResult.Lost, battle.Result);
    }

    [Fact]
    public void When_the_song_runs_out_the_crowd_decides()
    {
        var battle = New();
        _rival = _rival with { Missed = 1 };
        Next(battle);
        battle.RunOut();
        Assert.Equal(DuelResult.Won, battle.Result);

        battle = New();
        battle.RunOut();
        Assert.Equal(DuelResult.Lost, battle.Result);
    }

    [Fact]
    public void Stage_power_rattles_the_boss_for_as_long_as_it_lasts()
    {
        var battle = New();
        Assert.InRange(MissesIn1000(battle), 70, 130);

        Next(battle, power: true);
        Assert.True(battle.IsRattled);
        Assert.Equal(new Shot(Attack.AmpOverload, true, _time), battle.LastShot);
        Wait(battle, 1, power: true);
        Assert.True(battle.Rival.Suffers(Attack.AmpOverload, _time));
        Assert.InRange(MissesIn1000(battle), 300, 400);

        Next(battle);
        Assert.False(battle.IsRattled);
        Assert.Empty(battle.Rival.Strikes);
        Assert.InRange(MissesIn1000(battle), 70, 130);
    }

    [Theory]
    [InlineData(1, 1)]
    [InlineData(2, 2)]
    [InlineData(3, 3)]
    [InlineData(4, 3)]
    public void Phrases_load_attacks_and_each_press_sends_one_of_them(int phrases, int loaded)
    {
        var battle = New();
        Load(battle, phrases);
        var held = battle.Player.Held.ToList();
        Assert.Equal(loaded, held.Count);
        for (var i = 1; i < held.Count; i++) Assert.NotEqual(held[i - 1], held[i]);
        Assert.Equal(("Tilt or press Stage Power to send it!", true, CallSound.Loaded), (battle.Call!.Detail, battle.Call.Text.EndsWith("loaded!"), battle.Call.Sound));

        for (var sent = 1; sent <= loaded; sent++)
        {
            Next(battle, fires: true);
            Assert.Equal((sent, loaded - sent), (battle.Sent, battle.Player.Held.Count));
            Assert.Equal(new Shot(held[^sent], true, _time), battle.LastShot); // the newest first
            Wait(battle, 1, power: true); // which the game begins a moment later
            Assert.Equal(sent, battle.Sent);
            Assert.True(battle.Rival.Suffers(held[^sent], _time));
        }

        var last = battle.LastShot;
        Next(battle, power: true, fires: true);
        Assert.Equal((loaded, last), (battle.Sent, battle.LastShot)); // there is nothing left
    }

    [Fact]
    public void Tilting_and_pressing_the_button_together_sends_one()
    {
        var battle = New();
        Load(battle, 2);
        Next(battle, fires: true);
        Next(battle, fires: true);
        Assert.Equal((1, 1), (battle.Sent, battle.Player.Held.Count));
    }

    [Fact]
    public void An_attack_that_is_sent_right_after_a_pause_is_not_lost()
    {
        var battle = New();
        Wait(battle, 10);
        Load(battle, 1);
        _time -= 1;
        Next(battle, fires: true);
        Assert.Equal(0, battle.Sent);
        Wait(battle, 1.2);
        Assert.Equal(1, battle.Sent);
    }

    [Theory]
    [InlineData(1, 0)]
    [InlineData(2, 1)]
    [InlineData(3, 1)]
    public void Whoever_does_not_hear_the_bell_loses_half_of_the_attacks(int loaded, int left)
    {
        var battle = New();
        Load(battle, loaded);
        Next(battle, turn: Trick() with { PowerLoss = 0.5 });
        Assert.Equal((left, 0), (battle.Player.Held.Count, battle.Sent));
    }

    [Fact]
    public void Every_weapon_makes_the_boss_miss_more()
    {
        var seen = new HashSet<Attack>();
        for (var seed = 0; seed < 20; seed++)
        {
            var battle = New(seed: seed);
            _player = _player with { Phrases = 1 };
            Next(battle);
            Next(battle, fires: true);
            Wait(battle, 1);
            var strike = Assert.Single(battle.Rival.Strikes);
            seen.Add(strike.Attack);
            var lanes = 1 << strike.Lane;
            Assert.InRange(Enumerable.Range(0, 1000).Count(_ => battle.BossMisses(_time, lanes)), strike.Attack == Attack.LeftyFlip ? 700 : 1000, strike.Attack == Attack.LeftyFlip ? 900 : 1000);
            if (strike.Attack == Attack.BrokenString) Assert.InRange(Enumerable.Range(0, 1000).Count(_ => battle.BossMisses(_time, 1 << (strike.Lane + 1) % 5)), 240, 360);
        }

        Assert.Equal(3, seen.Count);
    }

    [Fact]
    public void Taking_the_lead_is_news_but_not_every_note()
    {
        var battle = New();
        Wait(battle, 5);
        _rival = _rival with { Missed = 2 };
        Next(battle);
        Assert.Null(battle.LastLead);
        _rival = _rival with { Missed = 4 };
        Next(battle);
        Assert.Equal((new LeadChange(true, _time), "You lead!"), (battle.LastLead, battle.Call!.Text));
        var first = battle.LastLead;

        _player = _player with { Missed = 9 };
        Wait(battle, 2);
        Assert.Same(first, battle.LastLead); // too soon
        Wait(battle, 7);
        Assert.False(battle.LastLead!.ToPlayer);
        Assert.Equal(("Rival leads!", false), (battle.Call.Text, battle.Call.IsGood));
    }

    [Fact]
    public void The_further_the_player_leads_the_harder_the_rest_of_the_crowd_is_to_win()
    {
        var battle = New();
        double Gain()
        {
            var before = battle.Crowd;
            _rival = _rival with { Missed = _rival.Missed + 1 };
            Next(battle);
            return battle.Crowd - before;
        }

        var (first, last) = (Gain(), 0.0);
        while (battle.Crowd < 0.59) Assert.Equal(first, Gain(), 6); // until the lead is clear
        while (battle.Crowd < 0.9) last = Gain();
        Assert.InRange(last, first * 0.2, first * 0.4);

        var crowd = battle.Crowd;
        _player = _player with { Missed = _player.Missed + 1 };
        Next(battle);
        Assert.Equal(crowd - first, battle.Crowd, 6);
    }

    [Fact]
    public void An_attack_wins_far_more_of_the_last_fans()
    {
        var battle = New();
        while (battle.Crowd < 0.8)
        {
            _rival = _rival with { Missed = _rival.Missed + 1 };
            Next(battle);
        }

        double Gain()
        {
            var before = battle.Crowd;
            _rival = _rival with { Missed = _rival.Missed + 1 };
            Next(battle);
            return battle.Crowd - before;
        }

        var usual = Gain();
        Load(battle, 1);
        Next(battle, fires: true);
        Wait(battle, Duel.BoltSeconds + 0.1);
        Assert.InRange(Gain(), usual * 1.3, Step);
    }

    [Fact]
    public void Whoever_has_nearly_everybody_hears_it_once()
    {
        var battle = New();
        Wait(battle, 5); // what the battle is about is read first
        while (battle.Crowd < 0.9)
        {
            Assert.DoesNotContain("all yours", battle.Call!.Text);
            _rival = _rival with { Missed = _rival.Missed + 1 };
            Next(battle);
        }

        Assert.Contains("all yours", battle.Call!.Text);
    }

    [Fact]
    public void A_boss_who_is_far_behind_fights_back_once()
    {
        var battle = New(new Contender(0.1, Attack.LeftyFlip, "Trick"));
        Wait(battle, 5);
        var before = Enumerable.Range(0, 4000).Count(_ => battle.BossMisses(_time, 1));
        for (var i = 0; i < 40 && battle.Crowd < 0.8; i++)
        {
            _rival = _rival with { Missed = _rival.Missed + 1 };
            Next(battle);
        }

        Wait(battle, 3);
        Assert.Contains("fighting back", battle.Call!.Text);
        Assert.False(battle.LastShot!.ByPlayer);
        Assert.InRange(Enumerable.Range(0, 4000).Count(_ => battle.BossMisses(_time, 1)), before * 0.5, before * 0.85);
        var call = battle.Call;
        Wait(battle, 12);
        Assert.Same(call, battle.Call);
        Assert.Equal(Attack.LeftyFlip, battle.LastShot.Attack); // and not only in words
    }

    [Fact]
    public void A_boss_gets_tired_after_each_loss_of_the_player()
    {
        int Misses(int losses) => MissesIn1000(new Showdown("Rival", new Contender(0.3), Level.Hard, Notes, End, 1, losses));
        Assert.True(Misses(0) < Misses(3) && Misses(3) < Misses(6));
        Assert.Equal(Misses(6), Misses(20));
    }

    [Fact]
    public void In_the_last_half_minute_mistakes_count_triple()
    {
        var battle = New();
        Wait(battle, End - 25);
        _rival = _rival with { Missed = 1 };
        Next(battle, turn: Trick(perHit: 2)); // and never more than that
        Assert.Equal(0.5 + 3 * Step, battle.Crowd, 6);
        _player = _player with { Missed = 1 };
        Next(battle);
        Assert.Equal(0.5, battle.Crowd, 6);
    }

    [Fact]
    public void Stage_power_that_is_over_at_once_leaves_nothing_behind()
    {
        var battle = New();
        Next(battle, power: true);
        Next(battle);
        Wait(battle, 1);
        Assert.Empty(battle.Rival.Strikes);
    }

    [Theory]
    [InlineData(Attack.LeftyFlip)]
    [InlineData(Attack.AmpOverload)]
    public void A_boss_attacks_again_and_again_and_it_can_be_seen_coming(Attack attack)
    {
        var battle = New(new Contender(0.1, attack, "Trick"));
        Wait(battle, 15);
        Assert.Null(battle.LastShot);

        while (battle.LastShot is null) Next(battle);
        Assert.Equal(new Shot(attack, false, _time), battle.LastShot);
        var first = _time;
        Assert.False(battle.Player.Suffers(attack, _time + Showdown.WarningSeconds - 0.01));
        Assert.True(battle.Player.Suffers(attack, _time + Showdown.WarningSeconds));
        Wait(battle, Showdown.WarningSeconds + Showdown.AttackSeconds + 0.1);
        Assert.Empty(battle.Player.Strikes);

        Wait(battle, 22);
        Assert.InRange(battle.LastShot!.At - first, 20, 30);
    }

    [Fact]
    public void A_boss_with_two_attacks_takes_turns()
    {
        var battle = New(new Contender(0.1, new BossAttack[] { new(Attack.AmpOverload, "One"), new(Attack.LeftyFlip, "Two") }));
        var seen = new List<Attack?>();
        for (var last = battle.LastShot; seen.Count < 3; Next(battle)) if (battle.LastShot != last) seen.Add((last = battle.LastShot)!.Attack);
        Assert.Equal(new Attack?[] { Attack.AmpOverload, Attack.LeftyFlip, Attack.AmpOverload }, seen);
    }

    [Theory]
    [InlineData(Cue.LightsOut, 0, true)]
    [InlineData(Cue.Bell, 0, true)]
    [InlineData(Cue.Silence, 0, true)]
    [InlineData(null, 0.5, true)]
    [InlineData(null, 0, false)]
    [InlineData(Cue.Overtime, 0, true, true)]
    public void A_boss_does_not_attack_while_their_trick_is_busy(Cue? cue, double darkness, bool leavesRoom, bool attacks = false)
    {
        var battle = New(new Contender(0.1, Attack.LeftyFlip, "Trick"));
        for (var i = 0; i < 40 / Frame; i++) Next(battle, turn: Trick(cue: cue) with { Darkness = darkness, LeavesRoom = leavesRoom });
        Assert.Equal(attacks, battle.Player.Strikes.Count > 0 || battle.LastShot?.Attack is not null);
    }

    [Fact]
    public void A_rattled_boss_does_not_attack_until_it_is_over()
    {
        var battle = New(new Contender(0.1, Attack.LeftyFlip, "Trick"));
        Wait(battle, 30, power: true);
        Assert.Empty(battle.Player.Strikes);
        Next(battle);
        Assert.Single(battle.Player.Strikes);
    }

    [Fact]
    public void A_boss_who_is_under_attack_does_not_send_one_also_without_stage_power()
    {
        var battle = New(new Contender(0.1, Attack.LeftyFlip, "Trick"));
        Load(battle, 1);
        Wait(battle, 17);
        Next(battle, fires: true);
        var sent = _time;
        for (; battle.Rival.Strikes.Count > 0; Next(battle)) Assert.Empty(battle.Player.Strikes);
        Assert.True(_time > sent + 4);
        Assert.Single(battle.Player.Strikes);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    [InlineData(4)]
    [InlineData(5)]
    [InlineData(6)]
    public void The_last_half_minute_begins_with_an_attack_however_long_ago_the_last_one_was(int seed)
    {
        var battle = New(new Contender(0.1, Attack.LeftyFlip, "Trick"), seed: seed);
        while (_time < End - 26 - Frame * 1.5) Next(battle);
        Assert.Equal("30 seconds left!", battle.Call!.Text); // which is read first
        var before = battle.LastShot;
        while (battle.LastShot == before && _time < End) Next(battle);
        var over = before!.At + Showdown.WarningSeconds + Showdown.AttackSeconds; // nobody has to bear two at once
        Assert.InRange(battle.LastShot!.At, End - 26 - Frame, Math.Max(End - 26, over) + 3 * Frame);
    }

    [Theory]
    [InlineData(0.7, 23, 28.2)]
    [InlineData(0.95, 15, 20.2)]
    public void A_boss_who_is_far_behind_attacks_more_often(double crowd, double soonest, double latest)
    {
        for (var seed = 0; seed < 10; seed++)
        {
            var battle = New(new Contender(0.1, Attack.LeftyFlip, "Trick"), seed: seed);
            for (; battle.Crowd < crowd; Next(battle)) _rival = _rival with { Missed = _rival.Missed + 1 };
            while (battle.LastShot is null) Next(battle);
            var first = battle.LastShot;
            while (battle.LastShot == first) Next(battle);
            Assert.InRange(battle.LastShot!.At - first.At, soonest - Frame, latest);
        }
    }

    [Fact]
    public void The_last_notes_are_without_attacks()
    {
        var battle = New(new Contender(0.1, Attack.LeftyFlip, "Trick"));
        Wait(battle, End - 16);
        var last = battle.LastShot;
        Wait(battle, 15);
        Assert.Same(last, battle.LastShot);
    }

    [Fact]
    public void A_snapped_string_is_repaired_by_tapping_it()
    {
        var battle = New(new Contender(0.1, Attack.BrokenString, "Snapped string"));
        Wait(battle, 40);
        var broken = Assert.Single(battle.Player.Strikes);
        Assert.Equal(4, broken.Left);
        for (var i = 0; i < 3; i++) Next(battle, taps: new[] { broken.Lane });
        Assert.Equal(1, Assert.Single(battle.Player.Strikes).Left);
        Next(battle, taps: new[] { broken.Lane });
        Assert.Empty(battle.Player.Strikes);
    }

    [Fact]
    public void The_trick_of_the_boss_counts_for_the_shared_crowd_too()
    {
        var battle = New();
        _rival = _rival with { Missed = 2 };
        Next(battle, turn: Trick(perHit: 0.5));
        Assert.Equal(0.5 + Step, battle.Crowd, 6);

        _rival = _rival with { Missed = 4 };
        Next(battle, power: true, turn: Trick(perHit: 0.5)); // Stage Power helps
        Assert.Equal(0.5 + 3 * Step, battle.Crowd, 6);

        _player = _player with { Missed = 1 };
        Next(battle, turn: Trick(perSlip: 2));
        Assert.Equal(0.5 + Step, battle.Crowd, 6);
    }

    [Fact]
    public void A_paid_crowd_alone_never_puts_the_player_out()
    {
        var battle = New();
        for (var i = 0; i < 1000; i++) Next(battle, turn: Trick(loss: 0.01));
        Assert.Equal((DuelResult.None, 0.1), (battle.Result, battle.Crowd));
    }

    [Theory]
    [InlineData(Cue.LightsOut, true)]
    [InlineData(Cue.Bell, true)]
    [InlineData(Cue.Safe, false)]
    [InlineData(Cue.CrowdWon, false)]
    public void What_the_trick_does_to_the_player_comes_from_the_boss(Cue cue, bool isShot)
    {
        var battle = New();
        Next(battle, turn: Trick(cue: cue));
        var at = _time;
        Next(battle, turn: Trick(cue: cue)); // once for each time
        Assert.Equal(isShot ? new Shot(null, false, at) : null, battle.LastShot);
    }

    [Fact]
    public void How_to_send_an_attack_is_not_said_any_longer_once_the_player_has()
    {
        var battle = New();
        Load(battle, 1);
        Assert.Contains("loaded", battle.Call!.Text);
        Next(battle, fires: true);
        Assert.Null(battle.Call);
        _rival = _rival with { Missed = 20 };
        Next(battle);
        Assert.Contains("lead", battle.Call!.Text);
    }

    [Fact]
    public void Half_a_minute_before_the_end_there_is_one_warning()
    {
        var battle = New();
        Assert.Contains("Rival", battle.Call!.Detail);
        Wait(battle, End - 31);
        Assert.DoesNotContain("30 seconds", battle.Call.Text);
        Wait(battle, 2);
        var warning = battle.Call;
        Assert.Equal(("30 seconds left!", false, CallSound.LastCall), (warning.Text, warning.IsGood, warning.Sound));
        Wait(battle, 5);
        Assert.Same(warning, battle.Call);
    }

    [Fact]
    public void After_a_pause_nothing_counts_twice()
    {
        var battle = New();
        Wait(battle, 10);
        _player = _player with { Missed = 2 };
        Next(battle);
        var crowd = battle.Crowd;
        _time -= 2.5;
        for (var i = 0; i < 45; i++) Next(battle);
        Assert.Equal(crowd, battle.Crowd);
        _player = _player with { Missed = 3 };
        Wait(battle, 1);
        Assert.Equal(crowd - Step, battle.Crowd, 6);
    }

    [Fact]
    public void Every_boss_of_the_last_signal_plays_better_on_a_higher_difficulty()
    {
        var bosses = Story.TheLastSignal.Select(stage => stage.Contender!).ToList();
        Assert.All(bosses, boss => Assert.NotEmpty(boss.Attacks!));
        foreach (var boss in bosses)
        {
            Assert.True(boss.Slips[Level.Easy] > boss.Slips[Level.Hard] && boss.Slips[Level.Hard] > boss.Slips[Level.Expert]);
            Assert.InRange(boss.Slips[Level.Easy] + Contender.RattledOn(Level.Easy), 0, 0.8); // they still play
        }
    }

    /// <summary>With the boss's real trick, on Hard, against someone who makes this many mistakes when nothing is in the way.</summary>
    [Theory]
    [InlineData(1, 0.05, 28, 30)]
    [InlineData(1, 0.12, 16, 28)]
    [InlineData(1, 0.25, 0, 3)]
    [InlineData(4, 0.05, 28, 30)]
    [InlineData(4, 0.25, 0, 3)]
    [InlineData(6, 0.05, 26, 30)]
    [InlineData(6, 0.16, 0, 8)]
    [InlineData(7, 0.05, 26, 30)]
    [InlineData(7, 0.16, 0, 5)]
    public void A_good_player_usually_wins_and_a_poor_one_does_not(int stage, double slips, int least, int most) =>
        Assert.InRange(Enumerable.Range(0, 30).Count(seed => Wins(Story.TheLastSignal[stage - 1], slips, seed)), least, most);

    /// <summary>The real boss songs on Hard: how long they are, and about how many notes they have.</summary>
    private static readonly IReadOnlyDictionary<string, (double End, int Notes)> Songs = new Dictionary<string, (double, int)>
    {
        ["keith"] = (179, 365), ["kickflip"] = (197, 545), ["lorraine"] = (199, 500), ["foreman"] = (249, 565), ["choirmaster"] = (264, 870), ["goldie"] = (195, 640), ["headliner"] = (338, 1250),
    };

    private static bool Wins(StageStory story, double slips, int seed, Level level = Level.Hard, int losses = 0) => Play(story, slips, seed, level, losses).HasWon;

    /// <param name="sends">The player uses the attacks that they load.</param>
    /// <param name="saves">But only in the last half minute.</param>
    /// <param name="hasWhammy">The whammy bar of their guitar works.</param>
    /// <param name="lastSlips">What the player misses in the last half minute, if that is not the same.</param>
    private static (bool HasWon, int Attacks, double Crowd, bool WasBlinded) Play(StageStory story, double slips, int seed, Level level = Level.Hard, int losses = 0, bool sends = true, double? lastSlips = null, bool saves = false, bool hasWhammy = true)
    {
        const int phraseLength = 12;
        var (end, notes) = Songs[story.Figure!];
        var phraseEvery = (int)(notes / (end / 16)); // about one in 16 seconds
        var trick = new BossFight(new Boss(story.BossName!, story.Gimmick!), end, level: level);
        var battle = new Showdown(story.BossName!, story.Contender!, level, notes, end, seed, losses);
        var dice = new Random(seed + 1000);
        var (you, boss) = (default(Tally), default(Tally));
        var attacks = new HashSet<Shot>();
        var wasBlinded = false;
        var (streak, power, powerLeft, youAreClean, bossIsClean) = (0, 0.0, 0.0, true, true);
        for (var time = 0.0; battle.Result == DuelResult.None; time += Frame)
        {
            var played = you.Hit + you.Missed;
            var turn = trick.Update(time, new Playing(played, notes - played, streak, power >= 0.5 || battle.Player.Held.Count > 0, powerLeft > 0, battle.Player.Strikes.Count > 0));
            power *= 1 - turn.PowerLoss;
            powerLeft -= Frame;
            var fires = sends && battle.Player.Held.Count > 0 && powerLeft <= 0 && dice.NextDouble() < Frame / 6 && (!saves || time > end - 30);
            if (fires) (powerLeft, power) = (4, Math.Max(0, power - 0.25));
            if (played < notes && time >= played * end / notes)
            {
                var chance = (time > end - 30 && lastSlips is { } last ? last : slips) + (turn.Darkness > 0.5 ? 0.08 : 0)
                    + (battle.Player.Suffers(Attack.BrokenString, time) ? 0.25 : 0) + (battle.Player.Suffers(Attack.LeftyFlip, time) ? 0.3 : 0) + (battle.Player.Suffers(Attack.AmpOverload, time) ? 0.1 : 0) + (battle.Player.Suffers(Attack.WhammyBar, time) ? 1 : 0);
                if (played % phraseEvery == phraseEvery - phraseLength) youAreClean = bossIsClean = true;
                if (dice.NextDouble() < chance) (you, streak, youAreClean) = (you with { Missed = you.Missed + 1 }, 0, false);
                else (you, streak) = (you with { Hit = you.Hit + 1 }, streak + 1);
                if (battle.BossMisses(time, 1 << dice.Next(5))) (boss, bossIsClean) = (boss with { Missed = boss.Missed + 1 }, false);
                else boss = boss with { Hit = boss.Hit + 1 };
                if (played % phraseEvery == phraseEvery - 1)
                {
                    if (youAreClean) (power, you) = (Math.Min(1, power + 0.25), you with { Phrases = you.Phrases + 1 });
                    if (bossIsClean) boss = boss with { Phrases = boss.Phrases + 1 };
                }
            }

            var broken = battle.Player.Strikes.Where(strike => strike.Attack == Attack.BrokenString && strike.IsOn(time)).Select(strike => strike.Lane);
            battle.Update(new ShowdownMoment(time, you, boss, powerLeft > 0, turn, dice.NextDouble() < 5 * Frame ? broken.ToArray() : Array.Empty<int>(), played >= notes, fires, hasWhammy && battle.Player.Suffers(Attack.WhammyBar, time) && dice.NextDouble() < 2.5 * Frame ? 1 : 0));
            if (battle.LastShot is { ByPlayer: false, Attack: not null } shot) attacks.Add(shot);
            wasBlinded |= turn.Darkness > 0 && battle.Player.Strikes.Any(strike => strike.IsOn(time) && strike.Attack != Attack.BrokenString); // that one stays until it is tapped
        }

        return (battle.Result == DuelResult.Won, attacks.Count, battle.Crowd, wasBlinded);
    }

    public static IEnumerable<object[]> Stages => Enumerable.Range(1, 7).Select(stage => new object[] { stage });

    [Theory]
    [MemberData(nameof(Stages))]
    public void Every_boss_keeps_attacking(int stage) =>
        Assert.All(Enumerable.Range(0, 20), seed => Assert.InRange(Play(Story.TheLastSignal[stage - 1], 0.08, seed).Attacks, 4, 14));

    [Theory]
    [InlineData(1)]
    [InlineData(7)]
    public void No_attack_hits_while_the_lights_are_out(int stage) =>
        Assert.All(Enumerable.Range(0, 60), seed => Assert.False(Play(Story.TheLastSignal[stage - 1], 0.08, seed).WasBlinded));

    [Fact]
    public void The_last_two_bosses_are_the_hardest()
    {
        var wins = Story.TheLastSignal.Select(story => Enumerable.Range(0, 200).AsParallel().Count(seed => Wins(story, 0.1, seed))).ToList();
        Assert.True(wins.Take(5).Min() > wins[5] && wins[5] > wins[6] && wins[0] == wins.Max(), string.Join(" ", wins));
    }

    [Theory]
    [InlineData(Level.Easy, 0.2)]
    [InlineData(Level.Medium, 0.15)]
    public void The_last_boss_is_the_hardest_and_the_first_two_are_the_easiest_on_every_difficulty(Level level, double slips)
    {
        var wins = Story.TheLastSignal.Select(story => Enumerable.Range(0, 200).AsParallel().Count(seed => Wins(story, slips, seed, level))).ToList();
        Assert.True(wins.Take(6).Min() > wins[6] && wins.Take(2).Min() > wins.Skip(2).Max() && wins.Min() > 60, string.Join(" ", wins));
    }

    [Theory]
    [MemberData(nameof(Stages))]
    public void Attacks_decide_a_battle_between_equals(int stage)
    {
        int Wins(bool sends) => Enumerable.Range(0, 200).AsParallel().Count(seed => Play(Story.TheLastSignal[stage - 1], 0.1, seed, sends: sends).HasWon);
        var (with, without) = (Wins(sends: true), Wins(sends: false));
        Assert.InRange(with, 130, 196);
        Assert.InRange(without, 40, with - (stage == 1 ? 8 : 25)); // the first boss can be beaten without them
    }

    [Theory]
    [MemberData(nameof(Stages))]
    public void The_last_half_minute_can_still_cost_a_good_player_the_battle(int stage) =>
        Assert.InRange(Enumerable.Range(0, 60).Count(seed => Play(Story.TheLastSignal[stage - 1], 0.05, seed, lastSlips: 0.25).HasWon), 6, 50);

    [Theory]
    [MemberData(nameof(Stages))]
    public void To_save_all_attacks_for_the_end_is_not_better_than_to_use_them(int stage)
    {
        int Wins(bool saves) => Enumerable.Range(0, 300).AsParallel().Count(seed => Play(Story.TheLastSignal[stage - 1], 0.12, seed, saves: saves).HasWon);
        Assert.InRange(Wins(saves: true), 0, Wins(saves: false) + 30);
    }

    [Theory]
    [MemberData(nameof(Stages))]
    public void Nobody_is_stuck_at_a_boss_on_the_lower_difficulties(int stage)
    {
        foreach (var story in new[] { Story.TheLastSignal[stage - 1], Story.TheLastSignal[stage - 1].KeepingNotes() })
        {
            int Wins(Level level, double slips) => Enumerable.Range(0, 100).AsParallel().Count(seed => Play(story, slips, seed, level, losses: 3).HasWon);
            Assert.InRange(Wins(Level.Easy, 0.3), 65, 100);
            Assert.InRange(Wins(Level.Medium, 0.2), 65, 100);
        }
    }

    [Theory]
    [InlineData(4, false, 0.27)]
    [InlineData(5, false, 0.16)]
    [InlineData(6, true, 0.16)] // Goldie only has dead frets for players who keep their notes
    [InlineData(7, false, 0.10)]
    public void Without_a_whammy_bar_that_works_every_boss_can_still_be_beaten(int stage, bool keepsNotes, double atMostHarder)
    {
        var story = keepsNotes ? Story.TheLastSignal[stage - 1].KeepingNotes() : Story.TheLastSignal[stage - 1];
        int Wins(double slips, bool hasWhammy) => Enumerable.Range(0, 200).AsParallel().Count(seed => Play(story, slips, seed, hasWhammy: hasWhammy).HasWon);
        Assert.InRange(Wins(0.1, hasWhammy: false), Wins(0.1, hasWhammy: true) - (int)(atMostHarder * 200), 200);
        Assert.InRange(Wins(0.05, hasWhammy: false), 190, 200);
    }

    /// <summary>What all taps, all strums or notes in twos and threes do to a real player is not in here, because nobody has measured that.</summary>
    [Theory]
    [InlineData(Level.Easy, 0.2)]
    [InlineData(Level.Medium, 0.15)]
    [InlineData(Level.Hard, 0.1)]
    [InlineData(Level.Expert, 0.1)]
    public void Bosses_who_keep_the_notes_are_about_as_hard_as_usual_on_every_difficulty(Level level, double slips)
    {
        double WinsOf(StageStory story) => Enumerable.Range(0, 900).AsParallel().Count(seed => Wins(story, slips, seed, level)) / 9.0;
        var usual = Story.TheLastSignal.Select(WinsOf).ToList();
        var kept = Story.TheLastSignal.Select((story, index) => story.ContenderKeepingNotes is null ? usual[index] : WinsOf(story.KeepingNotes())).ToList(); // the others play as usual
        var words = $"{string.Join(" ", kept)}, and usually {string.Join(" ", usual)}";
        Assert.True(kept.Zip(usual).All(pair => Math.Abs(pair.First - pair.Second) <= 8), words); // luck alone is good for some of that in 900 battles. With 1,500 of each it is at most 4, as docs/design.md says, so work that out again after a change
        Assert.True(kept.Take(6).Min() > kept[6], words);
        if (level == Level.Hard) Assert.True(kept.Take(5).Min() > kept[5], words);
    }

    [Fact]
    public void Bosses_who_keep_the_notes_have_other_tricks_and_attacks()
    {
        var stages = new BossRules(KeepsNotes: true, new HashSet<Attack>()).For(Campaign.TheLastSignal).Stages;
        Assert.All(stages, story =>
        {
            Assert.NotEmpty(story.Contender!.Attacks!);
            Assert.DoesNotContain(story.Contender.Attacks!, each => Duel.ChangesNotes(each.Attack));
            Assert.True(story.Gimmick!.Trick is not (Careers.Trick.FastTaps or Careers.Trick.AllStrums or Careers.Trick.ExtraNotes), story.BossName);
            Assert.DoesNotContain("strum", story.Gimmick.Rule, StringComparison.OrdinalIgnoreCase);
            Assert.InRange(Play(story, 0.08, 1).Attacks, 4, 14);
        });
        Assert.All(Enumerable.Range(0, 60), seed => Assert.False(Play(stages[4], 0.08, seed).WasBlinded));
        Assert.Equal(Story.TheLastSignal.Select(story => (story.Title, story.BossName, story.Figure)), stages.Select(story => (story.Title, story.BossName, story.Figure)));
    }

    [Fact]
    public void Dead_frets_pass_sooner_after_the_player_did_nothing_about_them()
    {
        var battle = New(new Contender(0.1, Attack.WhammyBar, "Trick"));
        double Dead(bool helps)
        {
            while (battle.Player.Strikes.Count == 0) Next(battle, pushes: 1); // which they also do on long notes, and that is no answer
            var strike = battle.Player.Strikes[0];
            while (battle.Player.Strikes.Count > 0) Next(battle, pushes: helps && strike.IsOn(_time) ? 1 : 0);
            return Math.Round(strike.End - strike.Start, 6);
        }

        Assert.Equal(new[] { 2, 0.8, 0.8, 2 }, new[] { Dead(false), Dead(false), Dead(true), Dead(true) });
    }

    [Fact]
    public void A_boss_does_not_fight_back_right_after_an_attack()
    {
        for (var seed = 0; seed < 20; seed++)
        {
            var battle = New(new Contender(0.1, Attack.LeftyFlip, "Trick"), seed: seed);
            while (battle.LastShot is null) Next(battle);
            var first = battle.LastShot;
            while (battle.Player.Strikes.Count > 0) Next(battle);
            for (; battle.Crowd < 0.8; Next(battle)) _rival = _rival with { Missed = _rival.Missed + 1 };
            while (battle.LastShot == first) Next(battle);
            Assert.Equal("Rival is fighting back!", battle.Call!.Text);
            Assert.InRange(battle.LastShot!.At - first.At, 12, 12 + 4 * Frame);
        }
    }

    [Fact]
    public void Dead_frets_from_the_boss_come_back_with_the_whammy_bar_or_by_themselves()
    {
        foreach (var pushes in new[] { 1, 0 })
        {
            var battle = New(new Contender(0.1, Attack.WhammyBar, "Trick"));
            while (battle.LastShot is null) Next(battle, pushes: 1);
            Wait(battle, Showdown.WarningSeconds - 2 * Frame);
            Next(battle, pushes: 5); // too early
            while (!battle.Player.Suffers(Attack.WhammyBar, _time)) Next(battle);
            Assert.Equal(1, battle.Player.Strikes.Single().Left);
            var hitAt = _time;
            while (battle.Player.Strikes.Count > 0) Next(battle, pushes: pushes);
            Assert.InRange(_time - hitAt, 0, pushes > 0 ? 3 * Frame : Showdown.DeadSeconds + 2 * Frame);
            Assert.True(pushes > 0 || _time - hitAt > Showdown.DeadSeconds - 2 * Frame);
        }
    }

    [Theory]
    [InlineData(1, false, 3)] // they get everything wrong by themselves
    [InlineData(1, true, 3)] // and an attack does not make that count for less
    [InlineData(0, true, 1)] // only because of the attack
    public void At_the_end_mistakes_count_triple_but_not_those_that_the_player_causes(double slips, bool attacks, double worth)
    {
        for (var seed = 0; seed < 5; seed++)
        {
            var battle = New(new Contender(slips), seed: seed);
            while (battle.Player.Held.Count == 0 || battle.Player.Held[^1] != Attack.WhammyBar) Load(battle, 1); // everything is missed then
            Wait(battle, End - 20 - _time);
            Next(battle, fires: attacks);
            Wait(battle, 1);
            Assert.True(battle.BossMisses(_time, 1));
            Wait(battle, 0.2); // the game counts it a little later
            var before = battle.Crowd;
            _rival = _rival with { Missed = _rival.Missed + 1 };
            Next(battle);
            Assert.Equal(worth * Step, battle.Crowd - before, 9);
        }
    }

    [Fact]
    public void A_note_that_the_game_never_counts_does_not_change_what_the_next_one_is_worth()
    {
        var battle = New(new Contender(0));
        while (battle.Player.Held.Count == 0 || battle.Player.Held[^1] != Attack.WhammyBar) Load(battle, 1);
        Wait(battle, End - 20 - _time);
        Next(battle, fires: true);
        Wait(battle, 1);
        Assert.True(battle.BossMisses(_time, 1));
        Wait(battle, 5);
        var before = battle.Crowd;
        _rival = _rival with { Missed = _rival.Missed + 1 };
        Next(battle);
        Assert.Equal(3 * Step, battle.Crowd - before, 9);
    }

    [Theory]
    [InlineData(0.5)]
    [InlineData(0.95)]
    public void Nothing_comes_while_the_last_call_is_read(double crowd)
    {
        for (var seed = 0; seed < 10; seed++)
        {
            var battle = New(new Contender(0.1, Attack.LeftyFlip, "Trick"), seed: seed);
            for (; battle.Crowd < crowd; Next(battle)) _rival = _rival with { Missed = _rival.Missed + 1 };
            while (battle.Call?.Text != "30 seconds left!") Next(battle);
            var (before, readAt) = (battle.LastShot, _time);
            _rival = _rival with { Missed = _rival.Missed + 1000 }; // now they have the whole crowd, which is also said
            while (_time < readAt + 4 - 2 * Frame) Next(battle);
            Assert.Equal((before, "30 seconds left!"), (battle.LastShot, battle.Call!.Text));
        }
    }

    private int MissesIn1000(Showdown battle) => Enumerable.Range(0, 1000).Count(_ => battle.BossMisses(_time, 1));
}
