using StageHero.Careers;
using StageHero.Play;
using StageHero.Songs;
using Xunit;

namespace StageHero.Tests;

public sealed class SongPickerTests
{
    private static readonly Venue[] Venues = Enumerable.Range(1, 7).Select(i => new Venue((byte)i, $"Venue {i}")).ToArray();

    private readonly CareerBook _book = Book(TestSongs.Make(95));

    [Fact]
    public void Each_stage_has_its_title_above_its_songs()
    {
        var picker = Make();

        Assert.Equal(7 + 95, picker.Lines.Count);
        Assert.Null(picker.Lines[0].Slot);
        Assert.Equal("Turn It Down!", picker.Lines[0].Stage.Title);
        Assert.Equal((2, null), (picker.Lines[15].Stage.Number, picker.Lines[15].Slot));
        Assert.Equal((2, 1), (picker.Lines[16].Stage.Number, picker.Lines[16].Slot!.Number));
    }

    [Fact]
    public void It_starts_at_the_first_song_in_its_stages_venue()
    {
        var picker = Make();

        Assert.Equal(1, picker.Selected);
        Assert.Equal("s0", picker.Choice!.Song.Id);
        Assert.Equal((Level.Hard, Venues[0]), (picker.Choice.Level, picker.Choice.Venue));
    }

    [Fact]
    public void Later_it_starts_at_the_first_song_to_pass_in_the_furthest_stage()
    {
        PassStage(1);
        Pass("s14");

        var picker = Make();

        Assert.Equal("s15", picker.Slot!.Song.Id);
        Assert.Equal(Venues[1], picker.Venue);
    }

    [Theory]
    [InlineData(0, MenuButton.Down, MenuPhase.Press, 1)]
    [InlineData(1, MenuButton.Up, MenuPhase.Press, 0)]
    [InlineData(1, MenuButton.Down, MenuPhase.Repeat, 2)]
    [InlineData(13, MenuButton.Down, MenuPhase.Repeat, 14)] // over the title of stage 2
    [InlineData(14, MenuButton.Up, MenuPhase.Repeat, 13)]
    [InlineData(0, MenuButton.Up, MenuPhase.Press, 94)] // a fresh strum goes round
    [InlineData(94, MenuButton.Down, MenuPhase.Press, 0)]
    [InlineData(0, MenuButton.Up, MenuPhase.Repeat, 0)] // a held strum stops at the end
    [InlineData(94, MenuButton.Down, MenuPhase.Repeat, 94)]
    [InlineData(5, MenuButton.JumpDown, MenuPhase.Press, 14)] // from stage to stage
    [InlineData(14, MenuButton.JumpDown, MenuPhase.Repeat, 27)]
    [InlineData(85, MenuButton.JumpDown, MenuPhase.Press, 94)]
    [InlineData(94, MenuButton.JumpDown, MenuPhase.Press, 94)]
    [InlineData(20, MenuButton.JumpUp, MenuPhase.Press, 14)]
    [InlineData(14, MenuButton.JumpUp, MenuPhase.Press, 0)]
    [InlineData(0, MenuButton.JumpUp, MenuPhase.Press, 0)]
    [InlineData(5, MenuButton.JumpStart, MenuPhase.Press, 0)]
    [InlineData(5, MenuButton.JumpEnd, MenuPhase.Press, 94)]
    [InlineData(5, MenuButton.Down, MenuPhase.Release, 5)]
    [InlineData(5, MenuButton.Down, MenuPhase.Hold, 5)]
    [InlineData(5, MenuButton.Orange, MenuPhase.Press, 5)]
    public void Strumming_moves_through_the_songs(int from, MenuButton button, MenuPhase phase, int to)
    {
        var picker = Make();
        for (var i = 0; i < from; i++) picker.Press(MenuButton.Down, MenuPhase.Press);

        picker.Press(button, phase);

        Assert.Equal(to, Place(picker));
    }

