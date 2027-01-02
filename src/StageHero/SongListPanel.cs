using RebirthClient.Common;
using RebirthClient.Common.Menu;
using RebirthClient.Common.Menu.Dialogs;
using RebirthClient.Common.Menu.Pages;
using StageHero.Achievements;
using StageHero.Backdrops;
using StageHero.Careers;
using StageHero.Characters;
using StageHero.Options;
using StageHero.Play;
using StageHero.Setlists;
using StageHero.Shop;
using StageHero.Songs;
using StageHero.Updates;
using UnityEngine;
using Object = UnityEngine.Object;

namespace StageHero;

/// <summary>
/// Opens and closes the mod's pages, and passes them the menu buttons while they are open. On the first one, with
/// <see cref="CampaignMenu"/> and <see cref="CampaignMenuView"/>, the player chooses a campaign or the setlists. On the page of
/// a campaign <see cref="SongPicker"/> decides what each button does, and <see cref="SongListView"/> draws it. The setlists
/// are in <see cref="SetlistPages"/>, who plays in a campaign in <see cref="CharacterPicker"/>, the shop in <see cref="ShopKeeper"/>, news about versions in <see cref="UpdatePanel"/>, and the settings in <see cref="OptionsPanel"/>.
/// </summary>
internal sealed class SongListPanel
{
    private readonly SongLibrary _library;
    private readonly SongPlayer _player;
    private readonly SetPlayer _sets = new();
    private readonly Hotkey _key;
    private readonly GuitarPanel _guitarTest;
    private readonly Notice _notice;
    private string? _cheatWarning; // the player knows about this
    private readonly string _saves;
    private readonly Func<BossRules> _rules;
    private readonly ListState _state = new();
    private readonly MenuGate _gate = new();
    private readonly GreenGuard _green = new();
    private readonly MouseShield _shield = new();
    private readonly SongListView _view = new();
    private readonly NoteCard _note = new();
    private readonly CampaignMenuView _menuView = new();
    private readonly MenuEntry _entry = new();
    private readonly StoryPanel _story;
    private readonly MomentPages _moments;
    private readonly CharacterPicker _characters;
    private readonly CharacterView _characterView = new();
    private readonly PreviewStage _previewStage = new();
    private readonly Preview _preview;
    private readonly ShopKeeper _shop;
    private readonly ShopView _shopView = new();
    private readonly LookPicture _lookPicture = new();
    private readonly LookWindow _lookWindow;
    private readonly LookStage _lookStage;
    private readonly GuitarStage _guitarStage;
    private readonly HandStage _handStage = new();
    private readonly LookStills _lookStills;
    private readonly SaleMoment _sale;
    private readonly SetlistView _setlistView = new();
    private readonly SetlistEditorView _editorView = new();
    private readonly Backdrop _backdrop;
    private readonly PageMotion _motion = new();
    private readonly Func<bool> _moves;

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
    private (CareerBook Book, Level Level)? _ended; // the career that the player has just come to the end of
    private bool _isBought; // since the last frame
    private (Career Career, long Second, float Part) _progress;
    private AchievementKeeper? _achievements; // with the careers
    private readonly AchievementView _achievementView = new();

