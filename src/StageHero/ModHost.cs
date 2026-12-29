using UnityEngine;

namespace StageHero;

/// <summary>Passes the game's callbacks to the mod.</summary>
/// <remarks>
/// Il2CppInterop tries to expose every method of a MonoBehaviour to the game and complains about types it does not know,
/// so this class holds nothing else.
/// </remarks>
internal sealed class ModHost : MonoBehaviour
{
    public ModParts? Parts;

    public ModHost(IntPtr pointer) : base(pointer) { }

    private void Update() => Parts?.Update();

    private void LateUpdate() => Parts?.LateUpdate();

    private void OnApplicationQuit() => Parts?.Quit();
}