    [Fact]
    public void Orange_turns_a_strum_into_a_jump_while_it_is_down()
    {
        var picker = Make();
        picker.Press(MenuButton.Orange, MenuPhase.Press);
        picker.Press(MenuButton.Orange, MenuPhase.Hold);
        picker.Press(MenuButton.Down, MenuPhase.Press);
        picker.Press(MenuButton.Down, MenuPhase.Release);
        picker.Press(MenuButton.Down, MenuPhase.Press);
        Assert.Equal(27, Place(picker));
        picker.Press(MenuButton.Up, MenuPhase.Press);
        Assert.Equal(14, Place(picker));

        picker.Press(MenuButton.Orange, MenuPhase.Release);
        picker.Press(MenuButton.Down, MenuPhase.Press);
        Assert.Equal(15, Place(picker));

        picker.Press(MenuButton.Orange, MenuPhase.Press);
        picker.ForgetHeldButtons(); // the list was closed before orange was let go
        picker.Press(MenuButton.Down, MenuPhase.Press);
        Assert.Equal(16, Place(picker));
    }

    [Fact]
    public void A_locked_song_can_be_looked_at_but_not_played()
    {
        var picker = Make();
        picker.Press(MenuButton.JumpDown, MenuPhase.Press);

        Assert.Equal((2, 1), (picker.Slot!.Stage, picker.Slot.Number));
        Assert.Null(picker.Choice);
        Assert.Equal("s14", picker.SongToHear!.Id);

        PassStage(1);
        Assert.Equal("s14", picker.Choice!.Song.Id);
    }

    [Fact]
    public void Yellow_changes_the_venue_until_the_player_goes_to_another_stage()
    {
        var picker = Make();
        picker.Press(MenuButton.Yellow, MenuPhase.Press);
        picker.Press(MenuButton.Yellow, MenuPhase.Repeat); // holding it does not race through them
        picker.Press(MenuButton.Down, MenuPhase.Press);
        Assert.Equal(Venues[1], picker.Choice!.Venue);

        for (var i = 0; i < 6; i++) picker.Press(MenuButton.Yellow, MenuPhase.Press);
        Assert.Equal(Venues[0], picker.Venue); // all the way round

        picker.Press(MenuButton.Yellow, MenuPhase.Press);
        picker.Press(MenuButton.JumpEnd, MenuPhase.Press);
        Assert.Equal(Venues[6], picker.Venue);
        picker.Press(MenuButton.JumpStart, MenuPhase.Press);
        Assert.Equal(Venues[0], picker.Venue);
    }

    [Fact]
    public void Blue_goes_to_the_career_of_the_next_difficulty_and_each_keeps_its_place()
    {
        PassStage(1);
        var picker = Make();
        picker.Press(MenuButton.Down, MenuPhase.Press);

        picker.Press(MenuButton.Blue, MenuPhase.Press);
        picker.Press(MenuButton.Blue, MenuPhase.Repeat); // holding it does not race through them
        Assert.Equal((Level.Expert, "s0", Venues[0]), (picker.Career.Level, picker.Choice!.Song.Id, picker.Venue));

        for (var i = 0; i < 3; i++) picker.Press(MenuButton.Blue, MenuPhase.Press);
        Assert.Equal((Level.Hard, "s15", Venues[1]), (picker.Career.Level, picker.Choice!.Song.Id, picker.Venue));
    }

    [Fact]
    public void It_can_go_to_a_song_that_was_just_opened()
    {
        var picker = Make();
        PassStage(1);

        picker.Select(picker.Career.Stages[1].Slots[0]);

        Assert.Equal(("s14", Venues[1]), (picker.Choice!.Song.Id, picker.Venue));
    }

    [Fact]
    public void Only_a_boss_song_comes_with_its_boss()
    {
        PassStage(1);
        PassStage(2);
        var picker = Make();

        foreach (var slot in picker.Career.Stages[1].Slots)
        {
            picker.Select(slot);
            Assert.Equal(slot.Kind == SlotKind.Boss ? ("Kid Kickflip", "kickflip") : (null, null), (picker.Choice!.Boss?.Name, picker.Choice.Figure));
        }
    }

