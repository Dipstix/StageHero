using StageHero.Careers;
using StageHero.Play;
using Xunit;

namespace StageHero.Tests;

public class BossIntroTests
{
    private static readonly IntroCard Card = new("Stage 1: Garage", "Keith", "\"Hi.\"", "Loud", "He is loud.");

    [Fact]
    public void The_intro_is_over_when_a_song_would_begin_without_one()
    {
        var intro = new BossIntro();

        Assert.True(intro.Begin(Card));
        Assert.Equal(0, intro.AgeAt(BossIntro.Start));
        Assert.Equal(BossIntro.Seconds - 1, intro.AgeAt(BossIntro.UsualStart - 1));
        Assert.Equal(0, intro.AgeAt(BossIntro.Start - 2.5)); // the game goes back after a pause
        Assert.Null(intro.AgeAt(BossIntro.UsualStart));
        Assert.Null(intro.AgeAt(30));
    }

    [Fact]
    public void A_song_without_a_boss_has_none()
    {
        var intro = new BossIntro();

        Assert.False(intro.Begin(null));
        Assert.Null(intro.AgeAt(BossIntro.Start + 1));
    }

    [Fact]
    public void Whoever_tries_again_does_not_see_it_again_but_the_next_time_they_do()
    {
        var intro = new BossIntro();
        intro.Begin(Card);

        Assert.False(intro.Begin(Card));
        intro.Forget();
        Assert.True(intro.Begin(Card));
    }

    [Fact]
    public void It_can_be_skipped()
    {
        var intro = new BossIntro();
        intro.Begin(Card);
        intro.Skip();

        Assert.Null(intro.AgeAt(BossIntro.Start + 2));
    }

    [Fact]
    public void Every_boss_of_the_career_is_introduced()
    {
        var bosses = Story.TheLastSignal.Select((story, i) => (story, i)).Where(stage => stage.story.BossName is not null).ToList();

        Assert.Equal(7, bosses.Count);
        Assert.All(bosses, stage =>
        {
            var card = IntroCard.For(stage.i + 1, "Stage", stage.story)!;
            Assert.StartsWith($"Stage {stage.i + 1}: ", card.Place);
            Assert.All(new[] { card.Boss, card.Line, card.RuleName, card.Rule }, Assert.NotEmpty);
        });
    }
}

public class BossActsTests
{
    private readonly BossActs _acts = new();

    [Fact]
    public void They_enter_once_when_their_name_comes_up()
    {
        Assert.Null(_acts.Next(-8, 0.5, null, DuelResult.None));
        Assert.Equal(BossAct.Enter, _acts.Next(-8, BossIntro.NameAt, null, DuelResult.None));
        Assert.Null(_acts.Next(-8, 3, null, DuelResult.None));
        Assert.Equal(BossAct.Threaten, _acts.Next(-5, BossIntro.RuleAt, null, DuelResult.None));
        Assert.Equal(BossAct.Dare, _acts.Next(-3, BossIntro.DareAt, null, DuelResult.None));
        Assert.Null(_acts.Next(-3, BossIntro.DareAt + 1, null, DuelResult.None));
        Assert.Null(_acts.Next(-6, BossIntro.RuleAt - 0.1, null, DuelResult.None)); // after a pause
        Assert.Equal(BossAct.Threaten, _acts.Next(-5, BossIntro.RuleAt, null, DuelResult.None));
    }

    [Fact]
    public void Nothing_takes_a_boss_who_has_just_been_hit_out_of_the_picture()
    {
        Assert.Equal(BossAct.Suffer, _acts.Next(5, null, new Shot(Attack.LeftyFlip, true, 5), DuelResult.None));
        Assert.Null(_acts.Next(5.25, null, new Shot(Attack.WhammyBar, true, 5.25), DuelResult.None));
        Assert.Null(_acts.Next(6, null, new Shot(null, false, 6), DuelResult.None));
        Assert.Equal(BossAct.Attack, _acts.Next(8, null, new Shot(null, false, 8), DuelResult.None));
    }

