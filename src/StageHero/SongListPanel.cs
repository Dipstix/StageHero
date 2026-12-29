using RebirthClient.Common;
using RebirthClient.Common.Menu;
using RebirthClient.Common.Menu.Dialogs;
using RebirthClient.Common.Menu.Pages;
using StageHero.Careers;
using StageHero.Play;
using StageHero.Songs;
using UnityEngine;
using Object = UnityEngine.Object;

namespace StageHero;

/// <summary>
/// Opens and closes the campaign page, and passes it the menu buttons while it is open. <see cref="SongPicker"/>
/// decides what each button does, and <see cref="SongListView"/> draws it. A player with more than one campaign chooses one
/// first, with <see cref="CampaignMenu"/> and <see cref="CampaignMenuView"/>.
/// </summary>
internal sealed class SongListPanel
{
    private readonly SongLibrary _library;
    private readonly SongPlayer _player;
    private readonly Hotkey _key;
    private readonly GuitarPanel _guitarTest;
    private readonly Notice _notice;
    private readonly string _saves;
    private readonly bool _keepsNotes;
    private readonly ListState _state = new();
    private readonly MenuGate _gate = new();
    private readonly GreenGuard _green = new();
    private readonly MouseShield _shield = new();
    private readonly SongListView _view = new();
    private readonly CampaignMenuView _menuView = new();
    private readonly MenuEntry _entry = new();
    private readonly StoryPanel _story;

    private readonly List<CareerBook> _allCareers = new();
    private readonly List<SongPicker> _pickers = new();
    private CampaignMenu? _menu; // null without a choice
    private bool _isChoosing;
    private int _campaign;
    private DialogManager? _dialogs;
    private PageManager? _pages;
    private MenuSoundEffects? _sounds;
    private bool _venuesAreOff;
    private bool _wasOnMainMenu;
    private string? _problem;

    /// <param name="saves">The folder for the player's progress.</param>
    /// <param name="keepsNotes">The bosses may not change what the player has to play.</param>
    /// <param name="showsScenes">The story is told between the stages.</param>
    public SongListPanel(SongLibrary library, SongPlayer player, Hotkey key, GuitarPanel guitarTest, Notice notice, string saves, bool keepsNotes, bool showsScenes)
    {
        _library = library;
        _player = player;
        _key = key;
        _guitarTest = guitarTest;
        _notice = notice;
        _saves = saves;
        _keepsNotes = keepsNotes;
        _story = new StoryPanel(_green, showsScenes);
        GameHooks.MenuInput = OnMenuInput;
    }

    public bool IsOpen => _state.IsOpen;

    /// <summary>The Id of the song that the player should hear a part of now, or null.</summary>
    public string? SongToHear => IsInSongs && !_story.IsOn ? Picker.SongToHear?.Id : null;

    /// <summary>The music of the main menu does not fit now, because the songs are heard here or because one is about to start. It does fit the story.</summary>
    public bool NeedsSilence => IsInSongs && !_story.IsOn || _player.Active;

    private bool IsInSongs => _state.IsOpen && !_isChoosing;

    private CareerBook Careers => _allCareers[_campaign];

    private SongPicker Picker => _pickers[_campaign];

    /// <summary>What to tell the player in the main menu, or in any menu if we cannot tell which one that is. Only needed if the item could not be added there.</summary>
    public string Hint => _entry.Failed && _key.Name is { } key && !_player.Active && GameScenes.InMenu && !GameNeedsMenu() && !_state.IsOpen && (OnMainMenu() || !_wasOnMainMenu) ? $"Press {key} for Stage Hero" : "";

    public void Update(double now, RunChange change)
    {
        if (GameHooks.MenuInputError is { } error) throw new InvalidOperationException("The guitar could not be read.", error);

        if (change == RunChange.FailedToStart) _notice.Show("Stage Tour could not start that song.", Tone.Problem);
        if (change == RunChange.Unprotected) _notice.Show("Stage Hero left that song, because it would have counted in Stage Tour.", Tone.Problem);
        ForgetSolvedProblem();

        var inMenu = GameScenes.InMenu;
        var gameIsBusy = inMenu && (GlobalVariables.LoadingManager.IsLoading || GameNeedsMenu()); // these are not there yet while the game starts
        var reopen = _state.Update(songIsOver: change != RunChange.None, songIsOn: _player.Active, inMenu, gameIsBusy);
        if (reopen && SongPlayer.HasPlayer) // without one the game is back on the title screen
        {
            Open(goOn: true);
            _green.Raise(now);
        }

        if (OnMainMenu())
        {
            _wasOnMainMenu = true;
            _entry.Update(_library.MenuLine);
        }
        else if (inMenu && !gameIsBusy && SongPlayer.HasPlayer && !_state.IsOpen) _entry.Miss(now);

        if (_entry.TakePress() && !_state.IsOpen) Open();
        if (_key.WasPressed && !_player.Active && inMenu)
        {
            if (_state.IsOpen) Close();
            else Open();
        }

        _shield.Set(_state.IsOpen || _player.Starting || TestHasMenu);
        if (_state.IsOpen && _isChoosing) _menuView.Show(_menu!, _pickers, _notice, greenWorks: !_green.IsUp(now), now);
        else _menuView.Hide();
        _story.Update(IsInSongs, now);
        if (IsInSongs && !_story.IsOn) _view.Show(Picker, _venuesAreOff, _notice, greenWorks: !_green.IsUp(now), Careers.IsSaved, now);
        else _view.Hide();
    }

