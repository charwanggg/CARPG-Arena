using Unity.Mathematics;
using UnityEngine;

public class TokenCircle : MonoBehaviour
{
    [SerializeField] private Material[] materials;
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        
    }

    public void Initialize(int TeamID)
    {
        this.GetComponent<MeshRenderer>().material = materials[TeamID];
    }

    // Update is called once per frame
    void Update()
    {

    }
}
