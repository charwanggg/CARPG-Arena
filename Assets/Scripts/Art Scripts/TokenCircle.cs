using Unity.Mathematics;
using UnityEngine;

public class TokenCircle : MonoBehaviour
{
    [SerializeField] private Transform ModelContainer;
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
        if (ModelContainer.gameObject.activeSelf)
        {
            this.transform.position = new Vector3 (ModelContainer.position.x, this.transform.position.y, ModelContainer.position.z);
        }
        else
        {
            this.gameObject.SetActive(false);
        }
        
    }
}
