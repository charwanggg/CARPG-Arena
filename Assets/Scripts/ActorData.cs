using System;
using UnityEngine;

[CreateAssetMenu(fileName = "New ActorData", menuName = "ActorData", order = 500)]
public class ActorData : ScriptableObject
{
    public String Name;
    public Sprite Icon;
    public Material material;
    public GameObject ModelPrefab;
    public AnimationClip idlePose; //Maybe Switch with struct later
}

