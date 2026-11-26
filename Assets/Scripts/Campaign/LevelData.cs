using System;
using UnityEngine;

[CreateAssetMenu(fileName = "New Level", menuName = "Level Data", order = 550)]
public class LevelData : ScriptableObject
{
    public string LevelName;
    public string SpawnSetName;
    public bool skipIntro;
    public ActorData[] Enemies;
}
