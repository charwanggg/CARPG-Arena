using Unity.VisualScripting;
using UnityEngine;

public class CameraManager : MonoBehaviour
{
    [SerializeField] private Transform DefaultTransform;
    private static CameraManager instance;
    public static CameraManager Instance
    {
        get
        {
            return instance;
        }
    }
    void Awake()
    {
        if (instance == null)
        {
            instance = this;
        }
        else
        {
            Destroy(gameObject);
        }
    }

    public void FocusCamera(Transform camera, Vector3 location)
    {
        float angleDeg = Random.Range(0, 360);
        float angleRad = angleDeg * Mathf.Deg2Rad;

        float radius = Random.Range(3, 12);
        float x = Mathf.Cos(angleRad) * radius;
        float z = Mathf.Sin(angleRad) * radius;

        float yAngleDeg = Random.Range(20, 90) * Mathf.Deg2Rad;
        float y = Mathf.Sin(yAngleDeg) * radius;

        camera.position = new Vector3(x, y, z) + location;
        camera.LookAt(location + new Vector3(0, 2, 0));
    }

    
    public void CameraToDefault(Transform camera)
    {
        camera.SetPositionAndRotation(DefaultTransform.position, DefaultTransform.rotation);
    }
}
