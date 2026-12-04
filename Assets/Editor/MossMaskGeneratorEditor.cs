using System.IO;
using UnityEditor;
using UnityEngine;

[CustomEditor(typeof(MossMaskGenerator))]
public class MossMaskGeneratorEditor : Editor
{
    public override void OnInspectorGUI()
    {
        DrawDefaultInspector();
        GUILayout.Space(10);

        if (!GUILayout.Button("Generate Moss Mask"))
            return;

        var generator = (MossMaskGenerator)target;
        string filename = serializedObject.FindProperty("filename").stringValue;
        string defaultName = string.IsNullOrWhiteSpace(filename)
            ? generator.name + "_MossMask"
            : Path.GetFileNameWithoutExtension(filename);

        string path = EditorUtility.SaveFilePanelInProject(
            "Save Moss Mask", defaultName, "png", "Choose where to save the mask.");
        if (string.IsNullOrEmpty(path))
            return;

        Texture2D mask = generator.GenerateMossMask();
        try
        {
            File.WriteAllBytes(path, mask.EncodeToPNG());
        }
        finally
        {
            DestroyImmediate(mask);
        }

        AssetDatabase.ImportAsset(path);
        var importer = (TextureImporter)AssetImporter.GetAtPath(path);
        importer.sRGBTexture = false;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.npotScale = TextureImporterNPOTScale.None;
        importer.wrapMode = TextureWrapMode.Clamp;
        importer.SaveAndReimport();

        EditorGUIUtility.PingObject(AssetDatabase.LoadAssetAtPath<Texture2D>(path));
    }
}
