using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

public class MapSpawns : MonoBehaviour
{
    public static MapSpawns Instance { get; private set; }
    public List<SpawnContext> SpawnContexts;   

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(this.gameObject);
            return;
        }
        Instance = this;
    } 

    public SpawnContext GetSpawnContext(string spawnSetName)
    {
        return SpawnContexts.Find(x => x.Name == spawnSetName);
    }
}

[System.Serializable]
public struct SpawnContext
{
    public string Name;
    public List<SpawnGroup> SpawnGroups;
}

[System.Serializable]
public struct SpawnGroup
{
    public List<Space> spaces;
}