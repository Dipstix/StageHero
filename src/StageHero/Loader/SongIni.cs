using System.Globalization;
using System.Text.RegularExpressions;

namespace StageHero.Loader;

/// <summary>What the song.ini of a song says about it, one "key = value" on each line.</summary>
public sealed class SongIni
{
    private readonly Dictionary<string, string> _values = new(StringComparer.OrdinalIgnoreCase);

    public SongIni(string text)
    {
        foreach (var line in text.Split('\n').Select(line => line.Trim()))
        {
            var equals = line.IndexOf('=');
            if (equals > 0 && line[0] is not (';' or '#' or '[')) _values[line[..equals].Trim()] = line[(equals + 1)..].Trim();
        }
    }

    /// <summary>Without tags such as &lt;color=#fff&gt;. An empty text if it is not there.</summary>
    public string Text(string key) => _values.TryGetValue(key, out var value) ? Regex.Replace(value, "<[^<>]*>", "").Trim() : "";

    public long? Number(string key) =>
        _values.TryGetValue(key, out var value) && double.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out var number) && Math.Abs(number) < 1e15 ? (long)number : null;

    public bool IsOn(string key) => Text(key).ToLowerInvariant() is "true" or "1" or "yes";
}
