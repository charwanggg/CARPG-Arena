using System.Collections;
using UnityEngine;
using UnityEngine.XR;

public class WeaponFollow : MonoBehaviour
{
    [SerializeField] private Transform Handle;
    [SerializeField] private Transform target;
    [SerializeField] private bool FlipForDiffHands;
    [SerializeField] private Vector3 perSideEulerRot;
    private Vector3 offset;
    private Quaternion rotationOffset;
    private bool init = false;
    void Start()
    {
        //StartCoroutine(waitForAnim());
    }

    public void Initialize(Transform Hero, Transform Hand, int handID)
    {       
        if (Handle == null) return;
        Quaternion rotationDelta = Hand.rotation * Quaternion.Inverse(Handle.rotation);
        transform.rotation = rotationDelta * transform.rotation;

        Vector3 positionDelta = Hand.position - Handle.position;
        transform.position += positionDelta;

        target = Hand;

        offset = target.InverseTransformPoint(transform.position);
        rotationOffset = Quaternion.Inverse(target.rotation) * transform.rotation;
        
        if (handID == 1 && !FlipForDiffHands)
        {
            rotationOffset *= Quaternion.Euler(0, 180, 0);
        }

        rotationOffset *=  Quaternion.Euler((handID == 1 ? -1 : 1) * perSideEulerRot);

        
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
    void LateUpdate()
    {
        if (init)
        {
            transform.position = target.TransformPoint(offset);
            transform.rotation = target.rotation * rotationOffset;  
            Handle.transform.position = target.TransformPoint(offset);
            Handle.transform.rotation = target.rotation * rotationOffset;  
        }
    }
}
