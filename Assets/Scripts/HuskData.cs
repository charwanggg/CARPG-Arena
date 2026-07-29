using System;
using UnityEngine;

[CreateAssetMenu(fileName = "New HuskData", menuName = "HuskData", order = 600)]
public class HuskData : ScriptableObject
{
    public String Name;
    public Sprite Icon;
    public Material material;
    public AnimationClip idlePose; //Maybe Switch with struct later
}