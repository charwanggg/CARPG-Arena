using System.Collections;
using System.Collections.Generic;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.InputSystem;

public class CameraWrapper : MonoBehaviour
{
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    [SerializeField] private AnimationCurve animationCurve;
    [SerializeField] private Camera mainCamera;
    [SerializeField] private Camera UICamera;
    [Header("Camera Movement")]
    public float maxMoveSpeed = 6f;
    public float maxRotateSpeed = 90f;
    public float transitionDur = 0.35f;
    public float minDistance = 3f;
    public float maxDistance = 30f;
    public float orbitSpeed = 180f;
    [Header("Drift Settings")]
    public float driftAmplitude = 0.1f;   // How far the camera drifts
    public float driftSpeed = 0.5f;        // How fast it drifts
    private Transform CameraTransform => mainCamera.transform;
    public Camera main => mainCamera;
    private IBoardEntity assignedUnit;
    private Stack<CameraView> stateStack;
    private Coroutine active;
    private bool isDrifting = true;
    private bool isResolving = false; 
    private bool isFreeControl = false;
    float seedX;
    float seedY;
    private float CameraChangeCD = 2f;
    private float lastCameraChange = 0f;
    private float range = 1f;
    public void Initialize(IBoardEntity au)
    {
        assignedUnit = au;
        stateStack = new Stack<CameraView>();

        DuelManager.Instance.OnResolvable += (r) =>
        {
            isResolving = true;
            HandleCameraWork(r);
            
        };
        DuelManager.Instance.OnResolutionEnded += (c) =>
        {
            isResolving = false;
            Reset();
        };
        seedX = Random.Range(0f, 1000f);
        seedY = Random.Range(0f, 1000f);

        // Quaternion targetRot = assignedUnit.ObjectTransform.rotation;
        // targetRot *= Quaternion.Euler(21f, 90f, 0f);
        // Vector3 localPos = new Vector3(-9f, 5f, 0f);
        // this.transform.position = assignedUnit.ObjectTransform.TransformPoint(localPos);
        // this.transform.rotation = targetRot;
        range = 2f;
        Quaternion targetRot = assignedUnit.ObjectTransform.rotation;
        targetRot *= Quaternion.Euler(40f, 67f, 0f);
        Vector3 localPos = new Vector3(-6.4f, 9f, -1.56f)  + new Vector3(-2.2f, 2f, -1f) * range;
        this.transform.position = assignedUnit.ObjectTransform.TransformPoint(localPos);
        this.transform.rotation = targetRot;
        //Temporary
    }

    public void Reset()
    {
        stateStack = new Stack<CameraView>();
        if (active != null)
        {
            StopCoroutine(active);
            active = null;
        }
        GoToView(CameraView.Default);
    }

    public void BackToPrev()
    {
        if (stateStack.Count > 1)
        {
            CameraView nextView = stateStack.Pop();
            SetCameraViewTo(stateStack.Peek());
        } 
    }
    public void CopyTopView()
    {
        GoToView(stateStack.Peek());
    }

    public void GoToView(int i)
    {
        GoToView((CameraView)i);
    }

    public void GoToView(CameraView cv)
    {
        if (!isResolving && gameObject.activeSelf)
        {
            stateStack.Push(cv);
            SetCameraViewTo(cv);
        }
    }

    public void SetRange(float r)
    {
        range = Mathf.Clamp(r, 0, 5);
    }
    private void SetCameraViewTo(CameraView cv)
    {
        if (active != null)
        {
            StopCoroutine(active);
            active = null;
        }
        switch (cv)
        {
            case CameraView.Default: CameraBehindRightAndUp(); break; //CameraBehindCharacterCenter(); break;
            case CameraView.TopLeft: CameraBehindLeftAndUp(); break;
            case CameraView.TopRight: CameraBehindRightAndUp(); break;
            case CameraView.BehindCharLeft: CameraBehindCharacterLeft(); break;
            case CameraView.BehindCharRight: CameraBehindCharacterRight(); break;
            case CameraView.InFrontChar: CameraInFrontOfCharacter(); break;
            case CameraView.CombatResolution: active = StartCoroutine(LerpTransform(this.transform, CameraManager.Instance.TopDown.position, CameraManager.Instance.TopDown.rotation, 0.35f, false)); break;
        }
    }
    