    /// <param name="saves">The folder for the player's progress.</param>
    /// <param name="rules">What the bosses may do to the player now.</param>
    /// <param name="showsScenes">The story is told between the stages.</param>
    /// <param name="pulses">False for looks with a light that does not pulse.</param>
    /// <param name="simpleLooks">Whether the looks do less work for the graphics card, or null to find out.</param>
    /// <param name="moves">False for pictures behind the pages that stand still.</param>
    public SongListPanel(SongLibrary library, SongPlayer player, Hotkey key, GuitarPanel guitarTest, Notice notice, string saves, Func<BossRules> rules, bool showsScenes, bool pulses, bool? simpleLooks, Func<bool> moves)
    {
        _backdrop = new Backdrop(moves);
        _moves = moves;
        _library = library;
        _player = player;
        _key = key;
        _guitarTest = guitarTest;
        _notice = notice;
        _saves = saves;
        _rules = rules;
        _story = new StoryPanel(_green, showsScenes);
        _moments = new MomentPages(_green, pulses);
        _characters = new CharacterPicker(ReadCloset, CharacterReader.NameOf, saves, notice, Plugin.Logger.LogInfo, Plugin.Logger.LogError);
        _preview = new Preview(_previewStage, Plugin.Logger.LogInfo, Plugin.Logger.LogError);
        var guitars = player.ClearPlayersGuitar is null ? Enumerable.Empty<ShopItem>() : ShopGuitars.Ready; // without that, they would never be on stage
        _shop = new ShopKeeper(ShopCatalogue.Kinds, ShopCatalogue.Items.Concat(guitars).ToList(), saves, notice, Plugin.Logger.LogInfo, Plugin.Logger.LogError);
        var arts = new LookArts(pulses, ShopGuitars.Open);
        _lookWindow = new LookWindow(arts.Of, _lookPicture.Show, Plugin.Logger.LogError, ShopCatalogue.Lanes, arts.Forget);
        _lookStage = new LookStage(pulses, simpleLooks);
        _guitarStage = new GuitarStage(pulses, simpleLooks);
        _lookStills = new LookStills(pulses, simpleLooks);
        _sale = new SaleMoment(pulses);
        if (player.Lanes is { } lanes) (lanes.Wears, lanes.HasLivingGuitar) = (() => _shop.Looks, boss => Figures.LivingGuitar.IsThere && (boss is not null || player.Cast?.Pick.Boss is not null || Characters.GuitarOnStage.IsWanted));
        player.WornGuitar = () => _shop.Guitar?.Boss;
        _characters.GuitarFromShop = () => _shop.GuitarName;
        GameHooks.MenuInput = OnMenuInput;
        GameHooks.SongFailed = () =>
        {
            _player.SongFailed();
            _sets.SongFailed();
        };
    }

    public bool IsOpen => _state.IsOpen;

    /// <summary>The small messages about new achievements, or null while there are none yet.</summary>
    public AchievementToasts? Toasts => _achievements?.Toasts;

    /// <summary>Whether the lists make way for the painting now and then. If not, they are always there.</summary>
    public Func<bool> ListsStepBack { get; set; } = () => true;

    /// <summary>What tells the player about a newer version of the mod.</summary>
    public UpdatePanel? Updates { get; set; }

    /// <summary>The page with the settings.</summary>
    public OptionsPanel? Options { get; set; }

    /// <summary>How much darker the player wants the lanes, from 0 to 1, for the window in the options.</summary>
    public Func<float> LaneDarkness { get; set; } = () => 0f;

    /// <summary>The page with the folders of the player's own songs, or null if this version has no careers for them.</summary>
    public IExtraPage? YourSongs { get; set; }

    /// <summary>What plays the sounds of the pages after a big moment.</summary>
    public Action<Audio.MomentEffect>? PlayMoment
    {
        set => _moments.Play = value is null ? null : effect =>
        {
            if (effect != Audio.MomentEffect.Surge || GlobalVariables.Settings.EnableCrowdAudio) value(effect);
        };
    }

    /// <summary>What plays the sound of something that was won or bought, such as <see cref="Audio.StoryEffect.Sold"/>.</summary>
    public Action<Audio.StoryEffect>? PlayReward { get; set; }

    /// <summary>The Id of the song that the player should hear a part of now, or null.</summary>
    public string? SongToHear => !_state.IsOpen ? null : Page switch
    {
        ModPage.Campaign when _story.IsOn => _story.HasMusic(Time.unscaledTimeAsDouble) ? _story.Song?.Id : null,
        ModPage.Campaign when _moments.Run is TrophyPage => null, // it is dark and quiet there
        ModPage.Campaign => Picker.SongToHear?.Id,
        ModPage.AllSongs => _setlists?.SongToHear,
        _ => null,
    };

    /// <summary>The music of the main menu does not fit now, because songs are heard here or because one is about to start.</summary>
    public bool NeedsSilence => _state.IsOpen && Page is ModPage.Campaign or ModPage.AllSongs || SongIsOn;

    /// <summary>The scene of the story that is on the screen, or null.</summary>
    public SceneRun? Scene => IsInSongs ? _story.Run : null;

    public SceneDirection? SceneDirection => _story.Direction;

    private bool IsInSongs => _state.IsOpen && _page == ModPage.Campaign;

