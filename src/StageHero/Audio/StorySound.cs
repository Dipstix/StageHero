using BepInEx;
using FMOD;
using RebirthClient.Common.Audio;
using StageHero.Backdrops;
using StageHero.Play;

namespace StageHero.Audio;

/// <summary>
/// Plays the sounds of a scene of the story: the place, for as long as the scene is on, and over it what happens in the lines.
/// Rewards can be heard at any time. All follow the volume in the game's settings.
/// </summary>
internal sealed class StorySound
{
    private const double PlaceIn = 1.6, PlaceOut = 0.8, SilenceOut = 0.35, EndOut = 0.45, CountOut = 0.12;

    private static readonly string Folder = Path.Combine(Paths.CachePath, "StageHero", "Story");

    private readonly CueTimer _cues = new();
    private readonly Task _files = Task.Run(WriteFiles);
    private readonly Queue<StoryEffect> _soon = new();
    private readonly Dictionary<StoryEffect, Sound> _sounds = new();
    private readonly Dictionary<StoryEffect, Sound> _rewardSounds = new(); // these stay, because they come without warning
    private readonly List<Playing> _ofScene = new();
    private readonly List<Playing> _rewards = new();
    private SceneDirection? _direction;
    private (StoryEffect Name, Playing Sound)? _place;
    private Playing? _counting;
    private bool _hasNoRewards;
    private bool _isScene;
    private double _last;

    /// <param name="run">The scene that is on, or null.</param>
    public void Update(SceneRun? run, SceneDirection? direction, double now)
    {
        var step = Math.Clamp(now - _last, 0, 0.1);
        _last = now;
        if (_files.IsCompleted && _rewardSounds.Count < StoryEffects.Rewards.Count) Load(StoryEffects.Rewards.First(effect => !_rewardSounds.ContainsKey(effect))); // it takes as long as a frame, so not when one is needed
        if (run is not null)
        {
            if (!_isScene || !ReferenceEquals(direction, _direction)) Begin(direction);
            if (_files.IsCompleted && _soon.TryDequeue(out var next)) Load(next); // one in each frame, so that none is late and no frame takes long
            if (direction is not null) KeepPlace(direction.PlaceAt(run, now)); // first, so that a silence does not take away what begins with it
            _cues.Update(run, direction, now, cue => Play(_ofScene, cue.Sound, cue.Volume, cue.Pitch));
        }
        else if (_isScene) End();

        Update(_ofScene, step);
        Update(_rewards, step);
        if (run is null && _ofScene.Count == 0 && _sounds.Count > 0) Release(_sounds);
    }

    /// <summary>Plays one of <see cref="StoryEffects.Rewards"/>, also when no scene is on.</summary>
    /// <param name="nth">Which one it is of a row, such as the stars after a song. 0 is the first.</param>
    public void Reward(StoryEffect effect, int nth = 0)
    {
        if (_hasNoRewards) return;
        try { Play(_rewards, effect, 1f, StoryEffects.PitchOf(effect, nth)); }
        catch (Exception error) // whatever the player has won or bought must not fail because of it
        {
            _hasNoRewards = true;
            Plugin.Logger.LogWarning($"Stage Hero cannot play the sounds of its rewards. {error}");
        }
    }

    /// <summary>Coins are heard for as long as this is on. Call it every frame, or when it changes.</summary>
    public void Count(bool isOn)
    {
        if (!isOn)
        {
            _counting?.FadeTo(0, CountOut);
            _counting = null;
        }
        else if (_counting is null) _counting = Play(_rewards, StoryEffect.CoinCount, 1f, 1f);
    }

    /// <summary>Also comes when something here has failed.</summary>
    public void Release()
    {
        foreach (var each in _ofScene.Concat(_rewards)) each.Stop();
        _ofScene.Clear();
        _rewards.Clear();
        _counting = null;
        Release(_sounds);
        Release(_rewardSounds);
    }

    private void Begin(SceneDirection? direction)
    {
        End();
        (_isScene, _direction) = (true, direction);
        foreach (var cue in SceneDirections.Always) _soon.Enqueue(cue.Sound);
        if (direction is null) return;
        foreach (var place in direction.Places) _soon.Enqueue(place);
        foreach (var cue in direction.Sounds.OrderBy(cue => cue.Moment)) _soon.Enqueue(cue.Sound);
    }