    void Start()
    {
        
    }

    // Update is called once per frame
    void Update()
    {
        if (isDrifting)
        {
            float t = Time.time * driftSpeed;

            float offsetX = (Mathf.PerlinNoise(seedX, t) - 0.5f) * 2f;
            float offsetY = (Mathf.PerlinNoise(seedY, t) - 0.5f) * 2f;

            Vector3 driftOffset = new Vector3(
                offsetX * driftAmplitude,
                offsetY * driftAmplitude,
                0f
            );

            CameraTransform.localPosition = driftOffset;
        }

        if (isFreeControl)
        {
            if (Input.GetMouseButton(0))
            {
                float mouseX = Input.GetAxis("Mouse X");
                float angle = mouseX * orbitSpeed * Time.deltaTime;

                // Rotate camera around center on world Y axis
                transform.RotateAround(assignedUnit.ObjectTransform.position, Vector3.up, angle);
            }
        }

        if (Input.GetKeyDown(KeyCode.M) && mainCamera.gameObject.activeSelf)
        {
            List<Vector3> vs = new List<Vector3>() { BattleField.BoardToWorldSpace(assignedUnit.BoardPosition)};
            Debug.Log(AreAllPointsInView(vs));
        }
    }
    private void CameraBehindLeftAndUp()
    {
        if (active != null)
        {
            StopCoroutine(active);
            active = null;
        }
        Quaternion targetRot = assignedUnit.ObjectTransform.rotation;
        targetRot *= Quaternion.Euler(40f, 114f, 0f);
        Vector3 localPos = new Vector3(-6.4f, 9f, 1.56f) + new Vector3(-2.2f, 2f, 1f) * range;;
        active = StartCoroutine(LerpTransform(this.transform, assignedUnit.ObjectTransform.TransformPoint(localPos)
                            , targetRot, transitionDur, true));
        range = 1f;
    }
    private void CameraBehindRightAndUp()
    {
        if (active != null)
        {
            StopCoroutine(active);
            active = null;
        } 
        Quaternion targetRot = assignedUnit.ObjectTransform.rotation;
        targetRot *= Quaternion.Euler(40f, 67f, 0f);
        Vector3 localPos = new Vector3(-6.4f, 9f, -1.56f)  + new Vector3(-2.2f, 2f, -1f) * range;
        active = StartCoroutine(LerpTransform(this.transform, assignedUnit.ObjectTransform.TransformPoint(localPos)
                            , targetRot, transitionDur, true));
        range = 1f;
    }
    
    

    private void CameraBehindCharacterCenter()
    {
        if (active != null)
        {
            StopCoroutine(active);
            active = null;
        } 
        Quaternion targetRot = assignedUnit.ObjectTransform.rotation;
        targetRot *= Quaternion.Euler(21f, 90f, 0f);
        Vector3 localPos = new Vector3(-9f, 5f, 0f);
        active = StartCoroutine(LerpTransform(this.transform, assignedUnit.ObjectTransform.TransformPoint(localPos)
                            , targetRot, transitionDur, false));
    }

    private void CameraBehindCharacterLeft()
    {
        if (active != null)
        {
            StopCoroutine(active);
            active = null;
        } 
        Quaternion targetRot = assignedUnit.ObjectTransform.rotation;
        targetRot *= Quaternion.Euler(5f, 114f, 0f);
        Vector3 localPos = new Vector3(-3.84f, 3f, 1.56f);
        active = StartCoroutine(LerpTransform(this.transform, assignedUnit.ObjectTransform.TransformPoint(localPos)
                            , targetRot, transitionDur, false));
    }

