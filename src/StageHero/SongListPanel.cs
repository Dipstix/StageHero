using RebirthClient.Common;
using RebirthClient.Common.Menu;
using RebirthClient.Common.Menu.Dialogs;
using RebirthClient.Common.Menu.Pages;
using StageHero.Careers;
using StageHero.Characters;
using StageHero.Play;
using StageHero.Setlists;
using StageHero.Shop;
using StageHero.Songs;
using UnityEngine;
using Object = UnityEngine.Object;

namespace StageHero;

/// <summary>
/// Opens and closes the mod's pages, and passes them the menu buttons while they are open. On the first one, with
/// <see cref="CampaignMenu"/> and <see cref="CampaignMenuView"/>, the player chooses a campaign or the setlists. On the page of
/// a campaign <see cref="SongPicker"/> decides what each button does, and <see cref="SongListView"/> draws it. The setlists
/// are in <see cref="SetlistPages"/>, who plays in a campaign in <see cref="CharacterPicker"/>, and the shop in <see cref="ShopKeeper"/>.
/// </summary>
internal sealed class SongListPanel
{
    private readonly SongLibrary _library;
    private readonly SongPlayer _player;
    private readonly SetPlayer _sets = new();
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
    private readonly CharacterPicker _characters;
    private readonly CharacterView _characterView = new();
    private readonly PreviewStage _previewStage = new();
    private readonly Preview _preview;
    private readonly ShopKeeper _shop;
    private readonly ShopView _shopView = new();
    private readonly LookPicture _lookPicture = new();
    private readonly LookWindow _lookWindow;
    private readonly SetlistView _setlistView = new();
    private readonly SetlistEditorView _editorView = new();

    private readonly List<CareerBook> _allCareers = new();
    private readonly List<SongPicker> _pickers = new();
    private CampaignMenu? _menu; // null until the page is opened for the first time
    private SetlistPages? _setlists; // null until they are opened, and for good if they have failed
    private bool _setlistsFailed;
    private ModPage _page;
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
    /// <param name="pulses">False for looks with a light that does not pulse.</param>
    public SongListPanel(SongLibrary library, SongPlayer player, Hotkey key, GuitarPanel guitarTest, Notice notice, string saves, bool keepsNotes, bool showsScenes, bool pulses)
    {
        _library = library;
        _player = player;
        _key = key;
        _guitarTest = guitarTest;
        _notice = notice;
        _saves = saves;
        _keepsNotes = keepsNotes;
        _story = new StoryPanel(_green, showsScenes);
        _characters = new CharacterPicker(ReadCloset, CharacterReader.NameOf, saves, notice, Plugin.Logger.LogInfo, Plugin.Logger.LogError);
        _preview = new Preview(_previewStage, Plugin.Logger.LogInfo, Plugin.Logger.LogError);
        var guitars = player.ClearPlayersGuitar is null ? Enumerable.Empty<ShopItem>() : ShopGuitars.Ready; // without that, they would never be on stage
        _shop = new ShopKeeper(ShopCatalogue.Kinds, ShopCatalogue.Items.Concat(guitars).ToList(), saves, notice, Plugin.Logger.LogInfo, Plugin.Logger.LogError);
        var arts = new LookArts(pulses, ShopGuitars.Open);
        _lookWindow = new LookWindow(arts.Of, _lookPicture.Show, Plugin.Logger.LogError, ShopCatalogue.Lanes, arts.Forget);
        if (player.Lanes is { } lanes) lanes.Wears = () => _shop.Looks;
        player.WornGuitar = () => _shop.Guitar?.Boss;
        _characters.GuitarFromShop = () => _shop.Guitar?.Name;
        GameHooks.MenuInput = OnMenuInput;
        GameHooks.SongFailed = () =>
        {
            _player.SongFailed();
            _sets.SongFailed();
        };
    }

    public bool IsOpen => _state.IsOpen;

    /// <summary>The Id of the song that the player should hear a part of now, or null.</summary>
    public string? SongToHear => !_state.IsOpen || _story.IsOn ? null : Page switch { ModPage.Campaign => Picker.SongToHear?.Id, ModPage.AllSongs => _setlists?.SongToHear, _ => null };

