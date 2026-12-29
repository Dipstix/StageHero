using System.Text.Encodings.Web;
using System.Text.Json;

namespace StageHero;

/// <summary>
/// A JSON file with something of the player's, away from Stage Tour's saves. The save before the last one is kept next to it
/// as a backup.
/// </summary>
/// <typeparam name="T">What is in it. It needs a Version, and changing a name or a meaning in it needs a new one and a way to read the old one.</typeparam>
public sealed class SaveFile<T> where T : class
{
    // The player may read and change it, so an é stays an é.
    private static readonly JsonSerializerOptions Options = new() { WriteIndented = true, Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

    private readonly string _path;
    private readonly int _version;
    private readonly Func<T, bool> _isComplete;
    private readonly string _backup;
    private readonly string _unfinished;

    /// <param name="version">The version of what is saved now.</param>
    /// <param name="isComplete">Nothing is missing in what was read, or else the file is damaged.</param>
    public SaveFile(string path, int version, Func<T, bool> isComplete)
    {
        _path = path;
        _version = version;
        _isComplete = isComplete;
        _backup = path + ".bak";
        _unfinished = path + ".tmp";
    }

    private sealed record Header(int Version);

    /// <summary>Gives null if there is no file yet, and throws if there is one that it cannot make sense of.</summary>
    /// <param name="problem">Why the backup was used, or null if it was not. The last change may be missing from it.</param>
    public T? Load(out Exception? problem)
    {
        problem = null;
        if (!File.Exists(_path) && !File.Exists(_backup)) return null;

        try { return Read(_path); }
        catch (Exception damage) when (damage is InvalidDataException or FileNotFoundException && File.Exists(_backup))
        {
            T contents;
            try { contents = Read(_backup); }
            catch (Exception error) { throw new InvalidDataException($"{damage.Message} {error.Message}", error); }

            if (File.Exists(_path)) File.Move(_path, _path + ".damaged", overwrite: true);
            problem = damage;
            try
            {
                Copy(_backup, _unfinished);
                File.Move(_unfinished, _path);
            }
            catch (Exception error) when (error is IOException or UnauthorizedAccessException) { } // the next save puts a file there too
            return contents;
        }
    }

    /// <summary>A crash or power cut during this leaves the old file or the new one, never half a file or none.</summary>
    public void Save(T contents)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(_path)!);
        using (var stream = new FileStream(_unfinished, FileMode.Create))
        {
            JsonSerializer.Serialize(stream, contents, Options);
            stream.Flush(flushToDisk: true);
        }

        // Not File.Replace, which takes the old file away before it puts the new one there.
        if (File.Exists(_path)) Patiently(() => Copy(_path, _backup));
        Patiently(() => File.Move(_unfinished, _path, overwrite: true));
    }

    /// <summary>The copy is never read-only, because then it could not be replaced the next time.</summary>
    private static void Copy(string from, string to)
    {
        if (File.Exists(to)) File.SetAttributes(to, FileAttributes.Normal);
        File.Copy(from, to, overwrite: true);
        File.SetAttributes(to, FileAttributes.Normal);
    }

    /// <summary>Tries for half a second, because another program, such as a virus scanner, can hold a file for a moment. The game stands still
    /// meanwhile, which is better than losing what the player did.</summary>
    private static void Patiently(Action action)
    {
        for (var tries = 1; ; tries++)
        {
            try
            {
                action();
                return;
            }
            catch (Exception error) when (error is IOException and not FileNotFoundException or UnauthorizedAccessException && tries < 10) { Thread.Sleep(50); }
        }
    }

    /// <summary>Throws an InvalidDataException if what is in the file is damaged, and something else if it cannot tell.</summary>
    private T Read(string path)
    {
        var text = "";
        Patiently(() => text = File.ReadAllText(path));
        try
        {
            var version = JsonSerializer.Deserialize<Header>(text)?.Version;
            if (version > _version) throw new NotSupportedException($"'{path}' was made by a newer version of Stage Hero.");
            if (version == _version && JsonSerializer.Deserialize<T>(text) is { } contents && _isComplete(contents)) return contents;
        }
        catch (JsonException error)
        {
            throw new InvalidDataException($"'{path}' is damaged. {error.Message}", error);
        }

        throw new InvalidDataException($"'{path}' is damaged. Something in it is missing or wrong.");
    }
}
