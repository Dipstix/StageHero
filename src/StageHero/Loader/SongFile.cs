using System.Text;

namespace StageHero.Loader;

/// <summary>Reads the files of a song. They may come from anywhere, so one that is far too large is refused instead of filling the memory.</summary>
public static class SongFile
{
    private const int Megabyte = 1024 * 1024;

    public static string Text(string path) => Decode(File.ReadAllBytes(Checked(path, Megabyte)));

    /// <summary>It is UTF-8, unless its first bytes say something else. Old programs write the letters of Western Europe in a way that is not valid there.</summary>
    public static string Decode(byte[] text)
    {
        var encoding = Encoding.UTF8;
        try { new UTF8Encoding(false, throwOnInvalidBytes: true).GetCharCount(text); }
        catch (DecoderFallbackException) { encoding = Encoding.Latin1; }
        using var reader = new StreamReader(new MemoryStream(text), encoding); // or what its first bytes say
        return reader.ReadToEnd();
    }

    /// <summary>The files with the notes of the song in this folder. With both kinds the notes.mid comes first, because it has more in it.</summary>
    public static IEnumerable<string> NotesIn(string folder) => new[] { "notes.mid", "notes.chart" }.Select(name => Path.Combine(folder, name)).Where(File.Exists);

    /// <summary>These notes are in a notes.chart, see <see cref="ChartFile"/>.</summary>
    public static bool IsText(string notes) => Path.GetExtension(notes).Equals(".chart", StringComparison.OrdinalIgnoreCase);

    public static byte[] Notes(string path) => File.ReadAllBytes(Checked(path, 8 * Megabyte));

    public static byte[] Picture(string path) => File.ReadAllBytes(Checked(path, 20 * Megabyte));

    private static string Checked(string path, long most) =>
        new FileInfo(path).Length <= most ? path : throw new IOException($"Its {Path.GetFileName(path)} is too large.");
}
