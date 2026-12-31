using StageHero.Careers;
using StageHero.Options;
using StageHero.Play;
using StageHero.Songs;
using Xunit;

namespace StageHero.Tests;

public class OptionsTests
{
    private bool _isOn = true;
    private int _number = 1;

    private OptionsPage NewPage() => new(new[]
    {
        Option.Switch("A", "Switch", "", "", () => _isOn, value => _isOn = value),
        Option.Choice("B", "Choice", "", "", new[] { 1, 2, 3 }, () => _number, value => _number = value, value => $"{value}") with { NeedsRestart = true },
        new Option("C", "Page", "", "", () => "", null),
    });

    [Fact]
    public void A_strum_goes_round_and_green_changes_the_selected_option()
    {
        var page = NewPage();
        Assert.True(page.Change(1));
        Assert.Equal((false, "Off", true), (_isOn, page.Option.Value(), page.Option.IsOff));
        Assert.True(page.Press(MenuButton.Down, MenuPhase.Press));
        page.Change(1);
        page.Change(1);
        page.Change(1);
        Assert.Equal((1, 4), (_number, page.Changes));
        Assert.True(page.Press(MenuButton.Yellow, MenuPhase.Press));
        Assert.Equal(3, _number);
        Assert.False(page.Press(MenuButton.Blue, MenuPhase.Press));
        page.Press(MenuButton.Down, MenuPhase.Repeat);
        Assert.False(page.Change(1)); // it opens a page
        page.Press(MenuButton.Down, MenuPhase.Press);
        Assert.Equal(0, page.Selected);
        page.Press(MenuButton.Up, MenuPhase.Press);
        Assert.Equal(2, page.Selected);
        Assert.Equal(5, page.Changes);
    }

    [Fact]
    public void Orange_and_a_strum_go_to_the_first_option_of_the_next_tab()
    {
        var page = new OptionsPage(new[] { "A", "A", "B", "B", "B", "C" }.Select((tab, i) => new Option(tab, $"{i}", "", "", () => "", null)).ToList());
        Assert.Equal(new[] { "A", "B", "C" }, page.Tabs);
        Assert.Equal(new[] { "0", "1" }, page.OnTab.Select(option => option.Title));

        page.Press(MenuButton.Down, MenuPhase.Press);
        page.Press(MenuButton.Down, MenuPhase.Press); // past the last one of the tab
        Assert.Equal(("B", 2), (page.Tab, page.Selected));

        page.Press(MenuButton.Down, MenuPhase.Press);
        Assert.False(page.Press(MenuButton.Orange, MenuPhase.Press));
        var jumps = new[] { MenuButton.Down, MenuButton.Down, MenuButton.Up, MenuButton.Up }.Select(button =>
        {
            Assert.True(page.Press(button, MenuPhase.Press));
            return page.Selected;
        }).ToList();
        Assert.Equal(new[] { 5, 0, 5, 2 }, jumps);

        page.Press(MenuButton.Orange, MenuPhase.Release);
        page.Press(MenuButton.Down, MenuPhase.Press);
        Assert.Equal(3, page.Selected);
        page.Press(MenuButton.Right, MenuPhase.Press);
        Assert.Equal(5, page.Selected);
    }

    [Fact]
    public void The_player_hears_that_a_change_waits_for_a_restart_until_it_is_undone()
    {
        var page = NewPage();
        page.Change(1);
        Assert.DoesNotContain("start the game", page.Hint);
        page.Press(MenuButton.Down, MenuPhase.Press);
        page.Change(1);
        Assert.True(page.Option.IsWaiting);
        Assert.Contains("start the game", page.Hint);
        page.Press(MenuButton.Up, MenuPhase.Press);
        Assert.Contains("Some of your changes", page.Hint);
        page.Press(MenuButton.Down, MenuPhase.Press);
        page.Change(-1);
        Assert.False(page.Option.IsWaiting);
        Assert.DoesNotContain("start the game", page.Hint);
    }

    [Fact]
    public void A_value_from_the_settings_file_that_is_not_in_the_list_goes_on_with_the_first()
    {
        _number = 9;
        var page = NewPage();
        page.Press(MenuButton.Down, MenuPhase.Press);
        page.Change(1);
        Assert.InRange(_number, 1, 3);
    }

