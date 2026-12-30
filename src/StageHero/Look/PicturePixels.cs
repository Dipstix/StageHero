using System.Runtime.InteropServices;

namespace StageHero.Look;

/// <summary>A picture that is unpacked by Windows and not by the game, so that it can be done on any thread.</summary>
/// <param name="Bytes">Red, green, blue and alpha of each pixel, with the lowest row first. After the picture come its smaller copies, each half as wide and high, down to one pixel.</param>
/// <param name="Copies">How many pictures that are.</param>
public sealed record PicturePixels(int Width, int Height, byte[] Bytes, int Copies)
{
    private const string Gdi = "gdiplus";
    private const int WithAlpha = 0x26200A, Read = 1, IntoOurs = 4;

    private static readonly Lazy<int> Started = new(() =>
    {
        var how = new StartupInput { Version = 1 };
        return GdiplusStartup(out _, ref how, IntPtr.Zero);
    });

    /// <summary>Throws if it is not a picture, or if Windows cannot do this.</summary>
    /// <param name="file">A PNG or JPG file.</param>
    public static PicturePixels Unpack(byte[] file) => Open(file, (picture, width, height) =>
    {
        var (length, copies) = SizeOf(width, height);
        var pixels = new byte[length];
        CopyTo(pixels, picture, 0, width, height);
        SwapRedAndBlue(pixels.AsSpan(0, width * height * 4));
        AddSmaller(pixels, width, height);
        return new PicturePixels(width, height, pixels, copies);
    });

    /// <summary>The same picture, half as wide and high and without smaller copies. It goes through the big one in strips, so that takes hardly any memory of ours.</summary>
    /// <param name="room">Bytes to use again, or null. If they are too few, the picture gets its own.</param>
    public static PicturePixels UnpackHalf(byte[] file, byte[]? room) => Open(file, (picture, width, height) =>
    {
        const int strip = 32;
        var (halfWidth, halfHeight) = (width / 2, height / 2);
        var pixels = room is not null && room.Length >= halfWidth * halfHeight * 4 ? room : new byte[halfWidth * halfHeight * 4];
        var rows = new byte[width * strip * 4];
        for (var low = 0; low < halfHeight; low += strip / 2)
        {
            var count = Math.Min(strip / 2, halfHeight - low);
            CopyTo(rows, picture, height - (low + count) * 2, width, count * 2);
            SwapRedAndBlue(rows);
            Halve(rows, 0, width, count * 2, pixels, low * halfWidth * 4);
        }

        return new PicturePixels(halfWidth, halfHeight, pixels, 1);
    });

    private static PicturePixels Open(byte[] file, Func<IntPtr, int, int, PicturePixels> read)
    {
        Check(Started.Value);
        var stream = SHCreateMemStream(file, (uint)file.Length);
        if (stream == IntPtr.Zero) throw new InvalidDataException("There is no memory for the picture.");
        var picture = IntPtr.Zero;
        try
        {
            Check(GdipCreateBitmapFromStream(stream, out picture));
            Check(GdipGetImageWidth(picture, out var width));
            Check(GdipGetImageHeight(picture, out var height));
            return read(picture, width, height);
        }
        finally
        {
            if (picture != IntPtr.Zero) _ = GdipDisposeImage(picture);
            Marshal.Release(stream);
        }
    }

    /// <summary>The same for a picture that we have drawn ourselves.</summary>
    /// <param name="draw">Fills in red, green, blue and alpha of each pixel, with the lowest row first.</param>
    public static PicturePixels Drawn(int width, int height, Action<byte[]> draw)
    {
        var (length, copies) = SizeOf(width, height);
        var pixels = new byte[length];
        draw(pixels);
        AddSmaller(pixels, width, height);
        return new PicturePixels(width, height, pixels, copies);
    }

