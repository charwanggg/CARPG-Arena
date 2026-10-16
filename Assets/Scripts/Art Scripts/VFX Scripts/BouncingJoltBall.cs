using UnityEngine;
using UnityEngine.VFX;

public class BouncingJoltBall : MonoBehaviour
{
    [SerializeField] private VisualEffect lightningBallVFX;
    [SerializeField] private Transform target;

    void Update()
    {
        lightningBallVFX.SetVector3("TargetTransform_position", target.position);
        //lightningBallVFX.SetVector3("TargetTransform_angles", target.eulerAngles);
        this.transform.position = Vector3.zero;
        //lightningBallVFX.SetVector3("TargetTransform_scale", target.lossyScale);
    }
}
