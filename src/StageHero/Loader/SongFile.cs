using System.Buffers;
using System.Text;
using System.Text.Unicode;

namespace StageHero.Loader;

/// <summary>Reads the files of a song. They may come from anywhere, so one that is far too large is refused instead of filling the memory.</summary>
public static class SongFile
{
    private const int Megabyte = 1024 * 1024;

    // What old programs on Windows mean by the bytes from 0x80. A few of them mean nothing.
    private const string OldSigns = "€\uFFFD‚ƒ„…†‡ˆ‰Š‹Œ\uFFFDŽ\uFFFD\uFFFD‘’“”•–—˜™š›œ\uFFFDžŸ";

    public static string Text(string path) => Decode(File.ReadAllBytes(Checked(path, Megabyte)));

    /// <summary>It is UTF-8, unless its first bytes say that it is UTF-16. Old programs wrote one byte for each letter, and a file can have lines of both kinds.</summary>
    public static string Decode(byte[] text)
    {
        foreach (var encoding in new[] { Encoding.Unicode, Encoding.BigEndianUnicode })
            if (text.AsSpan().StartsWith(encoding.Preamble)) return encoding.GetString(text.AsSpan(encoding.Preamble.Length));

        var letters = new char[text.Length]; // there are never more of them than bytes
        var (start, count) = (text.AsSpan().StartsWith(Encoding.UTF8.Preamble) ? Encoding.UTF8.Preamble.Length : 0, 0);
        while (start < text.Length)
        {
            var end = Array.IndexOf(text, (byte)'\n', start) + 1;
            var line = text.AsSpan(start, (end == 0 ? text.Length : end) - start);
            if (Utf8.ToUtf16(line, letters.AsSpan(count), out _, out var written, replaceInvalidSequences: false) != OperationStatus.Done)
                for (written = 0; written < line.Length; written++) letters[count + written] = line[written] is >= 0x80 and < 0xA0 and var sign ? OldSigns[sign - 0x80] : (char)line[written];
            (start, count) = (start + line.Length, count + written);
        }

        return new string(letters, 0, count);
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
