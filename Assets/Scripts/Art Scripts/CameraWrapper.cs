using System.Collections;
using System.Collections.Generic;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.InputSystem;

public class CameraWrapper : MonoBehaviour
{
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    [SerializeField] private AnimationCurve defaultCurve;
    [SerializeField] private AnimationCurve easeInCurve;
    [SerializeField] private Camera mainCamera;
    [SerializeField] private Camera UICamera;
    [SerializeField] private float panSpeed = 0.02f;
    [SerializeField] private float panWASDSpeed = 1f;
    [SerializeField] private float scrollZoomSpeed = 10f;
    [SerializeField] private float minZoomDistance = 2f;
    [SerializeField] private float maxZoomDistance = 50f;
    // [SerializeField] private float rubberStrength = 8f;
    // [SerializeField] private float rubberDamping = 12f;
    [Header("Camera Movement")]
    public float maxMoveSpeed = 0.5f;
    public float maxRotateSpeed = 5f;
    public float transitionDur = 0.35f;
    public float orbitSpeed = 180f;
    [Header("Drift Settings")]
    public float driftAmplitude = 0.1f;   // How far the camera drifts
    public float driftSpeed = 0.5f;        // How fast it drifts
    private Transform CameraTransform => mainCamera.transform;
    public Camera main => mainCamera;
    private IBoardEntity assignedUnit;
    private Stack<CameraState> stateStack;
    private Coroutine active;
    private float CameraChangeCD = 2f;
    private float lastCameraChange = 0f;
    private float range = 1f;
    private float zoomDist;
    private Vector3 targetPos;
    private Vector3 targetDir;
    private CameraState currentState
    {
        get => _currentState;
        set
        {
            if (_currentState == CameraState.FreeControl && value != CameraState.FreeControl)
            {
                lastStateZoom = zoomDist;
            }
            _currentState = value;
            
        }
    }
    private float lastStateZoom;
    
    private CameraState _currentState;
    private PlayerController pc;
    public void Initialize(PlayerController p)
    {
        pc = p;
        assignedUnit = p.AssignedCharacter;
        stateStack = new Stack<CameraState>();

        DuelManager.Instance.OnResolvablePrepared += (r) =>
        {
            if (!this.gameObject.activeSelf) return;   
            currentState = CameraState.Resolving;
            HandleCameraWork(r);
        };
        DuelManager.Instance.OnTurnPrompted
         += (c) =>
        {
            if (!this.gameObject.activeSelf) return;    
            active = StartCoroutine(CameraPointCoroutine(BattleField.Instance.BoardToWorldSpace(c.BoardPosition)));
        };

        DuelManager.Instance.OnTurnPrompted += (c) =>
        {
            currentState = CameraState.FreeControl;
        };

        DuelManager.Instance.OnSpecialCameraEvent += (sce) =>
        {
            if (!this.gameObject.activeSelf) return;
            HandleSpecialCameraEvent(sce);
        };

        pc.OnHeroChange += PanTo;
            
        targetPos = BattleField.Instance.BoardToWorldSpace(assignedUnit.BoardPosition);
        targetDir = this.transform.forward;
        zoomDist = maxZoomDistance;
        this.transform.position = targetPos + targetDir * -zoomDist;
        currentState = CameraState.FreeControl;
    }

    public void PanTo(IBoardEntity unit)
    {
        if (!gameObject.activeSelf) return;
        if (currentState != CameraState.FreeControl) return;

        if (active != null)
        {
            StopCoroutine(active);
            ResetTargetPosToCurrent();
        }

        active = StartCoroutine(
            CameraPointCoroutine(BattleField.Instance.BoardToWorldSpace(unit.BoardPosition)));
    }

    // Update is called once per frame
    void Update()
    {
        if (currentState == CameraState.FreeControl)
        {
            UpdateCameraPosition();
        }   
    }
    private Vector2 lastMousePos = new Vector2(-1, -1);

