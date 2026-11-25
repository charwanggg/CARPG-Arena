using System;
using UnityEngine;

[CreateAssetMenu(fileName = "New NPCEnemyData", menuName = "ActorDatas/NPCEnemyData", order = 500)]
public class NPCEnemyData : ActorData
{
    public String Name;
    public Sprite Icon;
    public Material material;
    public GameObject ModelPrefab;
}