    private void CameraBehindCharacterRight()
    {
        if (active != null)
        {
            StopCoroutine(active);
            active = null;
        } 
        Quaternion targetRot = assignedUnit.ObjectTransform.rotation;
        targetRot *= Quaternion.Euler(5f, 67f, 0f);
        Vector3 localPos = new Vector3(-3.84f, 3f, -1.56f);
        active = StartCoroutine(LerpTransform(this.transform, assignedUnit.ObjectTransform.TransformPoint(localPos)
                            , targetRot, transitionDur, false));
    }

    private void CameraInFrontOfCharacter()
    {
        if (active != null)
        {
            StopCoroutine(active);
            active = null;
        } 
        Quaternion targetRot = assignedUnit.ObjectTransform.rotation;
        targetRot *= Quaternion.Euler(10f, -60f, 0f);
        Vector3 localPos = new Vector3(4f, 2.42f, -1.45f);
        active = StartCoroutine(LerpTransform(this.transform, assignedUnit.ObjectTransform.TransformPoint(localPos)
                            , targetRot, transitionDur, false));
    }

    private IEnumerator LerpTransform(Transform moved, Vector3 targetPos, Quaternion targetRot, float duration, bool b)
    {
        Vector3 startPos = moved.position;
        Quaternion startRot = moved.rotation;

        float distance = Vector3.Distance(startPos, targetPos);
        float angle = Quaternion.Angle(startRot, targetRot);

        float requiredTimeMove = distance / maxMoveSpeed;
        float requiredTimeRot = angle / maxRotateSpeed;

        duration = Mathf.Max(duration, Mathf.Max(requiredTimeMove, requiredTimeRot));

        float t = 0f;
        float t1 = t;
        while (t < 1f)
        {
            t += Time.deltaTime / duration;
            t1 = Mathf.SmoothStep(0f, 1f, t);

            moved.position = Vector3.Lerp(startPos, targetPos, t1);
            moved.rotation = Quaternion.Slerp(startRot, targetRot, t1);

            yield return null;
        }

        // Snap exactly at the end
        moved.position = targetPos;
        moved.rotation = targetRot;
        isFreeControl = false;
    }

    private bool AreAllPointsInView(List<Vector3> points, float radius = 1f)
    {
        Plane[] planes = GeometryUtility.CalculateFrustumPlanes(mainCamera);

        foreach (Vector3 point in points)
        {
            if (!IsSphereInFrustum(planes, point, radius))
                return false;
        }

        return true;
    }

    private static bool IsSphereInFrustum(Plane[] planes, Vector3 center, float radius)
    {
        foreach (Plane plane in planes)
        {
            // Distance from sphere center to plane
            float distance = plane.GetDistanceToPoint(center);

            // If sphere is completely outside this plane
            if (distance < radius)
                return false;
        }

        return true;
    }

    public void FocusCamera(List<Vector3> locations)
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

        float halfFovRad = 60f * 0.5f * Mathf.Deg2Rad;
        float aspect = mainCamera.aspect;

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
        StartCoroutine(LerpTransform(this.transform, targetPos, targetRot, 0.35f, false));
    }

    void HandleCameraWork(IResolvable r)
    {
        List<Vector3> locations = new List<Vector3>();
        if (r is IAction)
        {
            IAction a = (IAction)r;
            locations.Add(BattleField.BoardToWorldSpace(a.Actor.BoardPosition));
        }
        if (r is Movement)
        {
            Movement m = (Movement)r;
            locations.Add(BattleField.BoardToWorldSpace(m.Destination));
        }
        if (r is SingleTarget st)
        {
            locations.Add(BattleField.BoardToWorldSpace(st.Target.BoardPosition));
        }
        if (r is RectangleAOE)
        {
            
        }

        bool needsChange = !AreAllPointsInView(locations);

        //if (mainCamera.gameObject.activeSelf) Debug.Log("NEEDS CHANGE: " + needsChange);
        if ((Time.time > lastCameraChange + CameraChangeCD || needsChange) && this.gameObject.activeSelf)
        {
            FocusCamera(locations);
            lastCameraChange = Time.time;
        }
    }
}


public enum CameraView
{
    Default,
    TopLeft,
    TopRight,
    BehindCharLeft,
    BehindCharRight,
    InFrontChar,
    CombatResolution,
}