    public void UpdateCameraPosition()
    {
        float minX = BattleField.Instance.xBounds.x;
        float maxX = BattleField.Instance.xBounds.y;
        float minZ = BattleField.Instance.zBounds.x;
        float maxZ = BattleField.Instance.zBounds.y;
        Vector3 correction = Vector3.zero;
        targetPos = new Vector3(
            Mathf.Clamp(targetPos.x, minX, maxX),
            targetPos.y,
            Mathf.Clamp(targetPos.z, minZ, maxZ)
        );

        this.transform.position = targetPos + targetDir * -zoomDist;
    }

    public void HandleMouseDown(Vector2 pos)
    {
        lastMousePos = pos;
    }
    public void HandleMouseMove(Vector2 pos)
    {
        if (currentState != CameraState.FreeControl) return;
        Vector2 delta = pos - lastMousePos;
        lastMousePos = pos;

        // Move opposite of mouse drag
        Vector3 movement = new Vector3(
            -delta.x * panSpeed,
            0f,
            -delta.y * panSpeed
        );

        targetPos += movement;

        lastMousePos = pos;
    }

    private Vector3 panVelocity;
    private float acceleration = 150f;
    private float deceleration = 300f;
    public void HandleCameraMove(Vector2 dir)
    {
        dir.Normalize();

        Vector3 targetVelocity = new Vector3(dir.x, 0, dir.y) * panWASDSpeed * zoomDist;
        float rate = dir.magnitude > 0 ? acceleration : deceleration;
        panVelocity = Vector3.MoveTowards(panVelocity, targetVelocity, rate * Time.deltaTime);
        targetPos += panVelocity * Time.deltaTime;
    }

    public void HandleZoom(float zoomAmount)
    {
        if (currentState != CameraState.FreeControl) return;
        zoomDist -= zoomAmount * scrollZoomSpeed * Time.deltaTime;
        zoomDist = Mathf.Clamp(zoomDist, minZoomDistance, maxZoomDistance);
    }

    private void HandleSpecialCameraEvent(SpecialCameraEvent sce)
    {
        currentState = CameraState.Resolving;
        FocusCameraPanAndZoomOut(sce.LocationsToFocus, sce.timeBeforeZoomOut);
    }




    private IEnumerator CameraPointCoroutine(Vector3 position)
    {
        Vector3 endTarget =  new Vector3(position.x, 0, position.z);
        Vector3 startCameraPosition = transform.position;
        Vector3 endCameraPosition = endTarget + targetDir * -zoomDist;
        Quaternion startCameraRotation = transform.rotation;
        Quaternion endCameraRotation = Quaternion.LookRotation(targetDir);
        currentState = CameraState.Resolving;


        float t = 0f;
        float t1 = t;
        float duration = 0.5f;
        while (t < 1f)
        {
            t += Time.deltaTime / duration;
            t1 = easeInCurve.Evaluate(t);
            transform.position = Vector3.Lerp(startCameraPosition, endCameraPosition, t1);
            transform.rotation = Quaternion.Slerp(startCameraRotation, endCameraRotation, t1);

            yield return null;
        }
        targetPos = endTarget;
        transform.SetPositionAndRotation(endCameraPosition, endCameraRotation);

        currentState = CameraState.FreeControl;
        active = null;
    }



    public void FocusCameraPan(HashSet<Vector3> locations, float timeBeforeRelease = 1f)
    {
        if (locations == null || locations.Count == 0) return;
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
        float halfFovRad = mainCamera.fieldOfView * 0.5f * Mathf.Deg2Rad;

        float height = pc.PlayerCanvas.MainCanvas.GetComponent<RectTransform>().rect.height;
        float halfheight = height/2;
        float shortheight = halfheight - 250f;

        float verticalHalfFov = mainCamera.fieldOfView * Mathf.Deg2Rad * 0.5f;
        float h = halfheight / Mathf.Sin(verticalHalfFov);
        float actualVerticalHalfFov = Mathf.Atan(shortheight / h);
        
        float horizHalfFov = Mathf.Atan(Mathf.Tan(halfFovRad) * mainCamera.aspect);
        float halfFov  = Mathf.Min(horizHalfFov, actualVerticalHalfFov);

        float radius = Mathf.Clamp(maxDistToCenter / Mathf.Sin(halfFov), minZoomDistance, maxZoomDistance);

        zoomDist = radius;
        targetPos = centroid;

        Vector3 cameraPos = targetPos + targetDir * -zoomDist;
        Quaternion cameraRot = Quaternion.LookRotation(targetDir);

        StartCoroutine(FocusCameraCoroutine(cameraPos, cameraRot, timeBeforeRelease));
    }

