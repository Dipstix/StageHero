using Il2CppInterop.Runtime.InteropTypes.Arrays;
using UnityEngine;

namespace StageHero.Look;

/// <summary>The mod's own picture: a radio signal as a row of bars, after the story's "The Last Signal".</summary>
internal static class Signal
{
    private static Texture2D? _picture;

    /// <summary>How tall a bar of the moving signal is, from 0 to 1.</summary>
    /// <param name="place">Where the bar is, from 0 on the left to 1 on the right.</param>
    public static float Height(float place, float time)
    {
        var waves = 0.5 * Math.Sin(place * 23 + time * 7) + 0.3 * Math.Sin(place * 57 - time * 11) + 0.2 * Math.Sin(place * 91 + time * 17);
        var middle = Math.Sin(place * Math.PI); // strongest in the middle, nothing at the ends
        return (float)(middle * middle * (0.35 + 0.65 * Math.Abs(waves)));
    }

    /// <summary>From blue on the left to orange on the right.</summary>
    public static Color ColorAt(float place) => Color.Lerp(Colors.Blue, Colors.Orange, Math.Clamp(place * 2f - 0.5f, 0f, 1f));

    /// <summary>Draws the signal as a row of bars around the middle of an area.</summary>
    /// <param name="time">Move it by changing this, or leave it out for a signal that stands still.</param>
    /// <param name="least">How tall the lowest bars are.</param>
    /// <param name="color">The colour of each bar, counted from 0, at its place from 0 to 1.</param>
    public static void Draw(Sheet sheet, Rect area, int bars, float least, Func<int, float, Color> color, float time = 1.7f)
    {
        var pitch = area.width / bars;
        for (var i = 0; i < bars; i++)
        {
            var place = (i + 0.5f) / bars;
            var height = least + Height(place, time) * Math.Max(0f, area.height - least);
            sheet.Fill(new Rect(area.x + (i + 0.2f) * pitch, area.y + (area.height - height) / 2f, pitch * 0.6f, height), color(i, place));
        }
    }

    /// <summary>A still picture of the signal for the main menu.</summary>
    public static Texture Picture()
    {
        const int width = 520, height = 210, pitch = 10, bar = 6;
        if (_picture != null) return _picture;

        var pixels = new Il2CppStructArray<Color32>(width * height);
        for (var y = 0; y < height; y++)
        {
            for (var x = 0; x < width; x++)
            {
                var place = (x / pitch * pitch + bar / 2f) / width;
                var fromMiddle = Math.Abs(y - height / 2f) / (height * 0.44f);
                var on = x % pitch < bar && fromMiddle < Math.Max(Height(place, 1.7f), 0.015f);
                var background = Color.Lerp(new Color(0.01f, 0.012f, 0.03f), new Color(0.03f, 0.07f, 0.20f), 1f - Math.Min(1f, Math.Abs(place - 0.5f) * 2f));
                var signal = ColorAt(place);
                pixels[y * width + x] = on ? Color.Lerp(signal, background, fromMiddle * 0.6f) : background;
            }
        }

        _picture = new Texture2D(width, height, TextureFormat.RGBA32, false) { hideFlags = HideFlags.HideAndDontSave, wrapMode = TextureWrapMode.Clamp };
        _picture.SetPixels32(pixels);
        _picture.Apply();
        return _picture;
    }
}
