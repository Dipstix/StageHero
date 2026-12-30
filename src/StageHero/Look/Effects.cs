using BepInEx;
using Il2CppInterop.Runtime;
using UnityEngine;

namespace StageHero.Look;

/// <summary>How much the moving looks may do on the graphics card.</summary>
public enum EffectWork { Auto, Full, Simple }

/// <summary>
/// Our own effects for the graphics card (see tools/effects), all in one file that is part of the mod. The game can only load such
/// a file from the disk, so it is written there first. If anything goes wrong there are no effects, and everything that wants
/// one has to do without.
/// </summary>
internal static class Effects
{
    private const string Resource = "StageHero.Effects.bundle";

    private const int SmallCard = 2500; // in MB. Such a card is old, or a part of the processor

    private static readonly Dictionary<string, Shader> Shaders = new();
    private static bool _isLoaded;

    /// <summary>Whether the effects should do less work.</summary>
    /// <returns>Null for a card that may be quick enough. Then the first songs will tell.</returns>
    public static bool? AreSimple(EffectWork work) => work switch { EffectWork.Full => false, EffectWork.Simple => true, _ => SystemInfo.graphicsMemorySize < SmallCard ? true : null };

    /// <summary>There is such an effect, and this graphics card can show it.</summary>
    /// <param name="name">Without "StageHero/", such as "Lane/Canyon".</param>
    public static bool Has(string name) => Find(name) is not null;

    /// <summary>A new material with the effect, or null if there is none. It stays in memory until it is destroyed.</summary>
    /// <inheritdoc cref="Has"/>
    public static Material? Make(string name) => Find(name) is { } shader ? new Material(shader) { hideFlags = HideFlags.HideAndDontSave } : null;

    private static Shader? Find(string name)
    {
        if (!_isLoaded)
        {
            _isLoaded = true; // also if it fails, or it would fail again in every frame
            try { Load(); }
            catch (Exception error) { Plugin.Logger.LogWarning($"Stage Hero's own effects do not work here, so what needs them looks plain. {error}"); }
        }

        return Shaders.TryGetValue(name, out var shader) && shader != null ? shader : null;
    }

    private static void Load()
    {
        var folder = Path.Combine(Paths.CachePath, "StageHero");
        Directory.CreateDirectory(folder);
        foreach (var old in Directory.GetFiles(folder, "effects-*.bundle"))
        {
            try { File.Delete(old); }
            catch (IOException) { } // another copy of the game has it open
        }

        var file = Path.Combine(folder, $"effects-{Environment.ProcessId}.bundle"); // of its own for each running game
        using (var from = typeof(Effects).Assembly.GetManifestResourceStream(Resource) ?? throw new InvalidOperationException("They are not in the mod."))
        {
            using var to = File.Create(file);
            from.CopyTo(to);
        }

        var bundle = AssetBundle.LoadFromFileAsync(file).assetBundle; // asking for it waits until it is there, which takes a few milliseconds
        if (bundle == null) throw new InvalidOperationException("The game cannot read them.");
        foreach (var asset in bundle.LoadAllAssetsAsync(Il2CppType.Of<Shader>()).allAssets)
        {
            var shader = asset.Cast<Shader>();
            shader.hideFlags = HideFlags.HideAndDontSave; // or the game would throw it away with the scene
            if (shader.isSupported) Shaders[shader.name.Replace("StageHero/", "")] = shader;
            else Plugin.Logger.LogWarning($"This graphics card cannot show the effect '{shader.name}'.");
        }

        Plugin.Logger.LogInfo($"{Shaders.Count} effects are ready.");
    }
}
