using System;
using UnityEngine;

[CreateAssetMenu(fileName = "New ActorData", menuName = "ActorDatas/ActorData", order = 500)]
public class ActorData : ScriptableObject
{
    public String Name;
    public Sprite Icon;
    public GameObject ModelPrefab;
    public GameObject Prefab; 
}