    /// <summary>The music of the main menu does not fit now, because the songs are heard here or because one is about to start. It does fit the story.</summary>
    public bool NeedsSilence => _state.IsOpen && !_story.IsOn && Page is ModPage.Campaign or ModPage.AllSongs || SongIsOn;

    private bool IsInSongs => _state.IsOpen && _page == ModPage.Campaign;

    private bool SongIsOn => _player.Active || _sets.Active;

    private bool IsStarting => _player.Starting || _sets.Starting;

    private ModPage Page => _page == ModPage.Setlists ? _setlists!.Page : _page;

    private CareerBook Careers => _allCareers[_campaign];

    private SongPicker Picker => _pickers[_campaign];

    /// <summary>What to tell the player in the main menu, or in any menu if we cannot tell which one that is. Only needed if the item could not be added there.</summary>
    public string Hint => _entry.Failed && _key.Name is { } key && !SongIsOn && GameScenes.InMenu && !GameNeedsMenu() && !_state.IsOpen && (OnMainMenu() || !_wasOnMainMenu) ? $"Press {key} for Stage Hero" : "";

    public void Update(double now, RunChange change)
    {
        if (GameHooks.MenuInputError is { } error) throw new InvalidOperationException("The guitar could not be read.", error);

        var setChange = _sets.Update(now);
        if (change == RunChange.FailedToStart) _notice.Show("Stage Tour could not start that song.", Tone.Problem);
        if (setChange == SetChange.FailedToStart) _notice.Show($"Stage Tour could not start '{_sets.FailedSong}'.", Tone.Problem, 12);
        if (change == RunChange.Unprotected) _notice.Show("Stage Hero left that song, because it would have counted in Stage Tour.", Tone.Problem);
        if (setChange == SetChange.Over && _sets.Summary is { } summary) _notice.Show(summary, Tone.Good);
        ForgetSolvedProblem();

        var inMenu = GameScenes.InMenu;
        var gameIsBusy = inMenu && (GlobalVariables.LoadingManager.IsLoading || GameNeedsMenu()); // these are not there yet while the game starts
        var reopen = _state.Update(songIsOver: change != RunChange.None || setChange != SetChange.None, songIsOn: SongIsOn, inMenu, gameIsBusy);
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
        if (_key.WasPressed && !SongIsOn && inMenu)
        {
            if (_state.IsOpen) Close();
            else Open();
        }

        _shield.Set(_state.IsOpen || IsStarting || TestHasMenu);
        var greenWorks = !_green.IsUp(now);
        if (_state.IsOpen && _page == ModPage.Setlists) TrySetlists(setlists => Show(setlists, greenWorks, now));
        else HideSetlists();
        if (_state.IsOpen && _page == ModPage.Start) _menuView.Show(_menu!, _pickers, _menu!.Campaign is { } selected ? _characters.OnStage(_allCareers[selected].Campaign) : null, _shop.TipJar, _notice, greenWorks, now);
        else _menuView.Hide();
        _preview.Update(_state.IsOpen && _page == ModPage.Characters ? _characters.Page : null, now);
        if (_state.IsOpen && _page == ModPage.Characters)
        {
            var next = _characters.Show(_venuesAreOff, (page, hint) => _characterView.Show(page, hint, _shop.Guitar?.Name, _preview.State, _previewStage, _notice, greenWorks, now));
            if (next != ModPage.Characters) GoTo(next, now);
        }

        if (!_state.IsOpen || _page != ModPage.Characters) _characterView.Hide();
        _lookWindow.Update(_state.IsOpen && _page == ModPage.Shop ? _shop.Scene : null, now);
        if (!_state.IsOpen || _page != ModPage.Shop) _shopView.Hide();
        else if (!_shop.Show((page, money) => _shopView.Show(page, money, _lookWindow.State, _lookPicture.Picture, _venuesAreOff, _notice, greenWorks, now)))
        {
            _shopView.Hide();
            GoTo(ModPage.Start, now);
        }

        _story.Update(IsInSongs, now);
        if (IsInSongs && !_story.IsOn) _view.Show(Picker, _venuesAreOff, _notice, greenWorks, Careers.IsSaved, _shop.TipJar, now);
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
        HideSetlists();
        _characterView.Hide();
        _shopView.Hide();
        _lookPicture.Release();
        _preview.Release();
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
        string? problem = null;
        if (_allCareers.Count == 0)
        {
            Add(Campaign.TheLastSignal, songs);
            problem = _library.AddedProblem;
            foreach (var added in _library.Added)
            {
                try { Add(added.Campaign, added.Songs); }
                catch (Exception error)
                {
                    problem = $"The {added.Campaign.Name} career failed and is off. See BepInEx\\LogOutput.log.";
                    Plugin.Logger.LogError($"The {added.Campaign.Name} career failed and is off. The others carry on. {error}");
                }
            }

            _shop.Open(_allCareers);
            _menu = new CampaignMenu(_allCareers.Count);
            _player.SongEnded = (choice, end) => _shop.SongEnded(Careers.SongEnded(choice.Song, choice.Level, end), Careers); // the campaign cannot change during a song
            _player.BattleLost = choice => Careers.BattleLost(choice.Song, choice.Level);
        }

        if (_player.Casting is not null) _characters.Refresh(); // the player may have unlocked someone since, or beaten a boss
        if (problem is not null) _notice.Show(problem, Tone.Problem, 12);

        if (!goOn)
        {
            _page = ModPage.Start;
            _story.Forget();
        }

        _setlists?.ForgetHeldButtons();
        _characters.ForgetHeldButtons();
        _venuesAreOff = SongPlayer.VenuesAreOff;
        _state.Open();
        if (_page == ModPage.Campaign) ShowCampaign();
    }

