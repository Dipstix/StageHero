using System.Text;

namespace StageHero.Loader;

/// <summary>A key that is held from one tick to another.</summary>
public readonly record struct MidiKey(int Key, long Start, long End);

public sealed record MidiTrack(string Name, IReadOnlyList<MidiKey> Keys, IReadOnlyList<(long Tick, string Text)> Texts, IReadOnlyList<(long Tick, byte[] Data)> Commands);

/// <summary>Reads a MIDI file. Ticks are its own unit of time, and how long one takes depends on the tempo at that moment.</summary>
public sealed class MidiFile
{
    private const int DefaultTempo = 500_000;

    private readonly byte[] _data;
    private readonly List<(long Tick, long PerQuarter)> _tempos = new();
    private readonly List<(long Tick, int Beats, int UnitPower)> _signatures = new();
    private readonly List<MidiTrack> _tracks = new();
    private int _at;

    public MidiFile(byte[] data)
    {
        _data = data;
        if (data.Length < 14 || Word() != "MThd") throw new InvalidDataException("This is not a MIDI file.");
        var headerEnd = Number(4) + _at;
        Number(2); // the kind of file
        var trackCount = Number(2);
        Resolution = Number(2);
        if (Resolution is 0 or >= 0x8000) throw new InvalidDataException("This MIDI file does not count time in beats.");

        if (headerEnd < _at || headerEnd > data.Length) throw new InvalidDataException("This MIDI file is damaged.");
        _at = headerEnd;
        for (var i = 0; i < trackCount && _at + 8 <= data.Length; i++)
        {
            var isTrack = Word() == "MTrk";
            var length = Number(4);
            if (length < 0 || length > data.Length - _at) length = data.Length - _at; // cut off
            var end = _at + length;
            if (isTrack) _tracks.Add(ReadTrack(end));
            _at = end;
        }

        if (!_tempos.Any(tempo => tempo.Tick == 0)) _tempos.Add((0, DefaultTempo));
        if (!_signatures.Any(signature => signature.Tick == 0)) _signatures.Add((0, 4, 2));
    }

    /// <summary>The number of ticks in a quarter note.</summary>
    public int Resolution { get; }

    /// <summary>In order, from the start. The time is in microseconds for a quarter note.</summary>
    public IEnumerable<(long Tick, long PerQuarter)> Tempos => _tempos.OrderBy(tempo => tempo.Tick);

    /// <summary>In order, from the start. A unit power of 2 is a quarter note, and 3 an eighth.</summary>
    public IEnumerable<(long Tick, int Beats, int UnitPower)> Signatures => _signatures.OrderBy(signature => signature.Tick);

    public IReadOnlyList<MidiTrack> Tracks => _tracks;

    private string Word() => Encoding.ASCII.GetString(_data, (_at += 4) - 4, 4);

    private int Number(int bytes)
    {
        var number = 0;
        for (var i = 0; i < bytes; i++) number = (number << 8) | _data[_at++];
        return number;
    }

    /// <summary>A number of 7 bits in each byte, where the highest bit says that there is more.</summary>
    private int LongNumber(int end)
    {
        var number = 0;
        for (var i = 0; i < 4 && _at < end; i++)
        {
            var next = _data[_at++];
            number = (number << 7) | (next & 0x7F);
            if (next < 0x80) break;
        }

        return number;
    }

    private MidiTrack ReadTrack(int end)
    {
        var name = "";
        var keys = new List<MidiKey>();
        var texts = new List<(long, string)>();
        var commands = new List<(long, byte[])>();
        var down = new Dictionary<int, long>();
        long tick = 0;
        var lastStatus = 0;

        while (_at < end)
        {
            tick += LongNumber(end);
            if (_at >= end) break;

            int status = _data[_at];
            if (status < 0x80) status = lastStatus;
            else _at++;
            if (status is >= 0x80 and < 0xF0) lastStatus = status;

            if (status >= 0xF0)
            {
                var kind = status == 0xFF && _at < end ? _data[_at++] : -1;
                var length = Math.Min(LongNumber(end), end - _at);
                var data = _data.AsSpan(_at, length);
                _at += length;
                if (kind == 0x2F) break;
                if (kind < 0) commands.Add((tick, data.ToArray()));
                else if (kind == 0x03) name = name.Length > 0 ? name : Encoding.UTF8.GetString(data);
                else if (kind <= 0x0F) texts.Add((tick, Encoding.UTF8.GetString(data)));
                else if (kind == 0x51 && length >= 3) _tempos.Add((tick, Math.Max(1, (data[0] << 16) | (data[1] << 8) | data[2])));
                else if (kind == 0x58 && length >= 2) _signatures.Add((tick, Math.Max(1, (int)data[0]), Math.Min((int)data[1], 6)));
            }
            else
            {
                if (_at >= end) break;
                var key = _data[_at++];
                var second = status is >= 0xC0 and < 0xE0 || _at >= end ? 0 : _data[_at++];
                if (status is < 0x80 or >= 0xA0) continue;
                if (down.Remove(key, out var start)) keys.Add(new(key, start, tick)); // also if it is pressed again
                if (status >= 0x90 && second > 0) down[key] = tick;
            }
        }

        keys.AddRange(down.Select(key => new MidiKey(key.Key, key.Value, tick)));
        return new(name, keys.OrderBy(key => key.Start).ThenBy(key => key.Key).ToList(), texts, commands);
    }
}