    [Fact]
    public void An_empty_list_can_be_used_but_has_nothing_to_play()
    {
        var picker = new SongPicker(Book(new[] { new Song("a", "A", "", 60, 1, 1, null, 1) }), Venues, Level.Hard);

        foreach (var button in new[] { MenuButton.Down, MenuButton.Up, MenuButton.JumpStart, MenuButton.JumpEnd, MenuButton.JumpDown, MenuButton.JumpUp, MenuButton.Yellow }) picker.Press(button, MenuPhase.Press);
        Assert.Equal((-1, null, null), (picker.Selected, picker.Slot, picker.Choice));

        picker.Press(MenuButton.Blue, MenuPhase.Press);
        Assert.Equal("a", picker.Slot!.Song.Id);
    }

    private SongPicker Make() => new(_book, Venues, Level.Hard);

    /// <summary>It cannot be saved there, which does not matter here.</summary>
    private static CareerBook Book(IReadOnlyList<Song> songs) => new(Campaign.TheLastSignal, songs, new CareerFile("this file does not exist", 7), _ => { });

    private static int Place(SongPicker picker) => picker.Lines.Take(picker.Selected).Count(line => line.Slot is not null);

    private void Pass(string id) => _book[Level.Hard].Pass(TestSongs.Make(95).Single(song => song.Id == id), 3);

    private void PassStage(int stage)
    {
        foreach (var slot in _book[Level.Hard].Stages[stage - 1].Slots) _book[Level.Hard].Pass(slot.Song, 3);
    }
}

public class MenuGateTests
{
    private readonly MenuGate _gate = new();

    [Fact]
    public void Buttons_go_to_whoever_has_the_menu()
    {
        Assert.False(Take(MenuButton.Green, MenuPhase.Press, false));
        Assert.False(Take(MenuButton.Green, MenuPhase.Release, false));
        Assert.True(Take(MenuButton.Green, MenuPhase.Press, true));
        Assert.True(Take(MenuButton.Green, MenuPhase.Release, true));
    }

    [Fact]
    public void The_button_that_closes_the_list_stays_with_the_mod_until_it_is_let_go()
    {
        Assert.True(Take(MenuButton.Red, MenuPhase.Press, true));
        Assert.True(Take(MenuButton.Red, MenuPhase.Hold, false));
        Assert.True(Take(MenuButton.Red, MenuPhase.Repeat, false));
        Assert.True(Take(MenuButton.Red, MenuPhase.Release, false));

        Assert.False(Take(MenuButton.Red, MenuPhase.Press, false));
    }

    [Fact]
    public void Only_that_button_of_that_player_stays_with_the_mod()
    {
        Take(MenuButton.Red, MenuPhase.Press, true);

        Assert.False(Take(MenuButton.Green, MenuPhase.Press, false));
        Assert.False(Take(MenuButton.Red, MenuPhase.Hold, false, player: 1));
    }

    [Fact]
    public void A_button_held_when_the_list_opens_is_let_go_in_the_game()
    {
        Take(MenuButton.Down, MenuPhase.Press, false);

        Assert.True(Take(MenuButton.Down, MenuPhase.Repeat, true));
        Assert.False(Take(MenuButton.Down, MenuPhase.Release, true));
    }

    [Fact]
    public void A_missed_release_does_not_keep_the_button_from_the_game()
    {
        Take(MenuButton.Red, MenuPhase.Press, true);

        Assert.False(Take(MenuButton.Red, MenuPhase.Press, false));
        Assert.False(Take(MenuButton.Red, MenuPhase.Release, false));
    }

    private bool Take(MenuButton button, MenuPhase phase, bool modHasMenu, int player = 0) => _gate.BelongsToMod(player, button, phase, modHasMenu);
}

public class MenuPageTests
{
    private static readonly MenuPage Songs = new(IsOpen: true, ModPage.Campaign), Start = Songs with { Page = ModPage.Start }, Setlists = Songs with { Page = ModPage.Setlists }, AllSongs = Songs with { Page = ModPage.AllSongs }, Characters = Songs with { Page = ModPage.Characters };