    public void FocusCameraPanAndZoomOut(List<Vector3> locations, float timeBeforeRelease = 1f)
    {
        if (locations == null || locations.Count == 0) return;

        float previousZoomDist = zoomDist;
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

        float halfFovRad = mainCamera.fieldOfView * 0.5f * Mathf.Deg2Rad;

        float height = pc.PlayerCanvas.MainCanvas.GetComponent<RectTransform>().rect.height;
        float halfheight = height / 2f;
        float shortheight = halfheight - 250f;

        float verticalHalfFov = mainCamera.fieldOfView * Mathf.Deg2Rad * 0.5f;
        float h = halfheight / Mathf.Sin(verticalHalfFov);
        float actualVerticalHalfFov = Mathf.Atan(shortheight / h);

        float horizHalfFov = Mathf.Atan(Mathf.Tan(halfFovRad) * mainCamera.aspect);
        float halfFov = Mathf.Min(horizHalfFov, actualVerticalHalfFov);

        zoomDist = Mathf.Clamp(maxDistToCenter / Mathf.Sin(halfFov), minZoomDistance, maxZoomDistance);
        targetPos = centroid;

        Vector3 cameraPos = targetPos + targetDir * -zoomDist;
        Quaternion cameraRot = Quaternion.LookRotation(targetDir);

        //currentState = CameraState.Focusing;
        StartCoroutine(FocusCameraPanAndZoomOutCoroutine(
            cameraPos,
            cameraRot,
            timeBeforeRelease));
    }

    private IEnumerator FocusCameraPanAndZoomOutCoroutine(
        Vector3 focusPosition,
        Quaternion focusRotation,
        float timeBeforeRelease)
    {
        yield return StartCoroutine(LerpTransform(
            transform,
            focusPosition,
            focusRotation,
            transitionDur));

        if (timeBeforeRelease > 0f)
        {
            yield return new WaitForSeconds(timeBeforeRelease);
            RestoreLastFreeControl();
        }
    }

    public void RestoreLastFreeControl()
    {
        StartCoroutine(RestoreFreeControlCor());
    }

    private IEnumerator RestoreFreeControlCor()
    {
        zoomDist = Mathf.Clamp(lastStateZoom, minZoomDistance, maxZoomDistance);
        Vector3 zoomedOutPosition = targetPos + targetDir * -zoomDist;

        yield return StartCoroutine(LerpTransform(
            transform,
            zoomedOutPosition,
            Quaternion.LookRotation(targetDir),
            transitionDur));

        currentState = CameraState.FreeControl;
    }

    public void FocusCameraCinematic(HashSet<Vector3> locations, float releaseTimeAfterFocus = -1f)
    {
        if (locations == null || locations.Count == 0) return;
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

        float halfFovRad = mainCamera.fieldOfView * 0.5f * Mathf.Deg2Rad;

        float height = pc.PlayerCanvas.MainCanvas.GetComponent<RectTransform>().rect.height;
        float halfheight = height/2;
        float shortheight = halfheight - 250f;

        float verticalHalfFov = mainCamera.fieldOfView * Mathf.Deg2Rad * 0.5f;
        float h = halfheight / Mathf.Sin(verticalHalfFov);
        float actualVerticalHalfFov = Mathf.Atan(shortheight / h);
        
        float horizHalfFov = Mathf.Atan(Mathf.Tan(halfFovRad) * mainCamera.aspect);
        float halfFov  = Mathf.Min(horizHalfFov, actualVerticalHalfFov);
        
        float width = pc.PlayerCanvas.MainCanvas.GetComponent<RectTransform>().rect.width;

        float radius = Mathf.Clamp(maxDistToCenter / Mathf.Sin(halfFov), minZoomDistance, maxZoomDistance);

        float t = Mathf.Clamp(maxDistToCenter / (8 * 1.73205f * BattleField.Instance.meter), 0f, 1f);
        // Debug.Log("Lowerbound t: " + t + " radius: " + radius + " max dist to center " + maxDistToCenter);
        float lowerbound = Mathf.Lerp(30, 60, t);
        // Debug.Log("Radius " + radius + " Lower " + lowerbound);

        float pitchDeg =  Random.Range(lowerbound, 75f);
        float pitchRad = pitchDeg * Mathf.Deg2Rad;

        float yawDeg = Random.Range(-15f, 15f);
        if (yawDeg < 10 && yawDeg > 0) {yawDeg = 0; }
        if (yawDeg > -10 && yawDeg < 0) {yawDeg = 0; }
        float yawRad = yawDeg * Mathf.Deg2Rad;

        float x = Mathf.Sin(yawRad) * Mathf.Cos(pitchRad) * radius;
        float y = Mathf.Sin(pitchRad) * radius;
        float z = -Mathf.Cos(yawRad) * Mathf.Cos(pitchRad) * radius;

        Vector3 lookDir = new Vector3(x, y, z).normalized;
        Vector3 tp = centroid + lookDir * radius;

        Quaternion tr = Quaternion.LookRotation(-lookDir, Vector3.up);

        if (active != null)
        {
            StopCoroutine(active);
        }
        currentState = CameraState.Focusing;

        active = StartCoroutine(FocusCameraCoroutine(tp, tr, releaseTimeAfterFocus));
    }

