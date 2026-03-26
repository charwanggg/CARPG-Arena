using UnityEngine;

public class SelfDestruct : MonoBehaviour
{
    public float DestroyAfter = 2f;
    private float startTime;
    void Start()
    {
        startTime = Time.time;
    }

    // Update is called once per frame
    void Update()
    {
        if (Time.time > startTime + DestroyAfter)
        {
            Destroy(this.gameObject);
        }
    }
}
