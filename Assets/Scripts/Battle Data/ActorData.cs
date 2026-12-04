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

    public Material GetSkin(int skinID) => SelectCosmetic(ColorVariations, skinID);
    public Sprite GetIcon(int iconID) => SelectCosmetic(Icon, iconID);

    private static T SelectCosmetic<T>(T[] options, int selectedID)
        where T : UnityEngine.Object
    {
        if (options == null || options.Length == 0) return null;
        if (selectedID >= 0 && selectedID < options.Length && options[selectedID] != null)
            return options[selectedID];
        return options[0];
    }
}