    private IEnumerator FocusCameraCoroutine(
        Vector3 targetPosition,
        Quaternion targetRotation,
        float releaseTimeAfterFocus)
    {
        yield return StartCoroutine(LerpTransform(
            transform,
            targetPosition,
            targetRotation,
            transitionDur));

        if (releaseTimeAfterFocus > 0f)
        {
            yield return new WaitForSeconds(releaseTimeAfterFocus);
            currentState = CameraState.FreeControl;
        }
    }

    public void FocusCameraOffsetForReactions(HashSet<Vector3> locations)
    {
        if (locations == null || locations.Count == 0) return;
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

        float halfFovRad = mainCamera.fieldOfView * 0.5f * Mathf.Deg2Rad;

        float height = pc.PlayerCanvas.MainCanvas.GetComponent<RectTransform>().rect.height;
        float halfheight = height/2;
        float shortheight = halfheight - 250f;

        float verticalHalfFov = mainCamera.fieldOfView * Mathf.Deg2Rad * 0.5f;
        float h = halfheight / Mathf.Sin(verticalHalfFov);
        float actualVerticalHalfFov = Mathf.Atan(shortheight / h);
        
        float horizHalfFov = Mathf.Atan(Mathf.Tan(halfFovRad) * mainCamera.aspect);
        float halfFov  = Mathf.Min(horizHalfFov, actualVerticalHalfFov);
        
        float width = pc.PlayerCanvas.MainCanvas.GetComponent<RectTransform>().rect.width;

        float ratio = 0.9f;
        float radius = Mathf.Clamp(maxDistToCenter / (Mathf.Sin(halfFov)), minZoomDistance, maxZoomDistance);

        Vector3 focus = centroid - new Vector3(1, 0, 0) * maxDistToCenter - new Vector3(0, 0, 1);
        if (active != null)
        {
            StopCoroutine(active);
        }
        currentState = CameraState.Focusing;
        active = StartCoroutine(PointAndZoomCoroutine(focus, radius * ratio));
    }
    private IEnumerator PointAndZoomCoroutine(Vector3 position, float zoom, float transitionTime = 0.35f)
    {
        zoomDist = Mathf.Clamp(zoom, minZoomDistance, maxZoomDistance);
        targetPos = position;

        Vector3 cameraPos = targetPos + targetDir * -zoomDist;
        Quaternion cameraRot = Quaternion.LookRotation(targetDir);

        yield return StartCoroutine(LerpTransform(this.transform, cameraPos, cameraRot, transitionTime));
        currentState = CameraState.FreeControl;
    }
    


