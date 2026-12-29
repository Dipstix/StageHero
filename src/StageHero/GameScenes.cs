using UnityEngine.SceneManagement;

namespace StageHero;

/// <summary>Which part of the game is loaded. The numbers are RebirthClient.Common.Loading.SceneIndex in the game.</summary>
internal static class GameScenes
{
    public static bool InMenu => IsLoaded(1);

    public static bool InSong => IsLoaded(2);

    public static bool InResults => IsLoaded(3);

    private static bool IsLoaded(int scene) => SceneManager.GetSceneByBuildIndex(scene).isLoaded;
}
