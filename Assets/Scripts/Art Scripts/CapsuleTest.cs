using UnityEngine;

public class CapsuleTest : MonoBehaviour
{
    [SerializeField, Min(0f)] private float knockOverForce = 5f;

    private Rigidbody capsuleRigidbody;

    private void Awake()
    {
        capsuleRigidbody = GetComponent<Rigidbody>();
    }

    public void KnockOver()
    {
        Vector3 forceDirection = transform.forward;
        Vector3 forcePosition = transform.position + 
                                transform.up * 2f;

        capsuleRigidbody.AddForceAtPosition(
            forceDirection * knockOverForce,
            forcePosition,
            ForceMode.Impulse);
    }

    void Update()
    {
        if (Input.GetKeyUp(KeyCode.P))
        {
            KnockOver();
        }
    }
}