    private Closet ReadCloset() => CharacterReader.Read() with { Bosses = CanPlayAsBoss ? _allCareers.SelectMany(career => career.Bosses).ToList() : Array.Empty<StageBoss>() };

    private bool CanPlayAsBoss => _player.ClearPlayersBoss is not null;

    private void Add(Campaign campaign, IReadOnlyList<Songs.Song> songs)
    {
        if (_keepsNotes) campaign = campaign.KeepingNotes();
        var careers = new CareerBook(campaign, songs, campaign.FileIn(_saves), Plugin.Logger.LogError);
        _pickers.Add(new SongPicker(careers, SongPlayer.Venues(), SongPlayer.PlayersLevel()));
        _allCareers.Add(careers);
    }

    private void ShowCampaign()
    {
        _page = ModPage.Campaign;
        Picker.ForgetHeldButtons();
        _story.Tell(Careers, Picker.Career.Level, Time.unscaledTimeAsDouble, ShowNews);
    }

    private void Close()
    {
        _story.Close();
        _characters.Close();
        _shop.Leave();
        _state.Close();
        _notice.Clear(); // it would go on over the game's own pages
        _entry.Select();
    }

    /// <summary>Tells the player what their last song led to, and goes to what it opened.</summary>
    private void ShowNews()
    {
        if (Careers.TakeNews() is not { } news) return;
        _notice.Show(news.NewBoss is { } boss && CanPlayAsBoss && _characters.Works ? CharacterTexts.WithNewBoss(news.Text, boss) : news.Text, news.Tone, 20);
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
        if (!_gate.BelongsToMod(player, button, phase, wasOpen || test || ending || IsStarting)) return false;

        var step = new MenuPage(wasOpen, Page, test, IsStarting).StepFor(player, button, phase);
        if (_story.IsOn && step is not (MenuStep.Nothing or MenuStep.GuitarTest))
        {
            if (!_story.Press(button, phase, Time.unscaledTimeAsDouble)) return true;
            if (button == MenuButton.Red) Sounds?.PlayBackSound();
            else Sounds?.PlaySubmitSound();
            return true;
        }

        if (_story.IsSecondTap(button, phase, Time.unscaledTimeAsDouble)) return true;

        switch (step)
        {
            case MenuStep.GuitarTest:
                ToggleGuitarTest();
                break;
            case MenuStep.Close:
                Sounds?.PlayBackSound();
                Close();
                break;
            case MenuStep.BackToStart:
                Sounds?.PlayBackSound();
                if (_shop.Refuse()) break;
                _characters.Close();
                _shop.Leave();
                _page = ModPage.Start;
                _notice.Clear(); // it was about the page that was open
                break;
            case MenuStep.BackToSetlists:
                Sounds?.PlayBackSound();
                TrySetlists(setlists => setlists.BackToSetlists());
                break;
            case MenuStep.Choose:
                Choose(button, phase, Time.unscaledTimeAsDouble);
                break;
            case MenuStep.PlaySong:
                Play(Time.unscaledTimeAsDouble);
                break;
            case MenuStep.MoveInSongs:
                MoveInSongs(button, phase);
                break;
            case MenuStep.PickCharacter:
                if (!_green.Allows(Time.unscaledTimeAsDouble)) break;
                if (!_characters.CanTake)
                {
                    Sounds?.PlayErrorSound();
                    break;
                }

                Sounds?.PlaySubmitSound();
                GoTo(_characters.Take(), Time.unscaledTimeAsDouble);
                break;
            case MenuStep.MoveInCharacters:
                if (_characters.Press(button, phase)) Sounds?.PlayNavigateSound();
                break;
            case MenuStep.TakeInShop:
                TakeInShop(Time.unscaledTimeAsDouble);
                break;
            case MenuStep.MoveInShop:
                if (_shop.Press(button, phase)) Sounds?.PlayNavigateSound();
                break;
            case MenuStep.PlaySet:
                PlaySet(Time.unscaledTimeAsDouble);
                break;
            case MenuStep.MoveInSetlists:
                TrySetlists(setlists =>
                {
                    if (setlists.Press(button, phase)) Sounds?.PlayNavigateSound();
                    if (setlists.Page == ModPage.AllSongs) _green.Raise(Time.unscaledTimeAsDouble); // a green that was meant for the setlist must not put a song in
                });
                break;
            case MenuStep.ChangeSet:
                if (!_green.Allows(Time.unscaledTimeAsDouble)) break;
                TrySetlists(setlists =>
                {
                    if (setlists.ToggleSong()) Sounds?.PlaySubmitSound();
                    else Sounds?.PlayErrorSound();
                });
                break;
            case MenuStep.MoveInAllSongs:
                TrySetlists(setlists =>
                {
                    if (setlists.PressInAllSongs(button, phase)) Sounds?.PlayNavigateSound();
                });
                break;
        }

        return true;
    }