    /// <summary>All that is still heard of the scene fades, and nothing of it can start any more.</summary>
    private void End()
    {
        _cues.Forget();
        _soon.Clear();
        (_isScene, _direction, _place) = (false, null, null);
        foreach (var each in _ofScene) each.FadeTo(0, EndOut);
    }

    /// <param name="place">Null for silence.</param>
    private void KeepPlace(StoryEffect? place)
    {
        if (_place?.Name == place) return; // also if it is silent already
        _place?.Sound.FadeTo(0, PlaceOut);
        _place = null;
        if (place is null) foreach (var each in _ofScene) each.FadeTo(0, SilenceOut); // whatever still rings would spoil it
        if (place is not { } name || Play(_ofScene, name, 0f, 1f) is not { } sound) return;
        sound.FadeTo(1, PlaceIn);
        _place = (name, sound);
    }

    /// <returns>Null if the files are not there yet, in the first moments of the game.</returns>
    private Playing? Play(List<Playing> list, StoryEffect effect, float volume, float pitch)
    {
        if (!_files.IsCompleted) return null;
        Check(AudioManager.CoreApi.playSound(Load(effect), AudioManager.MasterChannelGroup, true, out var channel)); // that group follows the game's volume setting
        var playing = new Playing(channel, volume, pitch);
        list.Add(playing);
        return playing;
    }

    private Sound Load(StoryEffect effect)
    {
        var sounds = StoryEffects.Rewards.Contains(effect) ? _rewardSounds : _sounds;
        if (sounds.TryGetValue(effect, out var sound)) return sound;
        _files.GetAwaiter().GetResult(); // throws what went wrong with the files
        var mode = MODE._2D | (StoryEffects.IsPlace(effect) ? MODE.CREATESTREAM : MODE.CREATESAMPLE) | (StoryEffects.Loops(effect) ? MODE.LOOP_NORMAL : MODE.LOOP_OFF);
        Check(AudioManager.CoreApi.createSound(FileOf(effect), mode, out sound));
        return sounds[effect] = sound;
    }

    private static void Update(List<Playing> list, double step)
    {
        for (var i = list.Count - 1; i >= 0; i--) if (!list[i].Update(step)) list.RemoveAt(i);
    }

    private static void Release(Dictionary<StoryEffect, Sound> sounds)
    {
        foreach (var sound in sounds.Values) sound.release();
        sounds.Clear();
    }

    /// <summary>The game's sound system reads files, so they are put next to those of the other sounds.</summary>
    private static void WriteFiles()
    {
        Directory.CreateDirectory(Folder);
        foreach (var effect in Enum.GetValues<StoryEffect>())
        {
            using var from = StoryEffects.Open(effect);
            using var to = File.Create(FileOf(effect));
            from.CopyTo(to);
        }
    }

    private static string FileOf(StoryEffect effect) => Path.Combine(Folder, $"{effect}.ogg");

    private static void Check(RESULT result)
    {
        if (result != RESULT.OK) throw new InvalidOperationException($"{result}");
    }

    /// <summary>A sound that can be heard now.</summary>
    private sealed class Playing
    {
        private readonly Channel _channel;
        private float _volume;
        private float _goal;
        private double _seconds = 1;

        public Playing(Channel channel, float volume, float pitch)
        {
            (_channel, _volume, _goal) = (channel, volume, volume);
            _channel.setVolume(volume);
            _channel.setPitch(pitch);
            _channel.setPaused(false);
        }

        public void FadeTo(float volume, double seconds)
        {
            if (_goal == volume) return;
            (_goal, _seconds) = (volume, seconds);
        }

        /// <returns>False once it is over.</returns>
        public bool Update(double step)
        {
            if (_channel.isPlaying(out var isPlaying) != RESULT.OK || !isPlaying) return false;
            if (_volume == _goal) return _goal > 0 || Stop();
            _volume = UnityEngine.Mathf.MoveTowards(_volume, _goal, (float)(step / _seconds));
            _channel.setVolume(_volume);
            return true;
        }

        public bool Stop()
        {
            _channel.stop();
            return false;
        }
    }
}