    [Fact]
    public void Red_goes_back_one_page()
    {
        Assert.Equal(MenuStep.BackToSetlists, Press(AllSongs, MenuButton.Red));
        Assert.Equal(MenuStep.BackToStart, Press(Setlists, MenuButton.Red));
        Assert.Equal(MenuStep.BackToStart, Press(Songs, MenuButton.Red));
        Assert.Equal(MenuStep.Close, Press(Start, MenuButton.Red));
    }

    [Fact]
    public void Green_plays_a_song_only_among_the_songs_and_only_when_pressed()
    {
        Assert.Equal(MenuStep.PlaySong, Press(Songs, MenuButton.Green));
        Assert.Equal(MenuStep.MoveInSongs, Songs.StepFor(0, MenuButton.Green, MenuPhase.Hold));
        Assert.Equal(MenuStep.Choose, Press(Start, MenuButton.Green));
    }

    [Fact]
    public void Green_plays_a_setlist_or_puts_a_song_in_one_only_when_pressed()
    {
        Assert.Equal(MenuStep.PlaySet, Press(Setlists, MenuButton.Green));
        Assert.Equal(MenuStep.ChangeSet, Press(AllSongs, MenuButton.Green));
        Assert.Equal(MenuStep.MoveInSetlists, Setlists.StepFor(0, MenuButton.Green, MenuPhase.Hold));
        Assert.Equal(MenuStep.MoveInAllSongs, AllSongs.StepFor(0, MenuButton.Green, MenuPhase.Repeat));
        Assert.Equal(MenuStep.MoveInSetlists, Press(Setlists, MenuButton.Yellow));
        Assert.Equal(MenuStep.MoveInAllSongs, Press(AllSongs, MenuButton.Down));
    }

    [Fact]
    public void Green_picks_a_character_and_red_goes_back_as_on_the_other_pages()
    {
        Assert.Equal(MenuStep.PickCharacter, Press(Characters, MenuButton.Green));
        var shop = Songs with { Page = ModPage.Shop };
        Assert.Equal((MenuStep.TakeInShop, MenuStep.MoveInShop, MenuStep.MoveInShop, MenuStep.BackToStart), (Press(shop, MenuButton.Green), shop.StepFor(0, MenuButton.Green, MenuPhase.Repeat), Press(shop, MenuButton.Blue), Press(shop, MenuButton.Red)));
        Assert.Equal(MenuStep.BackToStart, Press(Characters, MenuButton.Red));
        Assert.Equal(MenuStep.GuitarTest, Press(Characters, MenuButton.Start));
        Assert.Equal(MenuStep.MoveInCharacters, Press(Characters, MenuButton.Blue));
        Assert.Equal(MenuStep.MoveInCharacters, Characters.StepFor(0, MenuButton.Green, MenuPhase.Hold));
    }

    [Theory]
    [InlineData(MenuButton.Red)]
    [InlineData(MenuButton.Start)]
    public void Holding_a_button_does_not_press_it_again(MenuButton button)
    {
        Assert.Equal(MenuStep.MoveInSongs, Songs.StepFor(0, button, MenuPhase.Hold));
        Assert.Equal(MenuStep.Choose, Start.StepFor(0, button, MenuPhase.Repeat));
        Assert.Equal(MenuStep.Nothing, (Songs with { GuitarTest = true }).StepFor(0, button, MenuPhase.Hold));
    }

    [Fact]
    public void Other_buttons_move_through_the_page_that_is_open()
    {
        Assert.Equal(MenuStep.MoveInSongs, Press(Songs, MenuButton.Down));
        Assert.Equal(MenuStep.Choose, Press(Start, MenuButton.Down));
    }

    [Fact]
    public void The_guitar_test_can_only_be_closed()
    {
        Assert.Equal(MenuStep.GuitarTest, Press(Songs, MenuButton.Start));
        Assert.Equal(MenuStep.GuitarTest, Press(Start, MenuButton.Start));

        var test = Songs with { GuitarTest = true };
        Assert.Equal(MenuStep.GuitarTest, Press(test, MenuButton.Start));
        Assert.All(new[] { MenuButton.Green, MenuButton.Red, MenuButton.Down }, button => Assert.Equal(MenuStep.Nothing, Press(test, button)));
    }

