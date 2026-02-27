using System.Collections;
using UnityEngine;

public class WeaponFollow : MonoBehaviour
{
    [SerializeField] private Transform target;
    [SerializeField] private Vector3 initialPosRight;
    [SerializeField] private Vector3 initialRotEulerRight;
    [SerializeField] private Vector3 initialPosLeft;
    [SerializeField] private Vector3 initialRotEulerLeft;
    private Vector3 offset;
    private Quaternion rotationOffset;
    private bool init = false;
    void Start()
    {
        //StartCoroutine(waitForAnim());
    }

    public void Initialize(Transform Hero, Transform Hand, int handID)
    {       
        if (handID == 0)
        {
            transform.localPosition = initialPosLeft;
            transform.localRotation = Quaternion.Euler(initialRotEulerLeft);
        } 
        else
        {
            transform.localPosition = initialPosRight;
            transform.localRotation = Quaternion.Euler(initialRotEulerRight);
        }
        target = Hand;
        offset = target.InverseTransformPoint(transform.position);
        rotationOffset = Quaternion.Inverse(target.rotation) * transform.rotation;
        
        transform.parent.SetParent(Hero);
        init = true;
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
