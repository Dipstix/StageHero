using System.Security.Cryptography;

namespace StageHero.Loader;

/// <summary>The recordings a song can be made of, with the game's own numbers for them.</summary>
public enum Recording { Backing = 0, Guitar = 1, Bass = 2, Rhythm = 3, Keys = 4, Drums = 5, Vocals = 6, Crowd = 7 }

/// <summary>A folder with a song: song.ini, its notes and its recordings.</summary>
public sealed class SongFolder
{
    private static readonly string[] SoundFiles = { ".ogg", ".mp3", ".wav", ".flac" };
    private readonly string _notesFile;
    private readonly bool _isBattle;

    /// <param name="id">What the game will know it by.</param>
    /// <param name="rival">Who is the boss in this song, or null. A song that is named after a guitar battle gets this name in it.</param>
    /// <param name="notes">Which of its files to read the notes from, or null for the best one.</param>
    public SongFolder(string id, string path, string? rival = null, string? notes = null)
    {
        (Id, Ini) = (id, new SongIni(SongFile.Text(Path.Combine(path, "song.ini"))));
        Title = Ini.Text("name");
        LoadingPhrase = Ini.Text("loading_phrase");
        if (rival is not null && Title.Contains("Guitar Battle", StringComparison.OrdinalIgnoreCase)) (Title, LoadingPhrase) = ($"Guitar Battle vs. {rival}", "");
        _isBattle = rival is not null;
        _notesFile = notes ?? SongFile.NotesIn(path).FirstOrDefault() ?? throw new InvalidDataException("It has no notes.mid or notes.chart.");
        Notes = SongFile.Notes(_notesFile);

        var files = Directory.GetFiles(path).OrderBy(file => file, StringComparer.OrdinalIgnoreCase).ToList();
        Recordings = files.Where(file => SoundFiles.Contains(Path.GetExtension(file).ToLowerInvariant()))
            .Select(file => (File: file, Recording: RecordingOf(Path.GetFileNameWithoutExtension(file))))
            .Where(file => file.Recording is not null)
            .GroupBy(file => file.Recording!.Value).ToDictionary(group => group.Key, group => PartsOf(group.Select(file => file.File)));
        if (Recordings.Count == 0) throw new InvalidDataException("It has no sound files, such as song.ogg or guitar.ogg.");
        Preview = files.FirstOrDefault(file => SoundFiles.Contains(Path.GetExtension(file).ToLowerInvariant()) && Path.GetFileNameWithoutExtension(file).Equals("preview", StringComparison.OrdinalIgnoreCase));
        Cover = files.FirstOrDefault(file => Path.GetFileName(file).ToLowerInvariant() is "album.png" or "album.jpg" or "album.jpeg");
    }

    public string Id { get; }

    public SongIni Ini { get; }

    public string Title { get; }

    /// <summary>What the player reads while it loads.</summary>
    public string LoadingPhrase { get; }

    public string Artist => Ini.Text("artist") is { Length: > 0 } artist ? artist : "Unknown artist";

    public int Year => int.TryParse(string.Concat(Ini.Text("year").Where(char.IsDigit).Take(4)), out var year) ? year : 0;

    public byte[] Notes { get; }

    public byte[] NotesHash => SHA256.HashData(Notes);

    /// <summary>The files for each. Most have one, but the drums of newer games are spread over up to four: they only sound right together.</summary>
    public IReadOnlyDictionary<Recording, IReadOnlyList<string>> Recordings { get; }

    /// <summary>A short recording to hear in the song list, or null. Without one, a part of the song is played there.</summary>
    public string? Preview { get; }

    /// <summary>Where to start in the preview file, or else in the song, in seconds.</summary>
    /// <param name="length">Of the song, in seconds.</param>
    public double PreviewStart(double length)
    {
        if (Preview is not null) return 0;
        return Ini.Number("preview_start_time") is > 0 and var start ? start / 1000.0 : length / 3;
    }

    /// <summary>The picture of the album, or null.</summary>
    public string? Cover { get; }

    public SongChart ReadChart()
    {
        try { return new(SongFile.IsText(_notesFile) ? ChartFile.Read(Notes, Ini) : SongMidi.Read(Notes, Ini), Ini, _isBattle); }
        catch (InvalidDataException error) { throw new InvalidDataException($"Its {Path.GetFileName(_notesFile)} cannot be read. {error.Message}", error); }
    }

    /// <summary>If there is one file with everything and also its parts, the parts are used, or it would be heard twice.</summary>
    private static IReadOnlyList<string> PartsOf(IEnumerable<string> files)
    {
        var all = files.GroupBy(file => Path.GetFileNameWithoutExtension(file).ToLowerInvariant()).Select(same => same.First()).ToList();
        var parts = all.Where(file => NumberIn(Path.GetFileNameWithoutExtension(file)) > 0).ToList();
        return parts.Count > 1 || parts.Count == all.Count ? parts : all.Except(parts).ToList();
    }

    /// <summary>Such as 2 for "drums_2", or 0 for a name without one.</summary>
    private static int NumberIn(string name) => name.Length > 2 && name[^2] == '_' && name[^1] is >= '1' and <= '9' ? name[^1] - '0' : 0;

    private static Recording? RecordingOf(string name) => (NumberIn(name) > 0 ? name[..^2] : name).ToLowerInvariant() switch
    {
        "song" or "backing" => Recording.Backing,
        "guitar" => Recording.Guitar,
        "bass" => Recording.Bass,
        "rhythm" => Recording.Rhythm,
        "keys" => Recording.Keys,
        "drums" => Recording.Drums,
        "vocals" => Recording.Vocals,
        "crowd" => Recording.Crowd,
        _ => null,
    };
}