    [Fact]
    public void Nothing_happens_without_a_page_while_a_song_starts_or_for_a_device_without_a_player()
    {
        Assert.Equal(MenuStep.Nothing, Press(new MenuPage(IsOpen: false, ModPage.Start), MenuButton.Green));
        Assert.Equal(MenuStep.Nothing, Press(Songs with { Starting = true }, MenuButton.Green));
        Assert.Equal(MenuStep.Nothing, Songs.StepFor(-1, MenuButton.Green, MenuPhase.Press));
    }

    private static MenuStep Press(MenuPage page, MenuButton button) => page.StepFor(0, button, MenuPhase.Press);
}

public class GreenGuardTests
{
    [Fact]
    public void Green_does_not_count_until_it_has_been_left_alone_for_a_moment()
    {
        var guard = new GreenGuard();
        Assert.True(guard.Allows(5));

        guard.Raise(100);
        Assert.True(guard.IsUp(100.5));
        Assert.False(guard.Allows(100.5));
        Assert.False(guard.Allows(101)); // still pressing it over and over
        Assert.False(guard.Allows(101.7));
        Assert.False(guard.IsUp(102.6));
        Assert.True(guard.Allows(102.6));
        Assert.True(guard.Allows(102.7));
    }

    [Theory]
    [InlineData(0.1)]
    [InlineData(0.3)]
    [InlineData(0.7)]
    public void Someone_who_taps_on_and_on_is_not_locked_out(double pause)
    {
        var guard = new GreenGuard();
        guard.Raise(100);
        var taps = Enumerable.Range(1, 100).Select(tap => 100 + tap * pause);
        Assert.InRange(taps.First(guard.Allows), 102, 102.7);
    }
}

public class ListStateTests
{
    private readonly ListState _list = new();

    [Fact]
    public void It_opens_by_itself_after_a_song_once_the_menu_is_ready()
    {
        _list.Open();
        _list.Close(); // a song was started
        Assert.False(Update(songIsOn: true, inMenu: false));

        Assert.False(Update(songIsOver: true, gameIsBusy: true));
        Assert.False(Update(gameIsBusy: true));
        Assert.True(Update());
        Assert.False(Update()); // only once
    }

    [Fact]
    public void It_makes_way_for_a_message_from_the_game_and_comes_back()
    {
        _list.Open();
        Assert.False(Update(gameIsBusy: true));
        Assert.False(_list.IsOpen);

        Assert.True(Update());
    }

    [Fact]
    public void It_does_not_come_back_after_the_player_closed_or_opened_it()
    {
        _list.Open();
        _list.Close();
        Assert.False(Update());

        _list.Open();
        Update(gameIsBusy: true);
        _list.Open();
        Assert.False(Update());
        Assert.True(_list.IsOpen);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)] // the game's message was still up when it left the menu
    public void It_does_not_come_back_after_a_song_the_game_started_itself(bool afterMessage)
    {
        _list.Open();
        if (afterMessage) Update(gameIsBusy: true);

        Assert.False(Update(inMenu: false));
        Assert.False(_list.IsOpen);
        Assert.False(Update());
    }

    private bool Update(bool songIsOver = false, bool songIsOn = false, bool inMenu = true, bool gameIsBusy = false) =>
        _list.Update(songIsOver, songIsOn, inMenu, gameIsBusy);
}

public class SongRunTests
{
    private static readonly SongChoice Choice = new(new Song("a", "A", "", 60, 1, 1, 1, 1), Level.Hard, new Venue(8, "Bar"));
    private readonly SongRun _run = new();

    [Fact]
    public void It_lasts_until_the_menu_is_back()
    {
        _run.Start(Choice, 100);
        Assert.Equal(RunChange.None, _run.Update(inMenu: true, loading: true, 101));
        Assert.True(_run.Starting);

        Assert.Equal(RunChange.None, _run.Update(inMenu: false, loading: true, 102));
        Assert.False(_run.Starting);
        Assert.Equal(RunChange.None, _run.Update(inMenu: false, loading: false, 500)); // the song, the results and any restart
        Assert.Same(Choice, _run.Choice);

        Assert.Equal(RunChange.BackInMenu, _run.Update(inMenu: true, loading: true, 501));
        Assert.Null(_run.Choice);
        Assert.Equal(RunChange.None, _run.Update(inMenu: true, loading: false, 502));
    }

