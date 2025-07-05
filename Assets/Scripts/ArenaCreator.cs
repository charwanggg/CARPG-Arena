using UnityEngine;

public class ArenaCreator : MonoBehaviour
{
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    [SerializeField] private int size;
    [SerializeField] private float w;
    [SerializeField] private GameObject cube1;
    [SerializeField] private GameObject cube2;
    void Start()
    {
        for(int i = this.transform.childCount - 1; i >= 0; i--)
        {
            Destroy(this.transform.GetChild(i).gameObject);
        }

        for (int i = -1 * size / 2; i < size / 2; i++) {
            if (i % 2 == 0) {
                Instantiate(cube1, new Vector3(i, 0, 0), Quaternion.identity, this.transform);
                Instantiate(cube1, new Vector3(i, 0, -w), Quaternion.identity, this.transform);
                Instantiate(cube1, new Vector3(i, 0, w), Quaternion.identity, this.transform);
            } else {
                Instantiate(cube2, new Vector3(i, 0, 0), Quaternion.identity, this.transform);
                Instantiate(cube2, new Vector3(i, 0, -w), Quaternion.identity, this.transform);
                Instantiate(cube2, new Vector3(i, 0, w), Quaternion.identity, this.transform);
            }
        }
    }

    // Update is called once per frame
    void Update()
    {
        
    }
}
