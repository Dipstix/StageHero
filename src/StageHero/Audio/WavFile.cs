using System.Text;

namespace StageHero.Audio;

/// <summary>Writes sounds that were made by code as .wav files, with 16 bits for each sample.</summary>
public static class WavFile
{
    /// <param name="volume">What each sample is multiplied by. After that they have to be between -1 and 1.</param>
    /// <param name="channels">One for mono, or left and right.</param>
    public static byte[] Of(int rate, double volume, params double[][] channels)
    {
        var (count, bytes) = (channels[0].Length, channels[0].Length * channels.Length * 2);
        using var file = new MemoryStream(44 + bytes);
        using var writer = new BinaryWriter(file);
        writer.Write(Encoding.ASCII.GetBytes("RIFF"));
        writer.Write(36 + bytes);
        writer.Write(Encoding.ASCII.GetBytes("WAVEfmt "));
        writer.Write(16);
        writer.Write((short)1); // plain samples
        writer.Write((short)channels.Length);
        writer.Write(rate);
        writer.Write(rate * channels.Length * 2);
        writer.Write((short)(channels.Length * 2));
        writer.Write((short)16);
        writer.Write(Encoding.ASCII.GetBytes("data"));
        writer.Write(bytes);
        for (var i = 0; i < count; i++) foreach (var channel in channels) writer.Write((short)(channel[i] * volume * short.MaxValue));
        writer.Flush();
        return file.ToArray();
    }
}