    [Fact]
    public void A_song_that_never_leaves_the_menu_is_given_up()
    {
        _run.Start(Choice, 100);
        Assert.Equal(RunChange.None, _run.Update(inMenu: true, loading: false, 104.9));
        Assert.Equal(RunChange.None, _run.Update(inMenu: true, loading: true, 200)); // slow is not failed

        Assert.Equal(RunChange.FailedToStart, _run.Update(inMenu: true, loading: false, 201));
        Assert.Null(_run.Choice);
        Assert.False(_run.Starting);
    }

    [Fact]
    public void A_song_without_protection_is_left_once_and_the_player_hears_why()
    {
        _run.Start(Choice, 100);
        Assert.False(_run.MustLeave(inSong: true, isProtected: false)); // the last song's scene can still be there
        _run.Update(inMenu: false, loading: true, 101);

        Assert.False(_run.MustLeave(inSong: false, isProtected: false)); // not set up yet
        Assert.False(_run.MustLeave(inSong: true, isProtected: true));
        Assert.True(_run.MustLeave(inSong: true, isProtected: false));
        Assert.True(_run.MustLeave(inSong: true, isProtected: false)); // until leaving has worked

        _run.WillEndAs(RunChange.Unprotected);
        Assert.False(_run.MustLeave(inSong: true, isProtected: false));
        Assert.Equal(RunChange.Unprotected, _run.Update(inMenu: true, loading: false, 110));
    }

    [Fact]
    public void A_song_of_the_players_own_is_never_left()
    {
        Assert.False(_run.MustLeave(inSong: true, isProtected: false));

        _run.Start(Choice, 100);
        _run.Update(inMenu: false, loading: true, 101);
        _run.Update(inMenu: true, loading: false, 102);
        Assert.False(_run.MustLeave(inSong: true, isProtected: false));
    }

    [Fact]
    public void A_reason_for_leaving_does_not_carry_over_to_the_next_song()
    {
        _run.Start(Choice, 100);
        _run.Update(inMenu: false, loading: true, 101);
        _run.WillEndAs(RunChange.FailedToStart);
        Assert.False(_run.MustLeave(inSong: true, isProtected: false)); // the game is already leaving
        Assert.Equal(RunChange.FailedToStart, _run.Update(inMenu: true, loading: false, 102));

        _run.Start(Choice, 200);
        _run.Update(inMenu: false, loading: true, 201);
        Assert.Equal(RunChange.BackInMenu, _run.Update(inMenu: true, loading: false, 202));
    }

    [Fact]
    public void Nothing_happens_without_a_song()
    {
        Assert.Equal(RunChange.None, _run.Update(inMenu: false, loading: false, 1000));
        Assert.Equal(RunChange.None, _run.Update(inMenu: true, loading: false, 1001));
    }
}

public class StartCheckTests
{
    private static readonly GameState Ready = new(InMenu: true, Loading: false, DialogOpen: false, Online: false, Players: 1, OnGuitar: true);

    [Fact]
    public void One_guitar_player_in_the_menu_can_start() => Assert.Null(StartCheck.FindProblem(Ready));

    [Fact]
    public void Each_problem_has_its_own_message()
    {
        Assert.Contains("main menu", StartCheck.FindProblem(Ready with { InMenu = false }));
        Assert.Contains("main menu", StartCheck.FindProblem(Ready with { Loading = true }));
        Assert.Contains("message", StartCheck.FindProblem(Ready with { DialogOpen = true }));
        Assert.Contains("online party", StartCheck.FindProblem(Ready with { Online = true }));
        Assert.Contains("join", StartCheck.FindProblem(Ready with { Players = 0, OnGuitar = false }));
        Assert.Contains("one player", StartCheck.FindProblem(Ready with { Players = 2 }));
        Assert.Contains("lead guitar", StartCheck.FindProblem(Ready with { OnGuitar = false }));
    }
}
