using System.Diagnostics;

namespace StageHero.Figures;

/// <summary>How long each part of some work took, for the log.</summary>
public sealed class Timings
{
    private readonly List<string> _parts = new();

    public T Of<T>(string part, Func<T> work)
    {
        var watch = Stopwatch.StartNew();
        try { return work(); }
        finally { Add(part, watch); }
    }

    public void Add(string part, Stopwatch watch) => _parts.Add(FormattableString.Invariant($"{part} {watch.Elapsed.TotalMilliseconds:0}"));

    public void Note(string text) => _parts.Add($"({text})");

    public void Of(string part, Action work) => Of(part, () =>
    {
        work();
        return true;
    });

    public override string ToString() => $"{string.Join(", ", _parts)} ms";
}
