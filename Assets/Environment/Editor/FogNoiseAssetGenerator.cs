using UnityEditor;
using UnityEngine;

[InitializeOnLoad]
public static class FogNoiseAssetGenerator
{
    const string SettingsPath = "Assets/Environment/FogNoiseSettings.asset";
    const string TexturePath = "Assets/Environment/FogNoise.asset";
    const string MaterialPath = "Assets/Environment/FogTest.mat";

    static FogNoiseAssetGenerator()
    {
        EditorApplication.delayCall += GenerateIfMissing;
    }

    static void GenerateIfMissing()
    {
        if (EditorApplication.isCompiling || AssetDatabase.LoadAssetAtPath<Texture3D>(TexturePath) != null)
            return;

        Generate();
    }

    [MenuItem("CARPG/Generate Fog Noise")]
    public static void Generate()
    {
        var settings = AssetDatabase.LoadAssetAtPath<NoiseSettings>(SettingsPath);
        if (settings == null)
        {
            settings = ScriptableObject.CreateInstance<NoiseSettings>();
            AssetDatabase.CreateAsset(settings, SettingsPath);
        }

        var texture = NoiseGenerator.GenerateTexture(settings);
        var oldTexture = AssetDatabase.LoadAssetAtPath<Texture3D>(TexturePath);
        if (oldTexture == null)
        {
            AssetDatabase.CreateAsset(texture, TexturePath);
        }
        else
        {
            EditorUtility.CopySerialized(texture, oldTexture);
            Object.DestroyImmediate(texture);
            texture = oldTexture;
            EditorUtility.SetDirty(texture);
        }

        var material = AssetDatabase.LoadAssetAtPath<Material>(MaterialPath);
        if (material != null)
        {
            material.SetTexture("_FogNoise", texture);
            if (!material.HasFloat("_DensityThreshold") || material.GetFloat("_DensityThreshold") == 0f)
                material.SetFloat("_DensityThreshold", 0.55f);
            EditorUtility.SetDirty(material);
        }

        AssetDatabase.SaveAssets();
        Debug.Log($"Generated {texture.width}x{texture.height}x{texture.depth} FogNoise Texture3D at {TexturePath}.");
    }
}
