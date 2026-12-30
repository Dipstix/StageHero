using StageHero.Look;

namespace StageHero.Shop;

using StageHero.Looks; // in here because there is a namespace called Look, which would win over the type

/// <summary>The only place where the shop asks the looks and the guitars for their art.</summary>
public sealed class LookArts
{
    /// <summary>How fast the song in the window is.</summary>
    private const double BeatsASecond = 1.2;

    private readonly Dictionary<string, LookArt> _all;
    private readonly Func<string, GuitarRoom, GuitarFrame> _open;
    private (string Boss, GuitarFrame Frame)? _guitar; // only the last one, because they share the room
    private GuitarRoom? _room;

    /// <param name="pulses">False for a light that does not pulse.</param>
    /// <param name="open">Reads the guitar of a boss. This is called on another thread.</param>
    public LookArts(bool pulses, Func<string, GuitarRoom, GuitarFrame> open)
    {
        _open = open;
        _all = LaneArt.Ids.ToDictionary(id => id, id => new LookArt { Floor = () => FloorOf(id) });
        foreach (var id in PowerArt.Ids) _all[id] = new LookArt { Light = seconds => LightOf(id, PowerMoment.Shown(seconds, BeatsASecond, isCalm: !pulses)) };
        foreach (var id in NoteArt.Ids) _all[id] = new LookArt { Note = (color, right, up) => ColorOf(NoteArt.FromAbove(id, color, right, up)) };
        foreach (var guitar in ShopCatalogue.Guitars) _all[guitar.Id] = new LookArt { Whole = (seconds, pixels) => FrameOf(guitar.Boss!).Draw(seconds, pixels) };
    }

    /// <summary>What there is to show of a look, by its Id, or null if there is nothing yet.</summary>
    public LookArt? Of(string id) => _all.GetValueOrDefault(id);

    /// <summary>Gives back the memory for the guitar. Only while none is painted.</summary>
    public void Forget() => (_guitar, _room) = (null, null);

    private static (byte, byte, byte) ColorOf(Paint paint) => ((byte)paint.Red, (byte)paint.Green, (byte)paint.Blue);

    private GuitarFrame FrameOf(string boss)
    {
        if (_guitar?.Boss != boss)
        {
            _guitar = null; // if the next one fails, its room does not have this one any more
            _guitar = (boss, _open(boss, _room ??= new GuitarRoom()));
        }

        return _guitar.Value.Frame;
    }

    private static LightLine? LightOf(string id, PowerMoment moment) => moment.Strength > 0 ? (away, across, line) => PowerArt.DrawLine(id, away, moment, across, line) : null;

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