    public static IEnumerable<object[]> AllRules => Enumerable.Range(0, 32).Select(bits => new object[] { bits });

    /// <summary>With every mix of the four attacks that the bosses of The Last Signal have.</summary>
    [Theory]
    [MemberData(nameof(AllRules))]
    public void No_boss_sends_an_attack_that_is_off_and_none_is_left_without_one_while_there_is_any(int bits)
    {
        var attacks = new[] { Attack.AmpOverload, Attack.LeftyFlip, Attack.BrokenString, Attack.WhammyBar };
        var off = attacks.Where((_, i) => (bits >> i & 1) == 1).ToHashSet();
        var rules = new BossRules(KeepsNotes: bits >= 16, off);
        var isAnyLeft = attacks.Any(rules.Allows);
        foreach (var stage in rules.For(Campaign.TheLastSignal).Stages)
        {
            Assert.All(stage.Contender!.Attacks!, each => Assert.True(rules.Allows(each.Attack), $"{stage.BossName} sends {each.Attack}"));
            Assert.Equal(isAnyLeft, stage.Contender.Attacks!.Count > 0);
            Assert.All(stage.Contender.Attacks!, each => Assert.NotEmpty(each.Name));
        }
    }

    [Fact]
    public void Without_any_change_the_campaign_is_the_same_one() => Assert.Same(Campaign.TheLastSignal, new BossRules(KeepsNotes: false, new HashSet<Attack>()).For(Campaign.TheLastSignal));

    [Fact]
    public void The_rules_have_the_same_key_only_if_they_are_the_same()
    {
        string Key(bool keeps, params Attack[] off) => new BossRules(keeps, off.ToHashSet()).Key;
        Assert.Equal(Key(false, Attack.BrokenString, Attack.WhammyBar), Key(false, Attack.WhammyBar, Attack.BrokenString));
        Assert.Equal(4, new[] { Key(false), Key(true), Key(false, Attack.BrokenString), Key(false, Attack.WhammyBar) }.Distinct().Count());
    }

    [Fact]
    public void Other_rules_in_the_middle_of_a_career_change_the_bosses_and_nothing_else()
    {
        var folder = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName());
        Directory.CreateDirectory(folder);
        try
        {
            var book = new CareerBook(Campaign.TheLastSignal, TestSongs.Make(95), Campaign.TheLastSignal.FileIn(folder), _ => { }, _ => 0);
            var picker = new SongPicker(book, Enumerable.Range(1, 9).Select(id => new Venue((byte)id, $"{id}")).ToList(), Level.Hard);
            book.SongEnded(picker.Slot!.Song, Level.Hard, null);
            picker.Press(MenuButton.Down, MenuPhase.Press);
            picker.Press(MenuButton.Down, MenuPhase.Press);
            picker.Press(MenuButton.Yellow, MenuPhase.Press);
            var before = (picker.Slot, picker.Venue, picker.PassedOn(Level.Hard));

            book.Use(new BossRules(KeepsNotes: false, new HashSet<Attack> { Attack.AmpOverload }));
            picker.Refresh();

            Assert.Equal(before, (picker.Slot, picker.Venue, picker.PassedOn(Level.Hard)));
            Assert.Same(book[Level.Hard], picker.Career);
            Assert.DoesNotContain(picker.Career.Stages[0].Story.Contender!.Attacks!, each => each.Attack == Attack.AmpOverload);
            book.Use(new BossRules(KeepsNotes: false, new HashSet<Attack>()));
            Assert.Contains(book[Level.Hard].Stages[0].Story.Contender!.Attacks!, each => each.Attack == Attack.AmpOverload);
        }
        finally { Directory.Delete(folder, recursive: true); }
    }

    [Fact]
    public void One_that_another_one_overrules_is_shown_as_off_and_stays_what_it_was()
    {
        var (isOn, isOverruled) = (true, true);
        var page = new OptionsPage(new[] { Option.Switch("", "", "", "", () => isOn, value => isOn = value) with { Overruled = () => isOverruled ? "Because of that one" : null } });
        page.Change(1);
        Assert.Equal((true, "Off", true), (isOn, page.Option.Shown, page.Option.IsOff));
        isOverruled = false;
        Assert.Equal("On", page.Option.Shown);
        page.Change(1);
        Assert.False(isOn);
    }
}
