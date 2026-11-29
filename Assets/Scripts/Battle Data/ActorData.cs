using System;
using UnityEngine;

[CreateAssetMenu(fileName = "New ActorData", menuName = "ActorDatas/ActorData", order = 500)]
public class ActorData : ScriptableObject
{
    [SerializeField] private string definitionID;
    public string DefinitionID => definitionID;
    public GameObject ModelPrefab;
    public GameObject Prefab; 
    public String Name;
    public Sprite[] Icon;
    public Material[] ColorVariations;
}