    [Fact]
    public void They_act_once_on_every_attack()
    {
        var first = new Shot(null, false, 10);
        var second = new Shot(Attack.AmpOverload, true, 30);

        Assert.Equal(BossAct.Attack, _acts.Next(10, null, first, DuelResult.None));
        Assert.Null(_acts.Next(10, null, first, DuelResult.None));
        Assert.Equal(BossAct.Suffer, _acts.Next(10, null, second, DuelResult.None));
    }

    [Fact]
    public void The_end_goes_before_everything_else()
    {
        var shot = new Shot(null, false, 10);

        Assert.Equal(BossAct.Lose, _acts.Next(10, null, shot, DuelResult.Won));
        Assert.Null(_acts.Next(10, null, shot, DuelResult.Won));
    }

    [Fact]
    public void They_react_when_the_lead_changes_unless_they_are_busy()
    {
        var shot = new Shot(null, false, 8);
        Assert.Equal(BossAct.Suffer, _acts.Next(5, null, null, DuelResult.None, new LeadChange(true, 5)));
        Assert.Equal(BossAct.Attack, _acts.Next(8, null, shot, DuelResult.None, new LeadChange(true, 5)));
        Assert.Null(_acts.Next(9, null, shot, DuelResult.None, new LeadChange(false, 9)));
        Assert.Null(_acts.Next(12, null, shot, DuelResult.None, new LeadChange(false, 9)));
        Assert.Equal(BossAct.ShowOff, _acts.Next(17, null, shot, DuelResult.None, new LeadChange(false, 17)));
    }

    [Fact]
    public void They_do_not_show_off_when_the_battle_is_over() => Assert.Null(_acts.Next(60, null, null, DuelResult.None, mayShowOff: false));

    /// <summary>The first cue of each trick, as the bosses have it in the game.</summary>
    [Fact]
    public void Showing_off_is_over_before_the_trick_of_the_boss_begins()
    {
        const double length = 2.4;
        foreach (var story in StageHero.Careers.Story.TheLastSignal)
        {
            var (fight, acts) = (new BossFight(new Boss(story.BossName!, story.Gimmick!), 240, isKnown: true), new BossActs());
            Shot? shot = null;
            Cue? before = null;
            var showedOffAt = -10.0;
            for (var time = 0.0; time < 190; time += 0.05)
            {
                var cue = fight.Update(time, new Playing(0, 500, 0, false, false)).Alert?.Cue;
                if (cue != before && cue is Cue.LightsOut or Cue.Bell or Cue.Overtime or Cue.PaidAgain or Cue.Silence) shot = new Shot(null, false, time);
                before = cue;
                var act = acts.Next(time, null, shot, DuelResult.None);
                if (act == BossAct.ShowOff) showedOffAt = time;
                if (act == BossAct.Attack) Assert.True(time - showedOffAt >= length, $"{story.BossName} at {time:0.0}");
            }
        }
    }

    [Fact]
    public void They_show_off_when_nothing_happens_for_a_while()
    {
        Assert.Null(_acts.Next(BossActs.Patience - 1, null, null, DuelResult.None));
        Assert.Equal(BossAct.ShowOff, _acts.Next(BossActs.Patience, null, null, DuelResult.None));
        Assert.Null(_acts.Next(BossActs.Patience + 1, null, null, DuelResult.None));

        var shot = new Shot(null, false, 20);
        Assert.Equal(BossAct.Attack, _acts.Next(20, null, shot, DuelResult.None));
        Assert.Null(_acts.Next(BossActs.Patience * 2, null, shot, DuelResult.None)); // the attack counts too
        Assert.Equal(BossAct.ShowOff, _acts.Next(20 + BossActs.Patience, null, shot, DuelResult.None));
    }

    [Fact]
    public void They_win_when_the_player_loses() => Assert.Equal(BossAct.Win, _acts.Next(10, null, null, DuelResult.Lost));
}
