using UnityEngine;

public class SceneTransitionGear : MonoBehaviour
{
    [SerializeField] private GameObject outerRing;
    [SerializeField] private float outerRingSpeed;
    [SerializeField] private GameObject innerRing;
    [SerializeField] private float innerRingSpeed;
    [SerializeField] private GameObject gear;
    [SerializeField] private float gearSpeed;
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        
    }

    // Update is called once per frame
    void Update()
    {
        outerRing.transform.Rotate(Vector3.forward * outerRingSpeed * Time.deltaTime);
        innerRing.transform.Rotate(Vector3.forward * innerRingSpeed * Time.deltaTime);
        gear.transform.Rotate(Vector3.forward * gearSpeed * Time.deltaTime);
    }
}
