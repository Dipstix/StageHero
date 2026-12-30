using StageHero.Look;

namespace StageHero.Shop;

using StageHero.Looks; // in here because there is a namespace called Look, which would win over the type

/// <summary>The only place where the shop asks the looks for their art.</summary>
public sealed class LookArts
{
    /// <summary>How fast the song in the window is.</summary>
    private const double BeatsASecond = 1.2;

    private readonly Dictionary<string, LookArt> _all;

    /// <param name="pulses">False for a light that does not pulse.</param>
    public LookArts(bool pulses)
    {
        _all = LaneArt.Ids.ToDictionary(id => id, id => new LookArt { Floor = () => FloorOf(id) });
        _all["power.signal"] = new LookArt { Light = Pulse(new SignalPulse(pulses)) };
    }

    /// <summary>What there is to show of a look, by its Id, or null if there is nothing yet.</summary>
    public LookArt? Of(string id) => _all.GetValueOrDefault(id);

    private static Func<double, Paint> Pulse(SignalPulse pulse)
    {
        var last = 0.0;
        return seconds =>
        {
            pulse.Update(isOn: true, seconds * BeatsASecond, BeatsASecond, seconds - last);
            last = seconds;
            return pulse.Light;
        };
    }

    /// <summary>Half of the picture for the highway is next to the lane, and the smallest copies are for further away than the window shows. So this only keeps the rest.</summary>
    private static Floor FloorOf(string id)
    {
        var whole = LaneArt.Draw(id);
        var inLane = Enumerable.Range(0, LaneArt.Width / 2).Where(pair => Math.Abs(LaneArt.AcrossAt(pair * 2)) <= LaneArt.HalfWidth + 0.1).ToList();
        var (first, width) = (inLane[0] * 2, inLane.Count * 2);
        var bytes = new byte[(width * LaneArt.Height + width / 2 * (LaneArt.Height / 2)) * 4];
        var to = 0;
        Copy(0, LaneArt.Width, LaneArt.Height, first, width);
        Copy(LaneArt.Width * LaneArt.Height * 4, LaneArt.Width / 2, LaneArt.Height / 2, first / 2, width / 2);
        return new Floor(new PicturePixels(width, LaneArt.Height, bytes, Copies: 2), LaneArt.Length, column => LaneArt.AcrossAt(first + column));

        void Copy(int from, int fullWidth, int height, int left, int wide)
        {
            for (var row = 0; row < height; row++, to += wide * 4) Buffer.BlockCopy(whole.Bytes, from + (row * fullWidth + left) * 4, bytes, to, wide * 4);
        }
    }
}
