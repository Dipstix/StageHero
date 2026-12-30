using BepInEx;
using FMOD;
using RebirthClient.Common;
using RebirthClient.Common.Audio;
using RebirthClient.Venues.Common;
using StageHero.Careers;
using StageHero.Play;
using Object = UnityEngine.Object;

namespace StageHero.Audio;

/// <summary>
/// Plays the sounds of the mod on stage. The hits, the static, the bell, the whistle and the attacks are our own. The crowd is the game's, in the
/// size of the venue, and stays quiet if the player has turned it off in the settings.
/// </summary>
internal sealed class StageSound
{
    private static readonly string Folder = Path.Combine(Paths.CachePath, "StageHero");

    private readonly MomentSound _moments;
    private readonly Dictionary<Effect, Sound> _sounds = new();
    private readonly Task _files = Task.Run(WriteFiles); // it takes a moment, and the first one is needed in the middle of a song
    private bool _ownSoundsAreOff;
    private EndMoment? _moment;
    private string? _title;
    private Cue? _cue;
    private Call? _call;
    private Shot? _shot;
    private double _introAge;

    /// <param name="moments">Has the sounds of the last seconds of a battle.</param>
    public StageSound(MomentSound moments) => _moments = moments;

    public void Update(SongPlayer player, double now)
    {
        var onStage = player.Active && GameScenes.InSong;
        if (Changed(ref _moment, onStage && player.Finale.IsShowing(now) ? player.Finale.Moment : null) is { } moment) Play(moment);

        PlayIntro(player);
        var turn = onStage ? player.Battle?.Turn : null;
        if (Changed(ref _title, turn?.Announcement?.Title) is not null) PlayOfGame("event:/Gameplay/TourPowers/Gameplay_Power_DebuffApplied");
        var cue = turn?.Alert?.Cue;
        if (cue != _cue && cue is { } happens) Play(happens);
        _cue = cue;
        if (Changed(ref _call, onStage ? player.Guitars.Battle?.Call : null) is { Sound: not CallSound.None } call) PlayCall(call);
        if (Changed(ref _shot, onStage ? player.Guitars.Battle?.LastShot : null) is { } shot)
        {
            if (shot.Attack is { } attack) Play(Synth.Of(attack));
            if (shot.ByPlayer) PlayCrowd("Cheer");
        }
    }

    /// <summary>The new value if it is another one than last time, or else null.</summary>
    private static T? Changed<T>(ref T? last, T? value) where T : class
    {
        if (Equals(last, value)) return null;
        last = value;
        return value;
    }

    /// <summary>The name of the boss lands with a hit, and what they do comes with the sound that it has in the battle.</summary>
    private void PlayIntro(SongPlayer player)
    {
        var age = player.IntroAge is { } now ? Math.Max(_introAge, now) : 0; // a pause goes back a little, and what was heard is not heard again
        if (Passes(BossIntro.NameAt))
        {
            Play(Effect.Hit);
            PlayCrowd("Cheer");
        }

        if (Passes(BossIntro.RuleAt))
        {
            if (player.Intro.Card?.Trick switch { Trick.LightsOut or Trick.Silence => Effect.PowerCut, Trick.LastCall => Effect.Bell, Trick.AllStrums or Trick.Overtime => Effect.Whistle, _ => (Effect?)null } is { } effect) Play(effect);
            else PlayOfGame("event:/Gameplay/TourPowers/Gameplay_Power_DebuffApplied");
        }

        _introAge = age;

        bool Passes(double moment) => _introAge < moment && age >= moment;
    }

    /// <summary>Good news in a guitar battle cheers the crowd. Death Drain has a sound of its own, and other bad news sounds like trouble.</summary>
    private void PlayCall(Call call)
    {
        if (call.Sound == CallSound.Loaded) _moments.Play(MomentEffect.Loaded);
        else if (call.Sound == CallSound.LastCall)
        {
            // Whoever leads: now everybody is on their feet.
            _moments.Play(MomentEffect.LastCall);
            if (GlobalVariables.Settings.EnableCrowdAudio) _moments.Play(MomentEffect.Surge);
            PlayCrowd("Cheer");
        }
        else if (call.IsGood) PlayCrowd("Cheer");
        else if (call.Sound == CallSound.Crowd) PlayCrowd("Boo");
        else if (call.Sound == CallSound.DeathDrain) Play(Synth.Of(Attack.DeathDrain));
        else PlayOfGame("event:/Gameplay/TourPowers/Gameplay_Power_DebuffApplied");
    }

    private void Play(EndMoment moment)
    {
        Play(!moment.Passed ? Effect.SignalLost : moment.Size switch { MomentSize.Career => Effect.CareerHit, MomentSize.Boss => Effect.BossHit, _ => Effect.Hit });
        if (moment.IsBossWin || moment.Size == MomentSize.Career) PlayOfGame("event:/Env/Crowd/Env_Pyro_Fireworks");
        PlayCrowd(moment.Passed ? "Cheer" : "Boo");
    }

    private void Play(Cue cue)
    {
        switch (cue)
        {
            case Cue.LightsOut or Cue.PowerLost or Cue.Silence: Play(Effect.PowerCut); break;
            case Cue.Bell: Play(Effect.Bell); break;
            case Cue.Overtime: Play(Effect.Whistle); break;
            case Cue.PaidAgain: PlayCrowd("Boo"); break;
            default: PlayCrowd("Cheer"); break;
        }
    }

    private void Play(Effect effect)
    {
        if (_ownSoundsAreOff) return;
        try
        {
            if (!_files.IsCompleted) return;
            _files.GetAwaiter().GetResult(); // throws what went wrong with the files

            var system = AudioManager.CoreApi;
            if (!_sounds.TryGetValue(effect, out var sound))
            {
                Check(system.createSound(FileOf(effect), MODE._2D | MODE.CREATESAMPLE, out sound));
                _sounds[effect] = sound;
            }

            Check(system.playSound(sound, AudioManager.MasterChannelGroup, false, out _)); // that group follows the game's volume setting
        }
        catch (Exception error)
        {
            _ownSoundsAreOff = true;
            Plugin.Logger.LogWarning($"Stage Hero cannot play its own sounds, only the crowd. {error}");
        }
    }

    private static void PlayCrowd(string mood)
    {
        if (!GlobalVariables.Settings.EnableCrowdAudio) return;
        var crowd = Object.FindAnyObjectByType<ReactiveCrowdAudio>(); // not there if the player has turned the venues off
        PlayOfGame($"event:/Env/Crowd/Crowd_{(crowd != null ? crowd._venueSize.ToString() : "Medium")}_{mood}");
    }

    private static void PlayOfGame(string sound) => FMODUnity.RuntimeManager.PlayOneShot(sound);

    private static void WriteFiles()
    {
        Directory.CreateDirectory(Folder);
        foreach (var effect in Enum.GetValues<Effect>()) File.WriteAllBytes(FileOf(effect), Synth.Wav(effect));
    }

    private static string FileOf(Effect effect) => Path.Combine(Folder, $"{effect}.wav");

    private static void Check(RESULT result)
    {
        if (result != RESULT.OK) throw new InvalidOperationException($"{result}");
    }
}