    /// <summary>Something else lies on the page of the career, and has the buttons.</summary>
    public bool IsCovered => IsInSongs && (_story.IsOn || _moments.IsOn);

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
        if (setChange == SetChange.Over && _sets.WasWholeShow)
        {
            _achievements?.Happened(Feat.Setlist);
        }

        ForgetSolvedProblem();

        var inMenu = GameScenes.InMenu;
        var gameIsBusy = inMenu && (GlobalVariables.LoadingManager.IsLoading || GameNeedsMenu()); // these are not there yet while the game starts
        var reopen = _state.Update(songIsOver: change != RunChange.None || setChange != SetChange.None, songIsOn: SongIsOn, inMenu, gameIsBusy);
        if (reopen && SongPlayer.HasPlayer) // without one the game is back on the title screen
        {
            Open(goOn: true);
            _green.Raise(now);
        }

        Updates?.Update(isIdle: inMenu && !gameIsBusy && SongPlayer.HasPlayer, SongIsOn || !inMenu);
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
        MovePage(now);
        var greenWorks = !_green.IsUp(now);
        if (_state.IsOpen && _page == ModPage.Setlists) TrySetlists(setlists => Show(setlists, greenWorks, now));
        else HideSetlists();
        if (_state.IsOpen && _page == ModPage.Start) _menuView.Show(_menu!, _pickers, _menu!.Campaign is { } selected ? _characters.OnStage(_allCareers[selected].Campaign) : null, _shop.TipJar, _achievements?.Summary, Updates?.Line, _notice, greenWorks, now);
        else _menuView.Hide();
        if (!_state.IsOpen || _page != ModPage.Updates) Updates?.Hide();
        else if (Updates?.Show(greenWorks, now) != true) GoTo(ModPage.Start, now);
        ShowAchievements(now);
        if (!_state.IsOpen || _page != ModPage.Options) Options?.Hide();
        else if (Options?.Show(_lookStage.Picture, greenWorks, now) != true) GoTo(ModPage.Start, now);
        if (!_state.IsOpen || _page != ModPage.YourSongs) YourSongs?.Hide();
        else if (YourSongs?.Show(greenWorks, now) != true) GoTo(ModPage.Options, now);
        _preview.Update(_state.IsOpen && _page == ModPage.Characters ? _characters.Page : null, now);
        if (_state.IsOpen && _page == ModPage.Characters)
        {
            var next = _characters.Show(_venuesAreOff, (page, hint) => _characterView.Show(page, hint, _shop.GuitarName, _preview.State, _previewStage, _notice, greenWorks, now));
            if (next != ModPage.Characters) GoTo(next, now);
        }

        if (!_state.IsOpen || _page != ModPage.Characters) _characterView.Hide();
        var isForOptions = _state.IsOpen && _page == ModPage.Options && Options is { WantsPicture: true };
        var scene = _state.IsOpen && _page == ModPage.Shop ? _shop.Scene : isForOptions ? _shop.LaneToShow : IsInSongs ? _moments.Scene : null;
        _lookStage.Darkness = isForOptions ? LaneDarkness() : 0f;
        _lookStills.Update(_state.IsOpen && _page == ModPage.Shop ? _shop.Page : null);
        var window = _lookStage.Update(scene, Time.unscaledDeltaTime, _isBought) ? _lookStage.Picture : null;
        _isBought = false;
        var isReal = window != null;
        if (_guitarStage.Update(scene, Time.unscaledDeltaTime)) (isReal, window) = (true, _guitarStage.Picture);
        var isInShop = isReal && _state.IsOpen && _page == ModPage.Shop;
        _handStage.Update(isInShop ? scene : null, isInShop ? _characters.LookFor(Careers.Campaign) : null, _lookStage.Mood, now); // there are no careers yet while the game starts
        Texture? corner = null;
        if (_handStage.Picture is { } hand) (corner, window) = (window, hand);
        _lookWindow.Update(isReal || isForOptions ? null : scene, now); // a painted lane cannot get darker
        if (!_state.IsOpen || _page != ModPage.Shop) _shopView.Hide();
        else if (!_shop.Show((page, money) => _shopView.Show(page, money, _sale, !isReal ? _lookWindow.State : window != null ? LookWindowState.Shown : LookWindowState.Loading, isReal ? window : _lookPicture.Picture, corner, _lookStills, _venuesAreOff, _notice, greenWorks, now)))
        {
            _shopView.Hide();
            GoTo(ModPage.Start, now);
        }

