using PlasticBand.Devices;

namespace StageHero.Guitar;

/// <summary>Reads five-fret guitars through the game's own input devices.</summary>
internal static class GuitarReader
{
    /// <summary>The guitar used last, or any other connected one if that was unplugged. Null when there is none.</summary>
    public static FiveFretGuitar? Current
    {
        get
        {
            if (FiveFretGuitar.current is { added: true } guitar) return guitar;
            var all = FiveFretGuitar.all;
            return all.Cast<Il2CppSystem.Collections.Generic.IReadOnlyCollection<FiveFretGuitar>>().Count > 0 ? all[0] : null;
        }
    }

    /// <summary>
    /// Reads the guitar if it sent something this frame. Until its first report every control reads a default
    /// value, which must not be mistaken for the player's input. A press and release between two frames is missed,
    /// which is fine for a test the player repeats, but not for scoring notes.
    /// </summary>
    public static bool TryRead(FiveFretGuitar guitar, out GuitarReading reading)
    {
        if (!guitar.wasUpdatedThisFrame)
        {
            reading = default;
            return false;
        }

        var held = (GuitarControls)guitar.GetFretMask();
        if (guitar.strumUp.isPressed) held |= GuitarControls.StrumUp;
        if (guitar.strumDown.isPressed) held |= GuitarControls.StrumDown;
        reading = new GuitarReading(held, guitar.whammy.ReadValue(), guitar.tilt.ReadValue());
        return true;
    }
}