    /// <summary>In the menus the guitar test gets the buttons to itself, so that trying them does not choose anything.</summary>
    private bool TestHasMenu => _guitarTest.Visible && GameScenes.InMenu;

    /// <summary>Gives the menu back to the game for good.</summary>
    public void Release()
    {
        GameHooks.MenuInput = null;
        _state.Close();
        _shield.Set(false);
        _view.Hide();
        _menuView.Hide();
        _story.Forget();
        _entry.Remove();
    }

    /// <param name="goOn">The player was on a page before, for example to start a song, and goes back to it.</param>
    private void Open(bool goOn = false)
    {
        if (_library.Songs is not { } songs)
        {
            _notice.Show("The songs are not ready. If this stays, look in BepInEx\\LogOutput.log.", Tone.Problem);
            return;
        }

        if (HasProblem()) return;

        if (_allCareers.Count == 0)
        {
            Add(Campaign.TheLastSignal, songs);
            var problem = _library.AddedProblem;
            foreach (var added in _library.Added)
            {
                try { Add(added.Campaign, added.Songs); }
                catch (Exception error)
                {
                    problem = $"The {added.Campaign.Name} career failed and is off. See BepInEx\\LogOutput.log.";
                    Plugin.Logger.LogError($"The {added.Campaign.Name} career failed and is off. The others carry on. {error}");
                }
            }

            if (_allCareers.Count > 1) _menu = new CampaignMenu(_allCareers.Count);
            _player.SongEnded = (choice, end) => Careers.SongEnded(choice.Song, choice.Level, end); // the campaign cannot change during a song
            _player.BattleLost = choice => Careers.BattleLost(choice.Song, choice.Level);
            if (problem is not null) _notice.Show(problem, Tone.Problem, 12);
        }

        if (!goOn)
        {
            _isChoosing = _menu is not null;
            _story.Forget();
        }

        _venuesAreOff = SongPlayer.VenuesAreOff;
        _state.Open();
        if (!_isChoosing) ShowCampaign();
    }

    private void Add(Campaign campaign, IReadOnlyList<Songs.Song> songs)
    {
        if (_keepsNotes) campaign = campaign.KeepingNotes();
        var careers = new CareerBook(campaign, songs, campaign.FileIn(_saves), Plugin.Logger.LogError);
        _pickers.Add(new SongPicker(careers, SongPlayer.Venues(), SongPlayer.PlayersLevel()));
        _allCareers.Add(careers);
    }

    private void ShowCampaign()
    {
        _isChoosing = false;
        Picker.ForgetHeldButtons();
        _story.Tell(Careers, Picker.Career.Level, Time.unscaledTimeAsDouble, ShowNews);
    }

    private void Close()
    {
        _story.Close();
        _state.Close();
        _notice.Clear(); // it would go on over the game's own pages
        _entry.Select();
    }

    /// <summary>Tells the player what their last song led to, and goes to what it opened.</summary>
    private void ShowNews()
    {
        if (Careers.TakeNews() is not { } news) return;
        _notice.Show(news.Text, news.Tone, 20);
        if (news.Next is { } slot) Picker.Select(slot);
    }

    /// <summary>Tells the player if something has to be done before a song can start.</summary>
    private bool HasProblem()
    {
        _problem = StartCheck.FindProblem(SongPlayer.ReadState());
        if (_problem is not null) _notice.Show(_problem, Tone.Plain);
        return _problem is not null;
    }

    /// <summary>"Press green to join" must not stay up after joining, where green would open something.</summary>
    private void ForgetSolvedProblem()
    {
        if (_problem is null) return;
        if (_notice.Text != _problem) _problem = null;
        else if (StartCheck.FindProblem(SongPlayer.ReadState()) != _problem) _notice.Clear();
    }

    /// <summary>The game is asking something, such as to reconnect a guitar.</summary>
    private bool GameNeedsMenu() => GlobalVariables.Input._emergencyInputHandler is not null || DialogIsOpen();

    private bool DialogIsOpen()
    {
        if (_dialogs == null) _dialogs = Object.FindAnyObjectByType<DialogManager>();
        return _dialogs != null && _dialogs.IsDialogOpen;
    }