        _story.Update(IsInSongs, now);
        _moments.Update(IsInSongs, isReal ? window : _lookWindow.State == LookWindowState.Shown ? _lookPicture.Picture : null, isPainted: !isReal, now);
        if (IsInSongs && !IsCovered) _view.Show(Picker, _venuesAreOff, _notice, greenWorks, Careers.IsSaved, _shop.TipJar, _characters.Who(Careers.Campaign), _note.Read(Picker.Career.Level, Picker.Slot?.Stage, now), now);
        else _view.Hide();
        ShowBackdrop(now);
    }

    private void ShowAchievements(double now)
    {
        if (_state.IsOpen && _page == ModPage.Achievements && _achievements?.Page is { } page) _achievementView.Show(page, _notice, now);
        else _achievementView.Hide();
    }

    /// <summary>That there are achievements now. Other news goes first. New ones have small messages of their own.</summary>
    private void WelcomeAchievements()
    {
        if (_achievements?.TakeWelcome() is { } text) _notice.ShowLater(text, Tone.Good, 12);
    }

    /// <summary>Lets the painting be seen when a page opens, and when nobody plays.</summary>
    private void MovePage(double now)
    {
        var page = _state.IsOpen && !IsCovered ? Page : (ModPage?)null;
        var painting = page is { } open ? _backdrop.Known(Gallery.For(open, Careers.Campaign.Key)) : null;
        var mayRest = page is not (ModPage.Characters or ModPage.Shop) && _notice.Text == "" && !_note.IsOn && !_guitarTest.Visible; // those two have something else to look at
        _motion.Update(page, _moves() && ListsStepBack() ? painting : null, _backdrop.IsSeen(painting, now), mayRest, now);
        PageParts.Motion = (_motion.Strength, _motion.Away);
        PageParts.Painting = painting;
    }

    /// <summary>The picture behind all of it.</summary>
    private void ShowBackdrop(double now)
    {
        if (!_state.IsOpen) _backdrop.Hide();
        else if (IsInSongs && _story.IsOn) _backdrop.Show(_story.Direction?.Painting, _story.Staging(now), now);
        else if (IsInSongs && _moments.Run is EndingPage)
        {
            var last = Careers.Campaign.Scenes is { } scenes ? SceneDirections.Of(scenes[^1])?.Painting : null;
            var painting = last ?? Gallery.For(Page, Careers.Campaign.Key);
            _backdrop.Show(painting, EndingView.Staging(painting, now), now);
        }
        else
        {
            var painting = Gallery.For(Page, Careers.Campaign.Key);
            _backdrop.Show(painting, PageParts.Staging(painting, Progress(now), now), now);
        }

        if (_state.IsOpen) _backdrop.Expect(ComesNext());
    }

    /// <summary>What the player will most likely see next: the page after the scene, or the campaign they are on.</summary>
    private Painting? ComesNext()
    {
        if (IsInSongs && _story.IsOn) return Gallery.For(ModPage.Campaign, Careers.Campaign.Key);
        return _page == ModPage.Start && _menu?.Campaign is { } selected ? Gallery.For(ModPage.Campaign, _allCareers[selected].Campaign.Key) : null;
    }

    /// <summary>How far the player is in the campaign, from 0 to 1. The signal in its picture grows with it.</summary>
    private float Progress(double now)
    {
        var career = Picker.Career;
        if (_progress.Career != career || _progress.Second != (long)now) _progress = (career, (long)now, career.Slots.Count(career.IsDone) / (float)Math.Max(1, career.Slots.Count()));
        return _progress.Part;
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
        _achievementView.Hide();
        Updates?.Hide();
        Options?.Hide();
        YourSongs?.Hide();
        YourSongs?.Leave();
        _lookPicture.Release();
        _lookStage.Release();
        _guitarStage.Release();
        _handStage.Release();
        _lookStills.Release();
        _preview.Release();
        _story.Forget();
        _moments.Forget();
        _backdrop.Hide();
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
            _achievements = new AchievementKeeper(_saves, AchievementsFor(_allCareers), () => _allCareers, () => _shop.Record, Plugin.Logger.LogError);
            _achievements.Open();
            _menu = new CampaignMenu(_allCareers.Count) { HasOwnSongs = YourSongs is not null };
            _player.SongEnded = (choice, end) => // the campaign cannot change during a song
            {
                Careers.CrowdPays = _shop.TipJar is not null;
                var feats = Feats.Of(Careers, choice.Song, choice.Level, end);
                var moment = _shop.SongEnded(SongVerdict.For(Careers, choice.Song, choice.Level, end), Careers);
                if (moment is { EndsCareer: true }) _ended = (Careers, choice.Level);
                _achievements?.SongEnded(moment, feats, SongPlayed.Of(Careers, choice.Song, choice.Level, end?.Numbers ?? default));
                return moment;
            };
            _player.SongFailedAt = (choice, part) => _achievements?.SongFailed(SongPlayed.Of(Careers, choice.Song, choice.Level, default, part));
            _player.BattleLost = choice => Careers.BattleLost(choice.Song, choice.Level);
            _player.BossMet = choice => Careers.BossMet(choice.Song, choice.Level);
        }

        if (_player.Casting is not null) _characters.Refresh(); // the player may have unlocked someone since, or beaten a boss
        if (problem is not null) _notice.ShowFirst(problem, Tone.Problem, 12); // the shop says some things only once

        if (!goOn)
        {
            WelcomeAchievements();
            _page = ModPage.Start;
            _story.Forget();
            _moments.Forget();
        }

        _setlists?.ForgetHeldButtons();
        _characters.ForgetHeldButtons();
        Options?.ForgetHeldButtons();
        _venuesAreOff = SongPlayer.VenuesAreOff;
        _state.Open();
        if (_page == ModPage.Campaign) ShowCampaign(); // with the news, and what there is to say after that
        else TellCheats();
    }

    private static IReadOnlyList<Achievement> AchievementsFor(IEnumerable<CareerBook> careers)
    {
#if GUITAR_HERO
        return AchievementList.ForAll.Concat(careers.SelectMany(career => GhAchievements.Of(career.Campaign.Key))).ToList();
#else
        return AchievementList.ForAll;
#endif
    }

    /// <summary>Says so once when a cheat keeps songs from counting, and again after that has changed. No Fail can be turned on in the middle of a song.</summary>
    private void TellCheats()
    {
        var warning = Cheats.Warning(NoFail.IsOn, _player.WantedCheats());
        if (warning != _cheatWarning && warning is not null) _notice.ShowLater(warning, Tone.Plain, 12);
        _cheatWarning = warning;
    }

    private Closet ReadCloset() => CharacterReader.Read() with { Bosses = CanPlayAsBoss ? _allCareers.SelectMany(career => career.Bosses).ToList() : Array.Empty<StageBoss>() };

    private bool CanPlayAsBoss => _player.ClearPlayersBoss is not null;

    private void Add(Campaign campaign, IReadOnlyList<Songs.Song> songs)
    {
        var careers = new CareerBook(campaign, songs, campaign.FileIn(_saves), Plugin.Logger.LogError);
        careers.Use(_rules());
        _pickers.Add(new SongPicker(careers, SongPlayer.Venues(), SongPlayer.PlayersLevel()));
        _allCareers.Add(careers);
    }

    /// <summary>The player has changed what the bosses may do, or whether they want to see the story.</summary>
    public void OptionsChanged(bool rules, bool showsScenes)
    {
        _story.TellsByItself = showsScenes;
        if (!rules) return;
        foreach (var careers in _allCareers) careers.Use(_rules());
        foreach (var picker in _pickers) picker.Refresh();
    }

    private void ShowCampaign()
    {
        _page = ModPage.Campaign;
        Picker.ForgetHeldButtons();
        if (!_moments.IsOn) _story.Tell(Careers, Picker.Career.Level, Time.unscaledTimeAsDouble, ShowTrophies, Picker.Slot);
    }

    /// <summary>After the scene comes what the boss has left. One page is enough, however many there are.</summary>
    private void ShowTrophies()
    {
        var now = Time.unscaledTimeAsDouble;
        var canPlay = CanPlayAsBoss && _characters.Works;
        _moments.Show(() => _shop.NewTrophies is { } trophies ? TrophyPage.For(trophies, canPlay, now) : null, now, withGreen =>
        {
            if (_shop.NewTrophies is { } seen) _shop.TrophiesSeen(withGreen && seen.All.Count == 1 ? seen.All[0].Best : null);
            ShowEnding(_ended is { } ended && ended.Book == Careers ? ended.Level : null, ShowNews);
        });
    }

    /// <summary>The last page of a career.</summary>
    /// <param name="level">On which difficulty, or null if none has just ended.</param>
    private void ShowEnding(Level? level, Action afterwards)
    {
        var now = Time.unscaledTimeAsDouble;
        _moments.Show(() => level is { } ended ? new EndingPage(TourNumbers.Of(Careers, ended, _shop.EverEarned), now) : null, now, _ =>
        {
            _ended = null;
            Picker.ForgetHeldButtons(); // the page does not hear about those that are let go meanwhile
            afterwards();
        });
    }

    private void Close()
    {
        _story.Close();
        _moments.Forget();
        _characters.Close();
        YourSongs?.Leave();
        _shop.Leave();
        _state.Close();
        _notice.Forget(); // it would go on over the game's own pages
        _note.Clear();
        _entry.Select();
    }

    /// <summary>Tells the player what their last song led to, and goes to what it opened.</summary>
    private void ShowNews()
    {
        if (Careers.TakeNews() is not { } news)
        {
            // Other news goes first. This one waits until there is none.
            if (_notice.Text == "" && _shop.TakeWithinReach() is { } text) _notice.Show(text, Tone.Good, 8);
            WelcomeAchievements();
            TellCheats();
            return;
        }

        _notice.Show(news.NewBoss is { } boss && CanPlayAsBoss && _characters.Works ? CharacterTexts.WithNewBoss(news.Text, boss) : news.Text, news.Tone, 20);
        if (news.Next is { } slot) Picker.Select(slot);
        if (news.Note is { } note) _note.Put(note);
        WelcomeAchievements();
        TellCheats();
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
        if (phase is MenuPhase.Press or MenuPhase.Repeat) _motion.Touch(isPress: phase == MenuPhase.Press);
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

        if (IsInSongs && _moments.IsOn && step is not (MenuStep.Nothing or MenuStep.GuitarTest))
        {
            if (!_moments.Press(button, phase, Time.unscaledTimeAsDouble)) return true;
            if (button == MenuButton.Red) Sounds?.PlayBackSound();
            else Sounds?.PlaySubmitSound();
            return true;
        }

        if (_story.IsSecondTap(button, phase, Time.unscaledTimeAsDouble) || _moments.IsSecondTap(button, phase, Time.unscaledTimeAsDouble)) return true;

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
                var back = _page == ModPage.YourSongs ? ModPage.Options : _characters.Close();
                YourSongs?.Leave();
                _shop.Leave();
                _achievements?.Leave();
                _notice.Clear(); // it was about the page that was open
                _note.Clear();
                GoBackTo(back, Time.unscaledTimeAsDouble);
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
            case MenuStep.TakeInUpdates:
                if (!_green.Allows(Time.unscaledTimeAsDouble)) break;
                Sounds?.PlaySubmitSound();
                GoTo(Updates?.Take() ?? ModPage.Start, Time.unscaledTimeAsDouble); // a second tap must not open the browser twice
                break;
            case MenuStep.MoveInUpdates:
                if (Updates?.Press(button, phase) == true) Sounds?.PlayNavigateSound();
                break;
            case MenuStep.TakeInOptions:
                if (!_green.Allows(Time.unscaledTimeAsDouble)) break;
                if (Options is { OpensPage: true } && YourSongs is not null)
                {
                    Sounds?.PlaySubmitSound();
                    YourSongs.Enter();
                    GoTo(ModPage.YourSongs, Time.unscaledTimeAsDouble);
                }
                else if (Options?.Take() == true) Sounds?.PlaySubmitSound();
                else Sounds?.PlayErrorSound();
                break;
            case MenuStep.MoveInOptions:
                if (Options?.Press(button, phase) == true) Sounds?.PlayNavigateSound();
                break;
            case MenuStep.MoveInAchievements:
                if (_achievements?.Page?.Press(button, phase) == true) Sounds?.PlayNavigateSound();
                break;
            case MenuStep.TakeInYourSongs:
                if (!_green.Allows(Time.unscaledTimeAsDouble)) break;
                if (YourSongs?.Take() == true) Sounds?.PlaySubmitSound();
                else Sounds?.PlayErrorSound();
                break;
            case MenuStep.MoveInYourSongs:
                if (YourSongs?.Press(button, phase) == true) Sounds?.PlayNavigateSound();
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

        if (Picker.AsksForCharacter(button, phase))
        {
            if (_characters.Works)
            {
                Sounds?.PlaySubmitSound();
                GoTo(_characters.Change(Careers.Campaign, ModPage.Campaign), Time.unscaledTimeAsDouble);
            }
            else Sounds?.PlayErrorSound();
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
        // The last stage ends with the numbers of the tour, also when the player reads all of it again.
        var isEnd = (Careers.Campaign.Scenes is null || slot.Stage == Picker.Career.Stages.Count) && TourNumbers.IsComplete(Picker.Career);
        var level = Picker.Career.Level;
        Action? afterwards = isEnd ? () => ShowEnding(level, () => { }) : null;
        if (_story.TellAgain(Picker.Career, slot, Time.unscaledTimeAsDouble, afterwards))
        {
            Sounds?.PlaySubmitSound();
            Picker.ForgetHeldButtons(); // the page does not hear about those that are let go during a scene
            _notice.Clear();
        }
        else if (isEnd)
        {
            Sounds?.PlaySubmitSound();
            _notice.Clear();
            afterwards!();
        }
        else
        {
            Sounds?.PlayErrorSound();
            if (_story.HasFailed) _notice.Show("The story does not work now. See BepInEx\\LogOutput.log.", Tone.Problem);
            else _notice.Show("Nothing to read here yet. It has not happened.", Tone.Plain);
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
        Options?.ForgetHeldButtons();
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

            if (_menu.IsOnAchievements)
            {
                if (_achievements?.Enter() == true) GoTo(ModPage.Achievements, now);
                else _notice.Show("The achievements do not work now. See BepInEx\\LogOutput.log.", Tone.Problem);
                _achievements?.TakeWelcome(); // the page has it
                return;
            }

            if (_menu.IsOnOptions)
            {
                GoTo(ModPage.Options, now); // which goes back by itself if it does not work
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
            GoTo(_characters.Change(Careers.Campaign, ModPage.Start), now);
            return;
        }

        if (button == MenuButton.Orange && phase == MenuPhase.Press && Updates?.Enter() == true)
        {
            Sounds?.PlaySubmitSound();
            GoTo(ModPage.Updates, now);
            return;
        }

        var before = _menu!.Selected;
        _menu.Press(button, phase);
        if (before != _menu.Selected) Sounds?.PlayNavigateSound();
    }

    private void TakeInShop(double now)
    {
        if (!_green.Allows(now)) return;
        var (item, money) = (_shop.Page?.Item, _shop.Money);
        var step = _shop.Take();
        if (step == ShopStep.Nothing) Sounds?.PlayErrorSound();
        else if (step == ShopStep.Bought && PlayReward is { } play) play(Audio.StoryEffect.Sold);
        else Sounds?.PlaySubmitSound();
        _isBought = step == ShopStep.Bought;
        if (_isBought)
        {
            _sale.Begin(item!.Id, money, now);
            _achievements?.Happened(after: SaleMoment.Counts);
        }
        else if (step != ShopStep.Asked) _sale.End();
        if (step != ShopStep.Nothing) _green.Raise(now); // a second tap must not buy anything, or take off what was just put on
    }

    private void GoTo(ModPage page, double now)
    {
        if (page == ModPage.Campaign) ShowCampaign();
        else _page = page;
        if (page == ModPage.Options) Options?.ForgetHeldButtons(); // it does not hear about those that are let go on another page
        _green.Raise(now); // a second tap must not pick someone or start a song
    }

    private void GoBackTo(ModPage page, double now)
    {
        if (page == ModPage.Start) _page = page;
        else GoTo(page, now);
    }

    private void Play(double now)
    {
        if (!_green.Allows(now)) return;
        if (Picker.TrySkip())
        {
            Sounds?.PlaySubmitSound();
            _achievements?.Happened();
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
        _story.Tell(Careers, choice.Level, now, () => Start(choice), Picker.Slot, choice.Song); // on a difficulty that the player has only just chosen
    }

    private void Start(SongChoice choice)
    {
        if (HasProblem()) return; // it may have come up during a scene
        _note.Clear();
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
