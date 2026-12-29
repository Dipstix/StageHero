using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;

namespace StageHero;

/// <summary>A keyboard key from the settings, which can be set to none.</summary>
internal readonly struct Hotkey
{
    private readonly Key? _key;

    // These two are not real keys, and asking the keyboard for them is an error.
    public Hotkey(Key key) => _key = key is Key.None or Key.IMESelected ? null : key;

    public string? Name => _key?.ToString();

    public bool WasPressed => Control?.wasPressedThisFrame == true;

    public bool IsDown => Control?.isPressed == true;

    private KeyControl? Control => _key is { } key ? Keyboard.current?[key] : null;
}
