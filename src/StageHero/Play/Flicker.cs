using StageHero.Songs;

namespace StageHero.Play;

/// <summary>An overloaded amp makes each note go away and come back by itself, for a random moment each time.</summary>
public sealed class Flicker
{
    private readonly Random _random;
    private readonly double _shortest;
    private readonly double _longest;
    private readonly Dictionary<int, (bool IsHidden, double Until)> _notes = new();

    public Flicker(Level level, int seed)
    {
        _random = new Random(seed);
        (_shortest, _longest) = level >= Level.Hard ? (0.15, 0.25) : (0.10, 0.15);
    }

    public bool Hides(int note, double time)
    {
        if (_notes.TryGetValue(note, out var state) && time < state.Until) return state.IsHidden;
        var isHidden = state.Until > 0 ? !state.IsHidden : _random.Next(2) == 0;
        _notes[note] = (isHidden, time + _shortest + (_longest - _shortest) * _random.NextDouble());
        return isHidden;
    }

    public void Stop() => _notes.Clear();
}
