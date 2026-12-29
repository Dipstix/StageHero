using BepInEx.Logging;
using StageHero.Songs;

namespace StageHero;

/// <summary>What the mod writes in BepInEx's log. Players are asked to put that file in a public bug report, so it does not name their Windows account.</summary>
internal sealed class PlayerLog
{
    private readonly ManualLogSource _log;

    public PlayerLog(ManualLogSource log) => _log = log;

    public void LogDebug(string text) => _log.LogDebug(HomeFolder.Hide(text));

    public void LogInfo(string text) => _log.LogInfo(HomeFolder.Hide(text));

    public void LogWarning(string text) => _log.LogWarning(HomeFolder.Hide(text));

    public void LogError(string text) => _log.LogError(HomeFolder.Hide(text));
}