    private void MoveInSongs(MenuButton button, MenuPhase phase)
    {
        if (Picker.AsksForStory(button, phase) && Picker.Slot is { } slot)
        {
            TellAgain(slot);
            return;
        }

        var before = (Picker.Slot, Picker.Career.Level);
        var venue = Picker.Venue;
        Picker.Press(button, phase);
        var moved = before != (Picker.Slot, Picker.Career.Level);
        if (moved) _notice.Clear(); // it was about another song, and hides why this one is locked
        if (moved || venue != Picker.Venue) Sounds?.PlayNavigateSound();
    }

    private void TellAgain(Slot slot)
    {
        if (_story.TellAgain(Picker.Career, slot.Stage, Time.unscaledTimeAsDouble))
        {
            Sounds?.PlaySubmitSound();
            Picker.ForgetHeldButtons(); // the page does not hear about those that are let go during a scene
            _notice.Clear();
        }
        else
        {
            Sounds?.PlayErrorSound();
            if (_story.HasFailed) _notice.Show("The story does not work now. See BepInEx\\LogOutput.log.", Tone.Problem);
            else _notice.Show("There is no story to read here yet.", Tone.Plain);
        }
    }

    private void ToggleGuitarTest()
    {
        _guitarTest.Toggle(Time.unscaledTimeAsDouble);
        _shop.Refuse();
        // The pages do not hear about those that are let go during the test.
        foreach (var picker in _pickers) picker.ForgetHeldButtons();
        _setlists?.ForgetHeldButtons();
        _characters.ForgetHeldButtons();
    }