    float lastCameraChangeTime;
    private HashSet<Vector3> lastCriticalLocations = new HashSet<Vector3>();
    void HandleCameraWork(IResolvable r)
    {
        HashSet<Vector3> locations = new HashSet<Vector3>();

        if (r is SpecialCameraRule spr)
        {
            locations.AddRange(spr.CriticalLocations);
        }
        else
        {
            if (r is SimpleAction a)
            {
                locations = GetCriticalLocations(a);
            }
            
            if (r is EventOnActor ct)
            {
                locations.Add(BattleField.Instance.BoardToWorldSpace(ct.ActionUser.BoardPosition));
            }
        }
        
        if (!lastCriticalLocations.SetEquals(locations) || Time.time > lastCameraChange + 3f)
        {
            lastCameraChange = Time.time;
            lastCriticalLocations = new HashSet<Vector3>(locations);
            FocusCameraCinematic(locations);
        }
        else
        {
            Debug.Log("Same shot, no change");
        }     

        // if (Time.time > lastCameraChange + 2f)
        // {
            
        //     lastCameraChange = Time.time;
        // }
        
    }
    public static HashSet<Vector3> GetCriticalLocations(SimpleAction action, bool includeActorCurrent = true)
    {
        HashSet<Vector3> locations = new HashSet<Vector3>();
        if (includeActorCurrent) locations.Add(BattleField.Instance.BoardToWorldSpace(action.ActionUser.BoardPosition));
        
        if (action is Movement m)
        {
            foreach (Vector2Int v in m.path)
            {
                locations.Add(BattleField.Instance.BoardToWorldSpace(v));
            }
        }
        foreach (IActionBit bit in action.Bits)
        {
            if (bit is SingleTargetHit sth)
            {
                locations.Add(sth.Target.ObjectTransform.position);
            }
            if (bit is AOEHit aoe)
            {
                foreach (Vector2Int v in aoe.TargetSpaces)
                {
                    locations.Add(BattleField.Instance.BoardToWorldSpace(v));
                }
            }
            if (bit is MoveBit mb)
            {
                locations.Add(BattleField.Instance.BoardToWorldSpace(mb.destination));
            }
        }

        if (action.Bits.Count == 0 && action is SingleTarget st)
        {
            locations.Add(BattleField.Instance.BoardToWorldSpace(st.Target.BoardPosition));
        }
        return locations;
    }

    private void ResetTargetPosToCurrent()
    {
        targetPos = this.transform.position + targetDir * zoomDist;
    }

    private IEnumerator LerpTransform(Transform moved, Vector3 targetPos, Quaternion targetRot, float duration)
    {
        Vector3 startPos = moved.position;
        Quaternion startRot = moved.rotation;

        float distance = Vector3.Distance(startPos, targetPos);
        float angle = Quaternion.Angle(startRot, targetRot);

        float requiredTimeMove = distance / maxMoveSpeed;
        float requiredTimeRot = angle / maxRotateSpeed;

        duration = Mathf.Max(duration, Mathf.Max(requiredTimeMove, requiredTimeRot));

        DuelManager.Instance.AddFillerTime(duration * 0.5f);

        float t = 0f;
        float t1 = t;
        while (t < 1f)
        {
            t += Time.deltaTime / duration;
            t1 = defaultCurve.Evaluate(t);
            moved.position = Vector3.Lerp(startPos, targetPos, t1);
            moved.rotation = Quaternion.Slerp(startRot, targetRot, t1);

            yield return null;
        }

        // Snap exactly at the end
        moved.position = targetPos;
        moved.rotation = targetRot;
        active = null;
    }

    // private bool AreAllPointsInView(List<Vector3> points, float radius = 1f)
    // {
    //     Plane[] planes = GeometryUtility.CalculateFrustumPlanes(mainCamera);

    //     foreach (Vector3 point in points)
    //     {
    //         if (!IsSphereInFrustum(planes, point, radius))
    //             return false;
    //     }

    //     return true;
    // }    
    // private static bool IsSphereInFrustum(Plane[] planes, Vector3 center, float radius)
    // {
    //     foreach (Plane plane in planes)
    //     {
    //         // Distance from sphere center to plane
    //         float distance = plane.GetDistanceToPoint(center);

    //         // If sphere is completely outside this plane
    //         if (distance < radius)
    //             return false;
    //     }

    //     return true;
    // }

}


public enum CameraState
{
    Resolving,
    FreeControl,
    Focusing,
}

public interface SpecialCameraRule
{
    List<Vector3> CriticalLocations {get;}
}
