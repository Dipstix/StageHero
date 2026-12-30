using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Draws an effect to PNG files without the game, to look at it while it is being written:
/// Unity.exe -batchmode -projectPath . -executeMethod PicturePreview.Run -list pictures.txt (without -nographics).
/// Each line of the list is one picture: file, width, height, shader, and then names with a file, a number or four numbers,
/// such as _MainTex=painting.jpg _Clock=1,0,0,0. All with a | between them.
/// </summary>
public static class PicturePreview
{
    private static readonly Dictionary<string, Texture2D> Textures = new Dictionary<string, Texture2D>();

    public static void Run()
    {
        var code = 1;
        try
        {
            PlayerSettings.colorSpace = ColorSpace.Linear; // like the game
            var arguments = Environment.GetCommandLineArgs();
            foreach (var line in File.ReadAllLines(arguments[Array.IndexOf(arguments, "-list") + 1])) if (line.Trim() != "") Draw(line.Split('|'));
            code = 0;
        }
        catch (Exception error) { Debug.LogError("PREVIEW " + error); }
        EditorApplication.Exit(code);
    }

    private static void Draw(string[] parts)
    {
        var width = int.Parse(parts[1]);
        var height = int.Parse(parts[2]);
        var material = new Material(Shader.Find(parts[3]));
        for (var i = 4; i < parts.Length; i++)
        {
            var at = parts[i].IndexOf('=');
            var name = parts[i].Substring(0, at);
            var value = parts[i].Substring(at + 1);
            var numbers = value.Split(',');
            if (value.EndsWith(".png") || value.EndsWith(".jpg")) material.SetTexture(name, Read(value, isColor: name == "_MainTex" || name == "_Behind"));
            else if (numbers.Length == 1) material.SetFloat(name, Number(value));
            else material.SetVector(name, new Vector4(Number(numbers[0]), Number(numbers[1]), Number(numbers[2]), Number(numbers[3])));
        }

        var target = RenderTexture.GetTemporary(width, height, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
        Graphics.Blit(null, target, material);
        RenderTexture.active = target;
        var picture = new Texture2D(width, height, TextureFormat.RGB24, false);
        picture.ReadPixels(new Rect(0, 0, width, height), 0, 0);
        RenderTexture.active = null;
        RenderTexture.ReleaseTemporary(target);
        File.WriteAllBytes(parts[0], picture.EncodeToPNG());
        UnityEngine.Object.DestroyImmediate(picture);
        Debug.Log("PREVIEW " + parts[0]);
    }

    private static Texture2D Read(string file, bool isColor)
    {
        if (Textures.TryGetValue(file, out var known)) return known;
        var texture = new Texture2D(2, 2, TextureFormat.RGBA32, true, !isColor);
        texture.LoadImage(File.ReadAllBytes(file));
        texture.wrapMode = TextureWrapMode.Clamp;
        texture.filterMode = FilterMode.Trilinear;
        return Textures[file] = texture;
    }

    private static float Number(string text) => float.Parse(text, CultureInfo.InvariantCulture);
}