    private bool OnMenuInput(int player, MenuButton button, MenuPhase phase)
    {
        var wasOpen = _state.IsOpen;
        var test = TestHasMenu;
        var ending = _player.Active && GameScenes.InSong && _player.Finale.GameIsLeaving(Time.unscaledTimeAsDouble); // its fail menu may still be there
        if (!_gate.BelongsToMod(player, button, phase, wasOpen || test || ending || _player.Starting)) return false;

        var step = new MenuPage(wasOpen, test, _player.Starting, ManyCampaigns: _menu is not null, _isChoosing).StepFor(player, button, phase);
        if (_story.IsOn && step is not (MenuStep.Nothing or MenuStep.GuitarTest))
        {
            if (_story.Press(button, phase, Time.unscaledTimeAsDouble)) Sounds?.PlaySubmitSound();
            return true;
        }

        switch (step)
        {
            case MenuStep.GuitarTest:
                ToggleGuitarTest();
                break;
            case MenuStep.Close:
                Sounds?.PlayBackSound();
                Close();
                break;
            case MenuStep.BackToCampaigns:
                Sounds?.PlayBackSound();
                _isChoosing = true;
                _notice.Clear(); // it was about the campaign
                break;
            case MenuStep.ChooseCampaign:
                Choose(button, phase, Time.unscaledTimeAsDouble);
                break;
            case MenuStep.PlaySong:
                Play(Time.unscaledTimeAsDouble);
                break;
            case MenuStep.MoveInSongs:
                MoveInSongs(button, phase);
                break;
        }

        return true;
    }

    private void MoveInSongs(MenuButton button, MenuPhase phase)
    {
        if (Picker.AsksForStory(button, phase) && Picker.Slot is { } slot && _story.TellAgain(Picker.Career, slot.Stage, Time.unscaledTimeAsDouble))
        {
            Sounds?.PlaySubmitSound();
            Picker.ForgetHeldButtons(); // the page does not hear about those that are let go during a scene
            _notice.Clear();
            return;
        }

        var before = (Picker.Slot, Picker.Career.Level);
        var venue = Picker.Venue;
        Picker.Press(button, phase);
        var moved = before != (Picker.Slot, Picker.Career.Level);
        if (moved) _notice.Clear(); // it was about another song, and hides why this one is locked
        if (moved || venue != Picker.Venue) Sounds?.PlayNavigateSound();
    }

    private void ToggleGuitarTest()
    {
        _guitarTest.Toggle(Time.unscaledTimeAsDouble);
        if (_menu is null || !_isChoosing) Picker.ForgetHeldButtons(); // the page does not hear about those that are let go during the test
    }

    private void Choose(MenuButton button, MenuPhase phase, double now)
    {
        if (button == MenuButton.Green && phase == MenuPhase.Press)
        {
            if (!_green.Allows(now)) return;
            Sounds?.PlaySubmitSound();
            _notice.Clear();
            _campaign = _menu!.Selected;
            ShowCampaign();
            _green.Raise(now); // a second tap must not start a song
            return;
        }

        var before = _menu!.Selected;
        _menu.Press(button, phase);
        if (before != _menu.Selected) Sounds?.PlayNavigateSound();
    }

    private void Play(double now)
    {
        if (!_green.Allows(now)) return;
        if (Picker.TrySkip())
        {
            Sounds?.PlaySubmitSound();
            ShowNews();
            _green.Raise(now); // a second tap must not start the encore
            return;
        }

        if (Picker.Choice is not { } choice)
        {
            _notice.Clear(); // to show why the song is locked
            Sounds?.PlayErrorSound();
            return;
        }

        if (HasProblem()) return;
        Sounds?.PlaySubmitSound();
        _notice.Clear(); // or the last song's message would be drawn over this one
        _story.Tell(Careers, choice.Level, now, () => Start(choice)); // on a difficulty that the player has only just chosen
    }

    private void Start(SongChoice choice)
    {
        if (HasProblem()) return; // it may have come up during a scene
        _player.Start(choice, Time.unscaledTimeAsDouble);
        _state.Close();
    }

    /// <summary>The game's own menu sounds, or null while it has none loaded.</summary>
    private MenuSoundEffects? Sounds
    {
        get
        {
            if (_sounds == null) _sounds = Object.FindAnyObjectByType<MenuSoundEffects>();
            return _sounds == null ? null : _sounds;
        }
    }

    private bool OnMainMenu()
    {
        if (!GameScenes.InMenu || GameNeedsMenu()) return false;
        if (_pages == null) _pages = Object.FindAnyObjectByType<PageManager>();
        return _pages != null && _pages.CurrentPageConfig is { name: "MainMenu" };
    }
}
