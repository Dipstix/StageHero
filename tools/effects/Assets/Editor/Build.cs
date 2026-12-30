using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>Puts all shaders of this project in the one file that the mod loads.</summary>
public static class Build
{
    public static void Run()
    {
        PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.StandaloneWindows64, false);
        PlayerSettings.SetGraphicsAPIs(BuildTarget.StandaloneWindows64, new[] { GraphicsDeviceType.Direct3D11, GraphicsDeviceType.Direct3D12, GraphicsDeviceType.Vulkan });
        Directory.CreateDirectory("Out");
        var shaders = AssetDatabase.FindAssets("t:Shader", new[] { "Assets" }).Select(AssetDatabase.GUIDToAssetPath).Where(path => !path.Contains("/Editor/")).OrderBy(path => path).ToArray();
        var made = BuildPipeline.BuildAssetBundles("Out", new[] { new AssetBundleBuild { assetBundleName = "stagehero.effects", assetNames = shaders } },
            BuildAssetBundleOptions.ForceRebuildAssetBundle, BuildTarget.StandaloneWindows64);
        var broken = shaders.Where(path => ShaderUtil.ShaderHasError(AssetDatabase.LoadAssetAtPath<Shader>(path))).ToArray();
        foreach (var path in shaders) Debug.Log($"EFFECT {path} {(broken.Contains(path) ? "HAS ERRORS" : "is fine")}");
        EditorApplication.Exit(made == null || shaders.Length == 0 || broken.Length > 0 ? 1 : 0);
    }
}
