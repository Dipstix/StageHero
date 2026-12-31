using System.Text.RegularExpressions;
using PlasticBand.Devices;
using RebirthClient.Common;
using RebirthClient.Common.Players;
using UnityEngine.InputSystem;
using InputManager = RebirthClient.Common.Input.InputManager;

namespace StageHero.Guitar;

/// <summary>Lets <see cref="SeatKeeper"/> see the players and devices of the game, and does what it says. In all of Stage Tour, not only in the careers.</summary>
internal sealed class Reconnect
{
    private const double SecondsBetweenLooks = 0.1;

    // What the description of a device has about its make. The rest of it can differ for each connection.
    private static readonly Regex Make = new("\"(vendorId|productId|type|subType)\":-?\\d+", RegexOptions.CultureInvariant);

    private readonly Func<bool> _isOn;
    private readonly SeatKeeper _keeper = new(PlayerContainer.PLAYER_SLOTS);
    private readonly Dictionary<int, Gear> _known = new(); // reading a description takes a while
    private double _nextLook;
    private double _now;
    private bool _isOff;
    private bool _letsIn;

    public Reconnect(Func<bool> isOn) => _isOn = isOn;

    public void TurnOff() => _isOff = true;

    public void Update(double now)
    {
        _now = now;
        if (_isOff || !_isOn() || GlobalVariables.Input is not { } inputs || GlobalVariables.Players is null) return;
        if (_keeper.IsAsked && _keeper.Settle(Seated(inputs), now) is { } guest) LetIn(inputs, guest);
        if (now < _nextLook) return;
        _nextLook = now + SecondsBetweenLooks;

        var (seats, free) = (new List<Seat>(), new List<Gear>());
        var taken = new HashSet<int>();
        for (var i = 0; i < PlayerContainer.PLAYER_SLOTS; i++)
        {
            var gear = DeviceOf(inputs, i) is { } device ? About(device) : null;
            if (gear is not null) taken.Add(gear.Id);
            seats.Add(new Seat(PlayerAt(i)?.Pointer.ToInt64() ?? 0, gear));
        }

        var devices = InputSystem.devices;
        for (var i = 0; i < devices.Count; i++) if (!taken.Contains(devices[i].deviceId)) free.Add(About(devices[i]));
        foreach (var (place, gear) in _keeper.Look(seats, free, now)) Give(inputs, place, gear);
    }

    /// <summary>Somebody presses Start on a device that no player has.</summary>
    /// <returns>False if the game must not let them in, at least not yet.</returns>
    public bool MayJoin(InputManager inputs, InputDevice device)
    {
        if (_isOff || _letsIn || !_isOn() || inputs.IsDeviceTaken(device)) return true;
        for (var i = 0; i < PlayerContainer.PLAYER_SLOTS; i++) if (PlayerAt(i) is not null && DeviceOf(inputs, i) is null) return true; // the game gives it to them
        var gear = About(device);
        var answer = _keeper.Ask(gear, HeldOn(device), Seated(inputs), _now);
        if (answer == JoinAnswer.No) Plugin.Logger.LogInfo($"{device.displayName} ({gear.Route}) is the other half of a guitar that a player has already, so it is no new player.");
        return answer == JoinAnswer.Yes;
    }

    /// <summary>The same as the game does when they press Start.</summary>
    private static void Give(InputManager inputs, int place, Gear gear)
    {
        if (Find(gear) is not { } device) return;
        inputs.GetPreferredInputs(place).SetDevice(device);
        inputs.RefreshUnassignedDevices();
        inputs._menuInputHandler?.OnDeviceChanged(place, device);
        Plugin.Logger.LogInfo($"Player {place + 1} has their {device.displayName} back.");
    }

    private void LetIn(InputManager inputs, Gear gear)
    {
        if (Find(gear) is not { } device) return;
        _letsIn = true;
        try { inputs.JoinPlayer(device); }
        finally { _letsIn = false; }
    }

    /// <summary>Only people at this PC. Those in an online room have no device either.</summary>
    private static LocalPlayer? PlayerAt(int place) => GlobalVariables.Players._players[place]?.TryCast<LocalPlayer>();

    private static InputDevice? DeviceOf(InputManager inputs, int place) => PlayerAt(place) is not null && inputs.GetPlayerMainDevice(place) is { added: true } device ? device : null;

    private List<(Gear Gear, JoinButtons Held)> Seated(InputManager inputs)
    {
        var all = new List<(Gear, JoinButtons)>();
        for (var i = 0; i < PlayerContainer.PLAYER_SLOTS; i++) if (DeviceOf(inputs, i) is { } device) all.Add((About(device), HeldOn(device)));
        return all;
    }

    private static InputDevice? Find(Gear gear)
    {
        var devices = InputSystem.devices;
        for (var i = 0; i < devices.Count; i++) if (devices[i].deviceId == gear.Id) return devices[i];
        return null;
    }

    private Gear About(InputDevice device)
    {
        if (_known.TryGetValue(device.deviceId, out var gear)) return gear;
        var about = device.description;
        var make = string.Join(",", Make.Matches(about.capabilities ?? "").Select(match => match.Value));
        return _known[device.deviceId] = new Gear(device.deviceId, $"{about.interfaceName}|{device.layout}|{about.manufacturer}|{about.product}|{make}", about.interfaceName ?? "");
    }

    /// <summary>One half of a guitar can be a guitar for the game, and the other half an ordinary controller.</summary>
    private static JoinButtons HeldOn(InputDevice device)
    {
        if (device.TryCast<FiveFretGuitar>() is { } guitar)
        {
            return If(guitar.start, JoinButtons.Start) | If(guitar.select, JoinButtons.Select) | If(guitar.greenFret, JoinButtons.Green) | If(guitar.redFret, JoinButtons.Red)
                | If(guitar.yellowFret, JoinButtons.Yellow) | If(guitar.blueFret, JoinButtons.Blue) | If(guitar.orangeFret, JoinButtons.Orange);
        }

        if (device.TryCast<Gamepad>() is { } pad)
        {
            return If(pad.startButton, JoinButtons.Start) | If(pad.selectButton, JoinButtons.Select) | If(pad.buttonSouth, JoinButtons.Green) | If(pad.buttonEast, JoinButtons.Red)
                | If(pad.buttonNorth, JoinButtons.Yellow) | If(pad.buttonWest, JoinButtons.Blue) | If(pad.leftShoulder, JoinButtons.Orange);
        }

        return JoinButtons.None;

        static JoinButtons If(UnityEngine.InputSystem.Controls.ButtonControl? button, JoinButtons held) => button is { isPressed: true } ? held : JoinButtons.None;
    }
}
