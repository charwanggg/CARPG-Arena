using System.Collections;
using System.Collections.Generic;
using Unity.VisualScripting;
using UnityEngine;

public class CameraManager : MonoBehaviour
{
    [SerializeField] private Transform defaultTransform;
    public Transform Default => defaultTransform;
    [SerializeField] private Transform topDownTransform;
    public Transform TopDown => topDownTransform;
    [SerializeField] private Transform fakeCamera;
    public Transform ResolveView => fakeCamera;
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

    public void MoveCamera(Transform camera, Vector3 pos, Quaternion rot, float transitionDur)
    {
        StartCoroutine(LerpTransform(camera, pos, rot, transitionDur));
    }

    public void FocusCamera(List<Vector3> locations)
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

        float halfFovRad = 60f * 0.5f * Mathf.Deg2Rad;
        float aspect = 16f/9f;

        // Vertical
        float distanceV = maxDistToCenter / Mathf.Tan(halfFovRad);

        // Horizontal (since horizontal FOV is narrower)
        float horizHalfFov = Mathf.Atan(Mathf.Tan(halfFovRad) * aspect);
        float distanceH = maxDistToCenter / Mathf.Tan(horizHalfFov);

        float requiredDistance = Mathf.Max(distanceV, distanceH, minDistance);

        float angleDeg = Random.Range(0, 360);
        float angleRad = angleDeg * Mathf.Deg2Rad;

        float radius = Random.Range(requiredDistance + 3, 12);
        float x = Mathf.Cos(angleRad) * radius;
        float z = Mathf.Sin(angleRad) * radius;

        float yAngleDeg = Random.Range(20, 90) * Mathf.Deg2Rad;
        float y = Mathf.Sin(yAngleDeg) * radius;
        Vector3 targetPos = new Vector3(x, y, z) + centroid;
        Quaternion targetRot = Quaternion.LookRotation(
            centroid + new Vector3(0, 2, 0) - targetPos, Vector3.up);
        StartCoroutine(LerpTransform(fakeCamera.transform, targetPos, targetRot, 0.35f));
    }

    private IEnumerator LerpTransform(Transform camera, Vector3 targetPos, Quaternion targetRot, float duration)
    {
        Vector3 startPos = camera.position;
        Quaternion startRot = camera.rotation;

        float t = 0f;
        float t1 = t;
        while (t < 1f)
        {
            t += Time.deltaTime / duration;
            t1 = Mathf.SmoothStep(0f, 1f, t);

            camera.position = Vector3.Lerp(startPos, targetPos, t1);
            camera.rotation = Quaternion.Slerp(startRot, targetRot, t1);

            yield return null;
        }

        // Snap exactly at the end
        camera.position = targetPos;
        camera.rotation = targetRot;
    }
}

