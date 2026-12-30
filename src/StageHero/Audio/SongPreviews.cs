using Cysharp.Threading.Tasks;
using RebirthClient.Common;
using RebirthClient.Menu.MusicLibrary;
using StageHero.Play;
using CancellationTokenSource = Il2CppSystem.Threading.CancellationTokenSource;

namespace StageHero.Audio;

/// <summary>Plays a part of the selected song on the campaign page, with what the game uses for that in its own song list.</summary>
internal sealed class SongPreviews
{
    private readonly PreviewTimer _timer = new();
    private readonly MenuSound _menu = new();
    private readonly List<Preview> _previews = new(); // the last one is for the selected song, and the others are ending
    private string? _song;

    /// <param name="song">The Id of the song that is selected, or null for none.</param>
    /// <param name="silence">Whether the music of the menu has to be off.</param>
    public void Update(string? song, bool silence, double now)
    {
        if (silence) _menu.Silence();
        else _menu.PutBack();

        var wanted = _timer.Update(song, now);
        if (wanted != _song)
        {
            if (_song is not null) _previews[^1].Stop();
            _song = null; // in case the next line fails
            if (wanted is not null)
            {
                _menu.StopPreviews(); // or two songs would play at once
                _previews.Add(new Preview(wanted));
            }

            _song = wanted;
        }

        _previews.RemoveAll(preview => preview.Update() && preview.IsStopped);
    }

    /// <summary>Also comes when something here has failed, so each part of it has to work without the others.</summary>
    public void Release()
    {
        Try(_menu.PutBack);
        foreach (var preview in _previews) Try(preview.Stop);

        static void Try(Action action)
        {
            try { action(); }
            catch (Exception error) { Plugin.Logger.LogWarning($"The song previews could not end properly. {error}"); }
        }
    }

    /// <summary>One song. It takes a moment to load, and fades in and out by itself.</summary>
    private sealed class Preview
    {
        private readonly string _song;
        private readonly CancellationTokenSource _end = new();
        private UniTask<PreviewContext>? _loading;
        private PreviewContext? _sound;

        public Preview(string song)
        {
            _song = song;
            try { _loading = PreviewContext.Create(GlobalVariables.Songs.Cache[song], speed: 1, delay: 0, _end); }
            catch (Exception error) { Complain(error); } // the songs of other mods may not have all that it needs
        }

        public bool IsStopped { get; private set; }

        /// <summary>Call this every frame. True once it is loaded.</summary>
        public bool Update()
        {
            if (_loading is null) return true;
            try
            {
                var result = _loading.GetAwaiter();
                if (!result.IsCompleted) return false;
                _loading = null; // it can only be asked once
                _sound = result.GetResult();
                if (IsStopped) CleanUp();
            }
            catch (Exception error)
            {
                _loading = null;
                if (!IsStopped) Complain(error);
            }

            return true;
        }

        public void Stop()
        {
            if (IsStopped) return;
            IsStopped = true;
            _end.Cancel(); // this alone already fades it out
            CleanUp();
        }

        private void CleanUp() => _sound?.Stop();

        private void Complain(Exception error) => Plugin.Logger.LogWarning($"The preview of '{_song}' could not be played. {error}");
    }
}
