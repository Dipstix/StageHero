using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Layouts;

namespace StageHero;

/// <summary>
/// Logs each input device once per connection, including those the game cannot use, to show why a guitar is not
/// recognised.
/// </summary>
internal sealed class DeviceLog
{
    private const double SecondsBetweenChecks = 2;

    // The start holds what identifies a device: its XInput subtype, or its USB vendor and product.
    private const int MaxCapabilities = 200;

    private readonly HashSet<int> _logged = new();
    private readonly HashSet<string> _loggedUnsupported = new();
    private readonly Il2CppSystem.Collections.Generic.List<InputDeviceDescription> _unsupported = new();
    private int _unsupportedCount;
    private double _nextCheck;

    public void Update(double now)
    {
        if (now < _nextCheck) return;
        _nextCheck = now + SecondsBetweenChecks;

        var devices = InputSystem.devices;
        for (var i = 0; i < devices.Count; i++)
        {
            var device = devices[i];
            if (_logged.Add(device.deviceId)) Plugin.Logger.LogInfo($"Input device: {device.displayName} (layout {device.layout}, {Describe(device.description)}).");
        }

        _unsupported.Clear();
        InputSystem.GetUnsupportedDevices(_unsupported);
        if (_unsupported.Count == _unsupportedCount) return; // describing them all again would be wasted work during songs
        _unsupportedCount = _unsupported.Count;
        for (var i = 0; i < _unsupported.Count; i++)
        {
            var about = Describe(_unsupported[i]);
            if (_loggedUnsupported.Add(about)) Plugin.Logger.LogInfo($"Input device not used by the game: {about}.");
        }
    }

    private static string Describe(InputDeviceDescription about)
    {
        var capabilities = about.capabilities ?? "";

        // The rest of a USB device's description only tells apart its many parts, and would log each of them.
        var rest = capabilities.IndexOf(",\"usage\"", StringComparison.Ordinal);
        if (rest >= 0) capabilities = capabilities[..rest] + "}";
        if (capabilities.Length > MaxCapabilities) capabilities = capabilities[..MaxCapabilities] + "...";
        return $"interface {about.interfaceName}, maker {about.manufacturer}, product {about.product}, capabilities {capabilities}";
    }
}
