namespace StageHero.Loader;

/// <summary>Reads the files of a song. They may come from anywhere, so one that is far too large is refused instead of filling the memory.</summary>
public static class SongFile
{
    private const int Megabyte = 1024 * 1024;

    public static string Text(string path) => File.ReadAllText(Checked(path, Megabyte));

    /// <summary>The file with the notes of the song in this folder, or null. With both kinds it is the notes.mid, which has more in it.</summary>
    public static string? NotesIn(string folder) => new[] { "notes.mid", "notes.chart" }.Select(name => Path.Combine(folder, name)).FirstOrDefault(File.Exists);

    public static byte[] Notes(string path) => File.ReadAllBytes(Checked(path, 8 * Megabyte));

    public static byte[] Picture(string path) => File.ReadAllBytes(Checked(path, 20 * Megabyte));

    private static string Checked(string path, long most) =>
        new FileInfo(path).Length <= most ? path : throw new IOException($"Its {Path.GetFileName(path)} is too large.");
}
