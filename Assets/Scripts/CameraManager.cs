using System.Collections.Generic;
using Unity.VisualScripting;
using UnityEngine;

public class CameraManager : MonoBehaviour
{
    [SerializeField] private Transform DefaultTransform;
    public float minDistance = 3f;
    public float maxDistance = 30f;
    public int iterations = 20;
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

    public void FocusCamera(Camera camera, List<Vector3> locations)
    {
        if (locations == null || locations.Count == 0)
        {
            return;
        }

        Vector3 centroid = Vector3.zero;
        foreach (var p in locations)
        {
            centroid += p;
        }
        centroid /= locations.Count;

        float maxDistToCenter = 0f;
        foreach (var p in locations)
        {
            maxDistToCenter = Mathf.Max(maxDistToCenter, Vector3.Distance(centroid, p));
        }

        float halfFovRad = camera.fieldOfView * 0.5f * Mathf.Deg2Rad;
        float aspect = camera.aspect;

        // Vertical
        float distanceV = maxDistToCenter / Mathf.Tan(halfFovRad);

        // Horizontal (since horizontal FOV is narrower)
        float horizHalfFov = Mathf.Atan(Mathf.Tan(halfFovRad) * aspect);
        float distanceH = maxDistToCenter / Mathf.Tan(horizHalfFov);

        float requiredDistance = Mathf.Max(distanceV, distanceH, minDistance);

        float angleDeg = Random.Range(0, 360);
        float angleRad = angleDeg * Mathf.Deg2Rad;

        float radius = Random.Range(requiredDistance, 12);
        float x = Mathf.Cos(angleRad) * radius;
        float z = Mathf.Sin(angleRad) * radius;

        float yAngleDeg = Random.Range(20, 90) * Mathf.Deg2Rad;
        float y = Mathf.Sin(yAngleDeg) * radius;
        Vector3 dir = Vector3.Normalize(new Vector3(x, y, z));
        camera.transform.position = new Vector3(x, y, z) + centroid;
        camera.transform.LookAt(centroid + new Vector3(0, 2, 0));
    }

    private bool AllPointsVisible(Camera camera, List<Vector3> pts, Vector3 camPos, Quaternion camRot)
    {
        foreach (var p in pts)
            if (!IsPointVisible(camera, p, camPos, camRot))
                return false;
        return true;
    }

    private bool IsPointVisible(Camera camera, Vector3 point, Vector3 camPos, Quaternion camRot)
    {
        // Build custom view matrix
        Matrix4x4 view = Matrix4x4.TRS(camPos, camRot, Vector3.one).inverse;

        // Project point into clip space
        Vector3 worldToView = view.MultiplyPoint(point);
        Vector4 clip = camera.projectionMatrix * new Vector4(worldToView.x, worldToView.y, worldToView.z, 1f);

        // Behind camera?
        if (clip.w <= 0) return false;

        // Convert to NDC
        Vector3 ndc = new Vector3(clip.x, clip.y, clip.z) / clip.w;

        // Check NDC bounds
        return Mathf.Abs(ndc.x) <= 1f &&
               Mathf.Abs(ndc.y) <= 1f &&
               ndc.z >= -1f && ndc.z <= 1f;
    }

    
    public void CameraToDefault(Transform camera)
    {
        camera.SetPositionAndRotation(DefaultTransform.position, DefaultTransform.rotation);
    }
}