    private static (int Bytes, int Copies) SizeOf(int width, int height)
    {
        var (bytes, copies) = (width * height * 4, 1);
        for (; width > 1 || height > 1; copies++)
        {
            (width, height) = (Math.Max(1, width / 2), Math.Max(1, height / 2));
            bytes += width * height * 4;
        }

        return (bytes, copies);
    }

    /// <param name="top">The first row to copy, counted from the highest one.</param>
    private static void CopyTo(byte[] pixels, IntPtr picture, int top, int width, int height)
    {
        var pinned = GCHandle.Alloc(pixels, GCHandleType.Pinned);
        try
        {
            // Windows has the highest row first, so it begins at our last one and goes back.
            var stride = width * 4;
            var data = new BitmapData { Width = width, Height = height, Stride = -stride, Format = WithAlpha, Start = pinned.AddrOfPinnedObject() + stride * (height - 1) };
            var area = new Area { Y = top, Width = width, Height = height };
            Check(GdipBitmapLockBits(picture, ref area, Read | IntoOurs, WithAlpha, ref data));
            Check(GdipBitmapUnlockBits(picture, ref data));
        }
        finally { pinned.Free(); }
    }

    private static void SwapRedAndBlue(Span<byte> pixels)
    {
        foreach (ref var pixel in MemoryMarshal.Cast<byte, uint>(pixels)) pixel = (pixel & 0xFF00FF00) | (pixel >> 16 & 0xFF) | (pixel & 0xFF) << 16;
    }

    private static void AddSmaller(byte[] pixels, int width, int height)
    {
        var from = 0;
        while (width > 1 || height > 1)
        {
            var to = from + width * height * 4;
            Halve(pixels, from, width, height, pixels, to);
            (from, width, height) = (to, Math.Max(1, width / 2), Math.Max(1, height / 2));
        }
    }

    private static void Halve(byte[] pixels, int from, int width, int height, byte[] smaller, int to)
    {
        var (nextWidth, nextHeight) = (Math.Max(1, width / 2), Math.Max(1, height / 2));
        var (right, up) = (width > 1 ? 4 : 0, height > 1 ? width * 4 : 0);
        for (var y = 0; y < nextHeight; y++)
        {
            var source = from + y * 2 * width * 4;
            var target = to + y * nextWidth * 4;
            for (var x = 0; x < nextWidth; x++, source += 8, target += 4)
            for (var part = 0; part < 4; part++)
            {
                var at = source + part;
                smaller[target + part] = (byte)(pixels[at] + pixels[at + right] + pixels[at + up] + pixels[at + right + up] + 2 >> 2);
            }
        }
    }

    private static void Check(int result)
    {
        if (result != 0) throw new InvalidDataException($"Windows cannot unpack this picture (error {result}).");
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct StartupInput
    {
        public int Version;
        public IntPtr Debug;
        public int NoBackgroundThread;
        public int NoCodecs;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct Area
    {
        public int X, Y, Width, Height;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct BitmapData
    {
        public int Width, Height, Stride, Format;
        public IntPtr Start, Reserved;
    }

    [DllImport("shlwapi")] private static extern IntPtr SHCreateMemStream(byte[] bytes, uint length);
    [DllImport(Gdi)] private static extern int GdiplusStartup(out IntPtr token, ref StartupInput how, IntPtr output);
    [DllImport(Gdi)] private static extern int GdipCreateBitmapFromStream(IntPtr stream, out IntPtr picture);
    [DllImport(Gdi)] private static extern int GdipGetImageWidth(IntPtr picture, out int width);
    [DllImport(Gdi)] private static extern int GdipGetImageHeight(IntPtr picture, out int height);
    [DllImport(Gdi)] private static extern int GdipBitmapLockBits(IntPtr picture, ref Area area, int how, int format, ref BitmapData data);
    [DllImport(Gdi)] private static extern int GdipBitmapUnlockBits(IntPtr picture, ref BitmapData data);
    [DllImport(Gdi)] private static extern int GdipDisposeImage(IntPtr picture);
}
