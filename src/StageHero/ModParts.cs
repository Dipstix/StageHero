using StageHero.Achievements;
using StageHero.Audio;
using StageHero.Careers;
using StageHero.Play;
using StageHero.Songs;
using UnityEngine;

namespace StageHero;

/// <summary>
/// Runs every part of the mod. A part that fails is switched off, so the error is not repeated every frame while someone is
/// playing, and the other parts carry on.
/// </summary>
internal sealed class ModParts
{
    /// <summary>The sound starts with the first picture, so it has most likely failed if it is not there by now.</summary>
    private const double SoundSeconds = 20;
    private const string NoSound = "Stage Tour's sound did not start. This happens now and then, also without mods. Close the game and start it again.";

    private readonly List<Part> _parts = new();
    private readonly Notice _notice;
    private readonly GuitarPanel _guitarTest;
    private readonly Part _message;
    private readonly Part? _tweaks;
    private bool _soundIsFine;
    private bool _needsRestart;

    public ModParts(SongLibrary library, GuitarPanel guitarTest, Notice notice, Tweaks? tweaks)
    {
        _notice = notice;
        _guitarTest = guitarTest;
        var devices = new DeviceLog();
        var export = new SongExport(library);
        Add("check of the game's sound", CheckSound);
        Add("input device log", devices.Update);
        Add("song reader", library.Update);
        Add("song list page", _ => export.Update());
        Add("guitar test", guitarTest.Update, guitarTest.Release);
        _message = new Part("message box", _ => DrawMessage());
        if (tweaks is not null) _tweaks = new Part("steady look of held frets", _ => tweaks.LateUpdate());
    }

    public SongPlayer? Player { get; private set; }

    public SongListPanel? List { get; private set; }

    /// <summary>The careers and everything that belongs to playing a song. Not there if the mod does not fit the game.</summary>
    /// <param name="storySounds">The scenes of the story have sounds of their own.</param>
    /// <param name="pulses">False for lights that do not beat.</param>
    public void AddCareers(SongPlayer player, SongListPanel list, Func<bool> playPreviews, Func<bool> storySounds, bool pulses)
    {
        Player = player;
        List = list;

        var change = RunChange.None;
        var campaignPage = new Part("campaign page", now => list.Update(now, change), DropList);

        // Unlike the other parts this one is never switched off, or it would not notice that its song is over.
        var isBroken = false;
        Add("song player", now =>
        {
            change = RunChange.None;
            try { change = player.Update(now); }
            catch (Exception error)
            {
                if (isBroken) return;
                isBroken = true;
                campaignPage.Fail(new InvalidOperationException("No song can be started, because the song player failed.", error));
            }
        });
        _parts.Add(campaignPage);

        var finale = new FinaleView();
        Add("end of the song", now => finale.Update(player, now), () =>
        {
            player.Finale.TurnOff();
            finale.Hide();
        });

        var intro = new IntroView();
        Add("introduction of a boss", _ => intro.Update(player), intro.Hide);

        // Without the picture of a battle the player would not know what is happening to them.
        var battle = new BattleView();
        Add("picture of the boss battles", now => battle.Update(player, now), () =>
        {
            player.StopBosses();
            battle.Hide();
        });
        var duel = new DuelView(pulses);
        Add("picture of the guitar battles", _ => duel.Update(player), () =>
        {
            player.Guitars.TurnOff();
            duel.Hide();
        });

        var showdown = new ShowdownView(pulses);
        Add("picture of the boss's lane", _ => showdown.Update(player), () =>
        {
            player.Guitars.TurnOff();
            showdown.Hide();
        });

        var failMenu = new FailMenuHelp();
        Add("fail menu after a guitar battle", _ => failMenu.Update(player), failMenu.Hide);

        var moments = new MomentSound();
        list.PlayMoment = effect => moments.Play(effect);
        Add("sound of the big moments", now => moments.Update(player, now));
        var toast = new ToastView();
        Add("messages about new achievements", now => toast.Update(List?.Toasts, List, player, now, () => moments.Play(MomentEffect.Row)), toast.Hide);
        var sound = new StageSound(moments);
        Add("sound", now => sound.Update(player, now));
        var previews = new SongPreviews();
        Add("song previews", now => previews.Update(playPreviews() ? List?.SongToHear : null, playPreviews() && List is { NeedsSilence: true }, now), previews.Release);

        var story = new StorySound();
        list.PlayReward = effect => story.Reward(effect); // also if the scenes are quiet
        Add("sounds of the story", now => story.Update(storySounds() ? List?.Scene : null, List?.SceneDirection, now), story.Release);

        var results = new ResultsLabel();
        Add("name on the results screen", _ => results.Update(player.Active, player.Guitars.Battle));
    }

    /// <summary>Gives a guitar that comes back to the player who had it.</summary>
    public void AddReconnect(Guitar.Reconnect reconnect) => Add("reconnecting of guitars", reconnect.Update, reconnect.TurnOff);

    public void Update()
    {
        var now = Time.unscaledTimeAsDouble;
        foreach (var part in _parts) part.Run(now);
        _message.Run(now); // last, so that it says what the others have just found out
    }

    public void LateUpdate() => _tweaks?.Run(Time.unscaledTimeAsDouble);

    /// <summary>The game is closing.</summary>
    public void Quit()
    {
        try { _guitarTest.Quit(); }
        catch (Exception error) { Plugin.Logger.LogError($"The guitar test could not say what it was still missing. {error}"); }
    }

    /// <summary>
    /// The sound of the game sometimes does not start, with and without mods. Then the game waits for it forever, and all that the
    /// player sees is a loading screen that never ends.
    /// </summary>
    private void CheckSound(double now)
    {
        if (_soundIsFine || now < SoundSeconds) return;
        _soundIsFine = FMODUnity.RuntimeManager.IsInitialized;
        if (_soundIsFine)
        {
            // It was only slow.
            if (_needsRestart && _notice.Text == NoSound) _notice.Clear();
            _needsRestart = false;
            return;
        }
        if (_needsRestart) return;
        _needsRestart = true;
        Plugin.Logger.LogWarning("The sound of the game has not started, so it stays on the loading screen. It has to be started again.");
        _notice.Show(NoSound, Tone.Problem, double.MaxValue);
    }

    private void DrawMessage()
    {
        if (_needsRestart) _notice.Draw();
        else if (List is { IsOpen: true } || !GameScenes.InMenu) _notice.Hide();
        else _notice.Draw(List?.Hint ?? "");
    }

    private void DropList()
    {
        _notice.Show("Stage Hero has stopped working. Restart the game to get it back.", Tone.Problem, 15);
        var list = List;
        List = null;
        list?.Release();
    }

    private void Add(string name, Action<double> update, Action? whenOff = null) => _parts.Add(new Part(name, update, whenOff));

    private sealed class Part
    {
        private readonly string _name;
        private readonly Action<double> _update;
        private readonly Action? _whenOff;
        private bool _isOff;

        public Part(string name, Action<double> update, Action? whenOff = null)
        {
            _name = name;
            _update = update;
            _whenOff = whenOff;
        }

        public void Run(double now)
        {
            if (_isOff) return;
            try { _update(now); }
            catch (Exception error) { Fail(error); }
        }

        public void Fail(Exception error)
        {
            if (_isOff) return;
            _isOff = true;
            Plugin.Logger.LogError($"The {_name} failed and is off until the game is restarted. The rest of Stage Hero carries on. {error}");
            try { _whenOff?.Invoke(); }
            catch (Exception another) { Plugin.Logger.LogError($"The {_name} could not be switched off properly. {another}"); }
        }
    }
}
