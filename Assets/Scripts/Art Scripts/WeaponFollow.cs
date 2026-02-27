using System.Collections;
using UnityEngine;

public class WeaponFollow : MonoBehaviour
{
    [SerializeField] private Transform target;
    [SerializeField] private Vector3 initialPos;
    [SerializeField] private Vector3 initialRotEuler;
    private Vector3 offset;
    private Quaternion rotationOffset;
    private bool init = false;
    void Start()
    {
        StartCoroutine(waitForAnim());
    }

    private IEnumerator waitForAnim()
    {
        yield return new WaitForEndOfFrame();
        offset = target.InverseTransformPoint(transform.position);
        rotationOffset = Quaternion.Inverse(target.rotation) * transform.rotation;
        init = true;
    }

    // Update is called once per frame
    void Update()
    {
        if (init)
        {
            transform.position = target.TransformPoint(offset);
            transform.rotation = target.rotation * rotationOffset;  
        }
    }
}
