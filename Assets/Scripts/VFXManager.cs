using System.Collections.Generic;
using UnityEngine;

public class VFXManager : MonoBehaviour
{
    public static VFXManager Instance => _instance;
    private static VFXManager _instance;
    [SerializeField] private List<VFXData> VFXDatas;

    void Awake()
    {
        _instance = this;
    }
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        
    }

    // Update is called once per frame
    void Update()
    {
        
    }

    public GameObject GetVFXByName(string name)
    {
        VFXData data = VFXDatas.Find(a => a.name == name);
        return data.gameObject;
    }
}

[System.Serializable]

public struct VFXData
{
    public string name;
    public GameObject gameObject;
}
