using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

public class SavedHusks : MonoBehaviour
{
    private const string FolderName = "SavedHusks";
    private const string StarterHusksMarkerName = ".starter-husks-initialized";

    [SerializeField] private List<TextAsset> starterHusks = new();
    private readonly List<HuskBuild> builds = new();

    public System.Action OnSavedHusksChanged;

    public static string SaveFolderPath => Path.Combine(Application.persistentDataPath, FolderName);
    public IReadOnlyList<HuskBuild> Builds => builds;

    private void Start()
    {
        LoadHusks();
    }

    private void LoadHusks()
    {
        string folder = SaveFolderPath;
        Directory.CreateDirectory(folder);
        SeedStarterHusks(folder);

        string[] files = Directory.GetFiles(folder, "*.json");
        Array.Sort(files, StringComparer.Ordinal);
        foreach (string file in files)
        {
            try
            {
                builds.Add(HuskBuild.FromJson(File.ReadAllText(file)));
            }
            catch (Exception e) when (e is ArgumentException || e is IOException || e is UnauthorizedAccessException)
            {
                Debug.LogWarning($"Could not load saved husk '{file}'. {e.Message}", this);
            }
        }

        OnSavedHusksChanged?.Invoke();
    }

    private void SeedStarterHusks(string folder)
    {
        string markerPath = Path.Combine(folder, StarterHusksMarkerName);
        if (starterHusks.Count == 0 || File.Exists(markerPath))
            return;

        try
        {
            foreach (TextAsset starterHusk in starterHusks)
                CopyStarterHusk(folder, starterHusk);

            using FileStream marker = File.Open(markerPath, FileMode.OpenOrCreate, FileAccess.Write, FileShare.ReadWrite);
        }
        catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
        {
            Debug.LogWarning($"Could not copy starter husks into '{folder}'. {e.Message}", this);
        }
    }

    private static void CopyStarterHusk(string folder, TextAsset starterHusk)
    {
        string destination = Path.Combine(folder, starterHusk.name + ".json");
        if (File.Exists(destination))
            return;

        // Publish only after the full JSON has been written.
        string temporaryPath = Path.Combine(folder, $"{Guid.NewGuid():N}.tmp");
        try
        {
            File.WriteAllText(temporaryPath, starterHusk.text);
            File.Move(temporaryPath, destination);
        }
        catch (IOException) when (File.Exists(destination))
        {
            // Another initializer already published this file.
        }
        finally
        {
            File.Delete(temporaryPath);
        }
    }
}
