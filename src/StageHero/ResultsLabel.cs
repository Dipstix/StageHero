using RebirthClient.Results.Scripts;
using StageHero.Play;
using Object = UnityEngine.Object;

namespace StageHero;

/// <summary>
/// Corrects the game's results screen for the mod's songs. It says "Quickplay", because that is how they are started. And
/// after a guitar battle it knows nothing of the stars of the battle, has counted the boss as one of the band, and all the
/// notes after the battle as missed.
/// </summary>
internal sealed class ResultsLabel
{
    private Results? _results;
    private ResultsPanelMenu? _panel;
    private bool _isCorrected;

    /// <param name="modSong">The results are of a song that the mod started.</param>
    /// <param name="battle">The guitar battle in it.</param>
    public void Update(bool modSong, GuitarBattle? battle)
    {
        if (!modSong || !GameScenes.InResults) return;
        if (_results == null)
        {
            _results = Object.FindAnyObjectByType<Results>();
            _isCorrected = false;
        }

        if (_results == null) return;

        // The game writes its own word some time after the screen appears.
        var label = _results._gameModeIndicator;
        if (label != null && label.text != "Stage Hero") label.text = "Stage Hero";
        if (battle is not null && _results._initialized) Correct(_results, battle);
    }

    private void Correct(Results results, GuitarBattle battle)
    {
        if (_panel == null) _panel = Object.FindAnyObjectByType<ResultsPanelMenu>();
        if (_panel == null || _panel._playerResultStats is null) return;
        if (!_isCorrected)
        {
            _isCorrected = true;
            var stars = battle.Result == DuelResult.Won ? battle.Stars : 0;
            var (hit, missed) = battle.Notes;
            _panel._accuracyText.text = $"{(hit == 0 ? 0 : 100 * hit / (hit + missed))} %";
            _panel._notesMissed.Initialize($"{missed}");
            results._bandStars.Initialize(stars);
            _panel._starsContainer.Initialize(stars);
        }

        var score = _panel._scoreText.text;
        if (results._bandScoreText.text != score) results._bandScoreText.text = score;
    }
}
