using System.Runtime.InteropServices;
using Il2CppInterop.Runtime;
using UnityEngine;
using Object = UnityEngine.Object;

namespace StageHero.Look;

/// <summary>Makes textures from PNG and JPG files. The game has left out Unity's own method for that, but not the code that does the work.</summary>
internal static class Pictures
{
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    [return: MarshalAs(UnmanagedType.I1)]
    private delegate bool LoadImage(IntPtr texture, IntPtr bytes, [MarshalAs(UnmanagedType.I1)] bool forgetPixels);

    private struct ByteSpan
    {
        public IntPtr Start;
        public int Length;
    }

    /// <summary>Null if it is not a picture. Only for Unity's main thread.</summary>
    /// <param name="isColor">False for a texture that holds numbers, such as normals.</param>
    /// <param name="withSmaller">Also makes the smaller copies that are used from far away.</param>
    public static Texture2D? Read(byte[] file, bool isColor = true, bool withSmaller = false)
    {
        var load = IL2CPP.ResolveICall<LoadImage>("UnityEngine.ImageConversion::LoadImage_Injected");
        var texture = new Texture2D(2, 2, TextureFormat.RGBA32, withSmaller, !isColor) { hideFlags = HideFlags.DontUnloadUnusedAsset };
        var bytes = GCHandle.Alloc(file, GCHandleType.Pinned);
        var span = GCHandle.Alloc(new ByteSpan { Start = bytes.AddrOfPinnedObject(), Length = file.Length }, GCHandleType.Pinned);
        try
        {
            if (load(texture.m_CachedPtr, span.AddrOfPinnedObject(), true)) return texture;
        }
        finally
        {
            span.Free();
            bytes.Free();
        }

        Object.Destroy(texture);
        return null;
    }

    /// <summary>The same for a picture that is unpacked already, with its smaller copies. Only for Unity's main thread, but it does not take long.</summary>
    /// <param name="isColor">As in <see cref="Read"/>.</param>
    public static Texture2D From(PicturePixels picture, bool isColor)
    {
        var texture = new Texture2D(picture.Width, picture.Height, TextureFormat.RGBA32, picture.Copies, !isColor, true) { hideFlags = HideFlags.DontUnloadUnusedAsset };
        var bytes = GCHandle.Alloc(picture.Bytes, GCHandleType.Pinned);
        try
        {
            texture.LoadRawTextureData(bytes.AddrOfPinnedObject(), picture.Bytes.Length);
            texture.Apply(false, true);
            return texture;
        }
        catch
        {
            Object.Destroy(texture);
            throw;
        }
        finally { bytes.Free(); }
    }
}
