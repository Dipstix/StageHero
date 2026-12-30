using System.Runtime.InteropServices;
using UnityEngine;
using Object = UnityEngine.Object;

namespace StageHero.Shop;

/// <summary>The picture in the window of the shop. It is always the same one for the game, and only what is on it changes, so the page does not have to be drawn again for that.</summary>
internal sealed class LookPicture
{
    private Texture2D? _picture;

    /// <summary>Null if there never was one.</summary>
    public Texture? Picture => _picture;

    /// <param name="pixels">In the size of a <see cref="LaneFrame"/>, as it makes them.</param>
    public void Show(byte[] pixels)
    {
        if (_picture == null) _picture = new Texture2D(LaneFrame.Width, LaneFrame.Height, TextureFormat.RGBA32, false) { name = "Stage Hero look", wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.HideAndDontSave };
        var bytes = GCHandle.Alloc(pixels, GCHandleType.Pinned);
        try { _picture.LoadRawTextureData(bytes.AddrOfPinnedObject(), pixels.Length); }
        finally { bytes.Free(); }
        _picture.Apply(false, false);
    }

    public void Release()
    {
        if (_picture != null) Object.Destroy(_picture);
        _picture = null;
    }
}
