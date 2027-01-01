using BepInEx;
using FMOD;
using RebirthClient.Common.Audio;
using StageHero.Careers;
using StageHero.Play;

namespace StageHero.Audio;

/// <summary>
/// Plays the sounds of the big moments. The files are written on another thread when the game starts, and follow the volume in its
/// settings. If something is wrong with them, they are off and nothing else is.
/// </summary>
internal sealed class MomentSound
{
    private static readonly string Folder = Path.Combine(Paths.CachePath, "StageHero", "Moments");

    private static readonly MomentEffect[] All = Enum.GetValues<MomentEffect>();

    private readonly Dictionary<MomentEffect, Sound> _sounds = new();
    private readonly Task _files = Task.Run(WriteFiles);
    private readonly Heartbeat _heart = new();
    private EndMoment? _end;
    private double _endAge;
    private bool _isOff;

    /// <summary>Call this every frame. The heart only beats while a battle goes on, because the time of the song stands still in a pause.</summary>
    public void Update(SongPlayer player, double now)
    {
        if (!_isOff && _files.IsCompleted && _sounds.Count < All.Length) Try(() => Load(All.First(effect => !_sounds.ContainsKey(effect)))); // one in each frame, long before a song needs it
        PlayEnd(player.Active && GameScenes.InSong && player.Finale.IsShowing(now) ? player.Finale.Moment : null, player.Finale.Age(now));
        var battle = player.Active && GameScenes.InSong && !player.IsPaused && player.Guitars.Battle is { Result: DuelResult.None, SecondsLeft: not null } on ? on : null;
        if (battle is null && player.Active && player.IsPaused) return; // it is the same one after that
        if (_heart.IsDue(battle, battle?.SecondsLeft ?? 0)) Play(MomentEffect.Heartbeat);
    }

    /// <summary>Each star lands with a hit, the fifth with a bigger one, then the sign of a full combo, and the tips fall into the jar.</summary>
    private void PlayEnd(EndMoment? moment, double age)
    {
        if (!ReferenceEquals(moment, _end)) (_end, _endAge) = (moment, 0);
        if (moment is null) return;
        foreach (var cue in EndSteps.Between(moment, _endAge, age))
        {
            if (cue.Kind == EndCueKind.Tips) Play(MomentEffect.Coins);
            else if (cue.Kind == EndCueKind.FullCombo) Play(MomentEffect.LastStar, pitch: 1.26f); // the same hit as for the fifth star, a bit higher
            else if (cue.Number == EndSteps.MostStars - 1) Play(MomentEffect.LastStar);
            else Play(MomentEffect.Star);
        }

        _endAge = Math.Max(_endAge, age);
    }

    /// <param name="pitch">1 is as it was made.</param>
    public void Play(MomentEffect effect, float volume = 1f, float pitch = 1f)
    {
        if (_isOff || !_files.IsCompleted) return;
        Try(() =>
        {
            Check(AudioManager.CoreApi.playSound(Load(effect), AudioManager.MasterChannelGroup, true, out var channel)); // that group follows the game's volume setting
            channel.setVolume(volume);
            channel.setPitch(pitch);
            channel.setPaused(false);
        });
    }

    private Sound Load(MomentEffect effect)
    {
        if (_sounds.TryGetValue(effect, out var sound)) return sound;
        _files.GetAwaiter().GetResult(); // throws what went wrong with the files
        Check(AudioManager.CoreApi.createSound(FileOf(effect), MODE._2D | MODE.CREATESAMPLE, out sound));
        return _sounds[effect] = sound;
    }

    private void Try(Action action)
    {
        try { action(); }
        catch (Exception error)
        {
            _isOff = true;
            Plugin.Logger.LogWarning($"Stage Hero cannot play the sounds of its big moments. {error}");
        }
    }

    private static void WriteFiles()
    {
        Directory.CreateDirectory(Folder);
        foreach (var effect in All)
        {
            if (StoryEffects.Of(effect) is not { } recording) File.WriteAllBytes(FileOf(effect), MomentSynth.Wav(effect));
            else
            {
                using var from = StoryEffects.Open(recording);
                using var to = File.Create(FileOf(effect));
                from.CopyTo(to);
            }
        }
    }

    private static string FileOf(MomentEffect effect) => Path.Combine(Folder, $"{effect}.{(StoryEffects.Of(effect) is null ? "wav" : "ogg")}");

    private static void Check(RESULT result)
    {
        if (result != RESULT.OK) throw new InvalidOperationException($"{result}");
    }
}