    private void Choose(MenuButton button, MenuPhase phase, double now)
    {
        if (button == MenuButton.Green && phase == MenuPhase.Press)
        {
            if (!_green.Allows(now)) return;
            Sounds?.PlaySubmitSound();
            _notice.Clear();
            if (_menu!.IsOnSetlists)
            {
                ShowSetlists();
                _green.Raise(now); // a second tap must not start a song
                return;
            }

            if (_menu.Campaign is not { } chosen)
            {
                if (_shop.Enter(_allCareers)) GoTo(ModPage.Shop, now);
                else _green.Raise(now);
                return;
            }

            _campaign = chosen;
            GoTo(_characters.Enter(Careers.Campaign), now);
            return;
        }

        if (button == MenuButton.Yellow && phase == MenuPhase.Press && _menu!.Campaign is { } campaign && _characters.Works)
        {
            Sounds?.PlaySubmitSound();
            _campaign = campaign;
            GoTo(_characters.Change(Careers.Campaign), now);
            return;
        }

        var before = _menu!.Selected;
        _menu.Press(button, phase);
        if (before != _menu.Selected) Sounds?.PlayNavigateSound();
    }

    private void TakeInShop(double now)
    {
        if (!_green.Allows(now)) return;
        var step = _shop.Take();
        if (step == ShopStep.Nothing) Sounds?.PlayErrorSound();
        else Sounds?.PlaySubmitSound();
        if (step != ShopStep.Nothing) _green.Raise(now); // a second tap must not buy anything, or take off what was just put on
    }

    private void GoTo(ModPage page, double now)
    {
        if (page == ModPage.Campaign) ShowCampaign();
        else _page = page;
        _green.Raise(now); // a second tap must not pick someone or start a song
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
        _story.Tell(Careers, choice.Level, now, () => Start(choice), isBeforeSong: true); // on a difficulty that the player has only just chosen
    }

    private void Start(SongChoice choice)
    {
        if (HasProblem()) return; // it may have come up during a scene
        _shop.SongStarts();
        _player.Start(choice, Time.unscaledTimeAsDouble, _characters.CastFor(Careers.Campaign));
        _state.Close();
    }

    private void ShowSetlists()
    {
        if (_setlists is null && !_setlistsFailed)
        {
            try
            {
                var songs = SongReader.ReadAll();
                _setlists = new SetlistPages(songs, new SetlistBook(songs, _saves, Plugin.Logger.LogError), new RandomSongs(songs, new System.Random()), SongPlayer.PlayersLevel(), _notice);
            }
            catch (Exception error) { DropSetlists(error); }
        }

        TrySetlists(setlists => setlists.Enter(SongPlayer.PlayersLevel()));
        if (_setlists is not null) _page = ModPage.Setlists;
        else _notice.Show("The setlists do not work now. See BepInEx\\LogOutput.log.", Tone.Problem);
    }

    private void PlaySet(double now)
    {
        if (!_green.Allows(now)) return;
        TrySetlists(setlists =>
        {
            if (setlists.Menu.CanPlay && HasProblem()) return;
            if (setlists.TakeSet() is not { } set)
            {
                if (setlists.Page == ModPage.Setlists) Sounds?.PlayErrorSound();
                else
                {
                    Sounds?.PlaySubmitSound();
                    _green.Raise(now); // a second tap must not put a song in the new setlist
                }

                return;
            }

            Sounds?.PlaySubmitSound();
            _notice.Clear();
            _sets.Start(set, now);
            _state.Close();
        });
    }

    private void Show(SetlistPages setlists, bool greenWorks, double now)
    {
        if (setlists.Editor is { } editor)
        {
            _setlistView.Hide();
            _editorView.Show(editor, setlists.IsSaved, _notice, greenWorks, now);
        }
        else
        {
            _editorView.Hide();
            _setlistView.Show(setlists.Menu, _venuesAreOff, _notice, greenWorks, now);
        }
    }

    private void HideSetlists()
    {
        _setlistView.Hide();
        _editorView.Hide();
    }

    /// <summary>The careers go on without the setlists.</summary>
    private void TrySetlists(Action<SetlistPages> action)
    {
        if (_setlists is null) return;
        try { action(_setlists); }
        catch (Exception error) { DropSetlists(error); }
    }

    private void DropSetlists(Exception error)
    {
        _setlists = null;
        _setlistsFailed = true;
        if (_page == ModPage.Setlists) _page = ModPage.Start;
        Plugin.Logger.LogError($"The setlists failed and are off until the game is restarted. The careers carry on. {error}");
        _notice.Show("The setlists do not work now. See BepInEx\\LogOutput.log.", Tone.Problem);
        HideSetlists();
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
