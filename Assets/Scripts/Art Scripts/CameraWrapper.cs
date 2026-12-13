using System.Collections;
using System.Collections.Generic;
using System.Linq;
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
    [Header("Focus Framing")]
    [SerializeField, Min(0f)] private float bottomUiPixels = 400f;
    [SerializeField, Min(0f)] private float focusLeftPaddingPixels = 32f;
    [SerializeField, Min(0f)] private float focusRightPaddingPixels = 32f;
    [SerializeField, Min(0f)] private float focusTopPaddingPixels = 32f;
    [SerializeField, Min(0f)] private float focusBottomPaddingPixels = 32f;
    [SerializeField, Min(0f)] private float focusWorldPadding = 1f;
    [SerializeField, Min(0f)] private float reactionFocusLeftPaddingPixels = 800f;
    [SerializeField, Min(1)] private int reactionFocusMaxRecenterIterations = 6;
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
    [Header("Shake Settings")]
    [SerializeField] private float baseShakeDuration = 0.25f;
    [SerializeField] private float shakeStrength = 8f;
    [SerializeField] private float shakeSpeed = 60f;
    [Header("Stacking")]
    [SerializeField] private float maxShakeDuration = 1.5f;
    private float remainingShakeTime;
    private Vector3 originalCameraLocalPosition;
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

        DuelManager.Instance.OnBeginResolve += () =>
        {
            if (!gameObject.activeSelf) return;
            if (active != null)
            {
                StopCoroutine(active);
                active = null;
            }
            currentState = CameraState.Resolving;
        };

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

        DuelManager.Instance.OnCameraShake +=() => {
            SetShake(true);
        };
        DuelManager.Instance.OnCameraShakeEnd +=() => {
            SetShake(false);
        };
        pc.OnHeroChange += PanTo;
            
        targetPos = BattleField.Instance.BoardToWorldSpace(assignedUnit.BoardPosition);
        targetDir = this.transform.forward;
        zoomDist = maxZoomDistance;
        UpdateCameraPosition();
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

    public void SetShake(bool on)
    {
        if (on)
        {
            Shake();
        }
        else if (remainingShakeTime > 0f)
        {
            remainingShakeTime = 0f;
            CameraTransform.localPosition = originalCameraLocalPosition;
        }
    }

    public void Shake()
    {
        if (!isActiveAndEnabled) return;

        if (remainingShakeTime <= 0f)
            originalCameraLocalPosition = CameraTransform.localPosition;

        remainingShakeTime = Mathf.Min(remainingShakeTime + baseShakeDuration, maxShakeDuration);
    }

    private void LateUpdate()
    {
        if (remainingShakeTime <= 0f) return;

        if (remainingShakeTime <= Time.unscaledDeltaTime)
        {
            SetShake(false);
            return;
        }

        remainingShakeTime -= Time.unscaledDeltaTime;
        float intensity = Mathf.Clamp01(remainingShakeTime / baseShakeDuration);
        float x = Mathf.Sin(Time.unscaledTime * shakeSpeed) * shakeStrength * intensity;
        float y = Random.Range(-1f, 1f) * shakeStrength * 0.35f * intensity;

        // Convert the tally's pixel offsets to camera-local units at the focus distance.
        float unitsPerPixel = 2f * zoomDist * Mathf.Tan(mainCamera.fieldOfView * 0.5f * Mathf.Deg2Rad)
            / Mathf.Max(1, mainCamera.pixelHeight);
        CameraTransform.localPosition = originalCameraLocalPosition + new Vector3(x, y, 0f) * unitsPerPixel;
    }

    private void OnDisable()
    {
        SetShake(false);
    }

    private Vector2 lastMousePos = new Vector2(-1, -1);

    public void UpdateCameraPosition()
    {
        targetPos = ClampTargetToArena(targetPos);
        transform.position = targetPos - targetDir * zoomDist;
    }

    private static Vector3 ClampTargetToArena(Vector3 target)
    {
        float minX = BattleField.Instance.xBounds.x;
        float maxX = BattleField.Instance.xBounds.y;
        float minZ = BattleField.Instance.zBounds.x;
        float maxZ = BattleField.Instance.zBounds.y;
        return new Vector3(
            Mathf.Clamp(target.x, minX, maxX),
            target.y,
            Mathf.Clamp(target.z, minZ, maxZ));
    }

    public void HandleMouseDown(Vector2 pos)
    {
        lastMousePos = pos;
    }
    public void HandleMouseMove(Vector2 pos)
    {
        Vector2 delta = pos - lastMousePos;
        lastMousePos = pos;
        if (currentState != CameraState.FreeControl) return;

        // Move opposite of mouse drag
        Vector3 movement = new Vector3(
            -delta.x * panSpeed,
            0f,
            -delta.y * panSpeed
        );

        targetPos += movement;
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
        FocusCameraPanAndZoomOut(
            sce.LocationsToFocus, sce.timeBeforeZoomOut, sce.ReleaseAtFocus);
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



    private readonly struct FocusPose
    {
        public readonly Vector3 Position;
        public readonly Quaternion Rotation;
        public readonly float Distance;
        public readonly Vector3 Centroid;
        public readonly float AnchorSlopeX;
        public readonly float AnchorSlopeY;

        public FocusPose(
            Vector3 position,
            Quaternion rotation,
            float distance,
            Vector3 centroid,
            float anchorSlopeX,
            float anchorSlopeY)
        {
            Position = position;
            Rotation = rotation;
            Distance = distance;
            Centroid = centroid;
            AnchorSlopeX = anchorSlopeX;
            AnchorSlopeY = anchorSlopeY;
        }
    }

    private FocusPose CalculateFocusPose(
        ICollection<Vector3> locations,
        Quaternion cameraRotation,
        Vector2 composition,
        float additionalLeftPaddingPixels = 0f)
    {
        if (locations == null || locations.Count == 0)
        {
            throw new System.ArgumentException(
                "At least one focus location is required.",
                nameof(locations));
        }

        composition.x = Mathf.Clamp01(composition.x);
        composition.y = Mathf.Clamp01(composition.y);

        Vector3 centroid = Vector3.zero;
        foreach (Vector3 location in locations)
        {
            centroid += location;
        }
        centroid /= locations.Count;

        float boundingRadius = 0f;
        foreach (Vector3 location in locations)
        {
            boundingRadius = Mathf.Max(
                boundingRadius,
                Vector3.Distance(centroid, location));
        }
        boundingRadius += focusWorldPadding;

        Rect safeViewport = GetFocusSafeViewport(additionalLeftPaddingPixels);
        float anchorViewportX = Mathf.Lerp(
            safeViewport.xMin,
            safeViewport.xMax,
            composition.x);
        float anchorViewportY = Mathf.Lerp(
            safeViewport.yMin,
            safeViewport.yMax,
            composition.y);

        float tanVerticalHalfFov = Mathf.Tan(
            mainCamera.fieldOfView * 0.5f * Mathf.Deg2Rad);
        float horizontalScale = tanVerticalHalfFov * mainCamera.aspect;

        float leftSlope = ViewportToSlope(safeViewport.xMin, horizontalScale);
        float rightSlope = ViewportToSlope(safeViewport.xMax, horizontalScale);
        float bottomSlope = ViewportToSlope(safeViewport.yMin, tanVerticalHalfFov);
        float topSlope = ViewportToSlope(safeViewport.yMax, tanVerticalHalfFov);
        float anchorSlopeX = ViewportToSlope(anchorViewportX, horizontalScale);
        float anchorSlopeY = ViewportToSlope(anchorViewportY, tanVerticalHalfFov);

        float requiredDistance = minZoomDistance;
        requiredDistance = Mathf.Max(
            requiredDistance,
            DistanceRequiredForPlane(boundingRadius, anchorSlopeX, leftSlope));
        requiredDistance = Mathf.Max(
            requiredDistance,
            DistanceRequiredForPlane(boundingRadius, anchorSlopeX, rightSlope));
        requiredDistance = Mathf.Max(
            requiredDistance,
            DistanceRequiredForPlane(boundingRadius, anchorSlopeY, bottomSlope));
        requiredDistance = Mathf.Max(
            requiredDistance,
            DistanceRequiredForPlane(boundingRadius, anchorSlopeY, topSlope));

        requiredDistance = Mathf.Max(
            requiredDistance,
            boundingRadius + mainCamera.nearClipPlane);

        Vector3 cameraForward = cameraRotation * Vector3.forward;
        Vector3 cameraRight = cameraRotation * Vector3.right;
        Vector3 cameraUp = cameraRotation * Vector3.up;

        Vector3 cameraPosition = centroid
            - cameraForward * requiredDistance
            - cameraRight * (anchorSlopeX * requiredDistance)
            - cameraUp * (anchorSlopeY * requiredDistance);

        return new FocusPose(
            cameraPosition,
            cameraRotation,
            requiredDistance,
            centroid,
            anchorSlopeX,
            anchorSlopeY);
    }

    private Rect GetFocusSafeViewport(float additionalLeftPaddingPixels = 0f)
    {
        Rect pixelRect = mainCamera.pixelRect;

        float left = pixelRect.xMin
            + focusLeftPaddingPixels
            + Mathf.Max(0f, additionalLeftPaddingPixels);
        float right = pixelRect.xMax - focusRightPaddingPixels;
        float bottom = Mathf.Max(pixelRect.yMin, bottomUiPixels)
            + focusBottomPaddingPixels;
        float top = pixelRect.yMax - focusTopPaddingPixels;

        if (right <= left || top <= bottom)
        {
            Debug.LogWarning(
                $"Camera focus safe area is invalid for a {pixelRect.width}x{pixelRect.height} " +
                $"viewport with {bottomUiPixels}px of bottom UI.");

            left = Mathf.Clamp(left, pixelRect.xMin, pixelRect.xMax - 1f);
            right = Mathf.Clamp(right, left + 1f, pixelRect.xMax);
            bottom = Mathf.Clamp(bottom, pixelRect.yMin, pixelRect.yMax - 1f);
            top = Mathf.Clamp(top, bottom + 1f, pixelRect.yMax);
        }

        return Rect.MinMaxRect(
            (left - pixelRect.xMin) / pixelRect.width,
            (bottom - pixelRect.yMin) / pixelRect.height,
            (right - pixelRect.xMin) / pixelRect.width,
            (top - pixelRect.yMin) / pixelRect.height);
    }

    private static float ViewportToSlope(float viewportCoordinate, float projectionScale)
    {
        float normalizedDeviceCoordinate = viewportCoordinate * 2f - 1f;
        return normalizedDeviceCoordinate * projectionScale;
    }

    private static float DistanceRequiredForPlane(
        float sphereRadius,
        float anchorSlope,
        float boundarySlope)
    {
        float slopeDifference = Mathf.Abs(anchorSlope - boundarySlope);
        if (slopeDifference <= Mathf.Epsilon)
        {
            return float.PositiveInfinity;
        }

        return sphereRadius
            * Mathf.Sqrt(1f + boundarySlope * boundarySlope)
            / slopeDifference;
    }

    private static Vector3 CalculateFocusTargetPosition(FocusPose pose, float distance)
    {
        Vector3 cameraRight = pose.Rotation * Vector3.right;
        Vector3 cameraUp = pose.Rotation * Vector3.up;

        return pose.Centroid
            - cameraRight * (pose.AnchorSlopeX * distance)
            - cameraUp * (pose.AnchorSlopeY * distance);
    }

    private bool IsInsideReactionSafeViewport(
        Vector3 point,
        Vector3 cameraPosition,
        Quaternion cameraRotation,
        Rect safeViewport)
    {
        Vector3 cameraSpace = Quaternion.Inverse(cameraRotation) * (point - cameraPosition);
        if (cameraSpace.z <= mainCamera.nearClipPlane) return false;

        float verticalScale = Mathf.Tan(mainCamera.fieldOfView * 0.5f * Mathf.Deg2Rad);
        float horizontalScale = verticalScale * mainCamera.aspect;
        float slopeX = cameraSpace.x / cameraSpace.z;
        float slopeY = cameraSpace.y / cameraSpace.z;

        return slopeX >= ViewportToSlope(safeViewport.xMin, horizontalScale)
            && slopeX <= ViewportToSlope(safeViewport.xMax, horizontalScale)
            && slopeY >= ViewportToSlope(safeViewport.yMin, verticalScale)
            && slopeY <= ViewportToSlope(safeViewport.yMax, verticalScale);
    }

    private bool ReactionLocationsFit(
        ICollection<Vector3> locations,
        Vector3 reactorLocation,
        Vector3 cameraPosition,
        Quaternion cameraRotation,
        Rect safeViewport)
    {
        if (!IsInsideReactionSafeViewport(
            reactorLocation, cameraPosition, cameraRotation, safeViewport)) return false;

        foreach (Vector3 location in locations)
        {
            if (!IsInsideReactionSafeViewport(
                location, cameraPosition, cameraRotation, safeViewport)) return false;
        }

        return true;
    }

    public void FocusCameraPan(HashSet<Vector3> locations, float timeBeforeRelease = 1f)
    {
        if (locations == null || locations.Count == 0) return;

        Quaternion cameraRotation = Quaternion.LookRotation(targetDir, Vector3.up);
        FocusPose pose = CalculateFocusPose(
            locations,
            cameraRotation,
            new Vector2(0.5f, 0.5f));

        zoomDist = pose.Distance;
        targetPos = CalculateFocusTargetPosition(pose, zoomDist);

        if (active != null)
        {
            StopCoroutine(active);
        }

        active = StartCoroutine(FocusCameraCoroutine(
            pose.Position,
            pose.Rotation,
            timeBeforeRelease));
    }

    public void FocusCameraPanAndZoomOut(
        List<Vector3> locations,
        float timeBeforeRelease = 1f,
        bool releaseAtFocus = false)
    {
        if (locations == null || locations.Count == 0) return;

        Quaternion cameraRotation = Quaternion.LookRotation(targetDir, Vector3.up);
        FocusPose pose = CalculateFocusPose(
            locations,
            cameraRotation,
            new Vector2(0.5f, 0.5f));

        zoomDist = pose.Distance;

        Vector3 focusPosition = pose.Position;
        if (releaseAtFocus)
        {
            targetPos = ClampTargetToArena(CalculateFocusTargetPosition(pose, zoomDist));
            focusPosition = targetPos - targetDir * zoomDist;
        }
        else
        {
            float restoreZoom = Mathf.Clamp(lastStateZoom, minZoomDistance, maxZoomDistance);
            targetPos = CalculateFocusTargetPosition(pose, restoreZoom);
        }

        if (active != null)
        {
            StopCoroutine(active);
        }

        active = StartCoroutine(FocusCameraPanAndZoomOutCoroutine(
            focusPosition,
            pose.Rotation,
            timeBeforeRelease,
            releaseAtFocus));
    }

    private IEnumerator FocusCameraPanAndZoomOutCoroutine(
        Vector3 focusPosition,
        Quaternion focusRotation,
        float timeBeforeRelease,
        bool releaseAtFocus)
    {
        yield return LerpTransform(
            transform,
            focusPosition,
            focusRotation,
            transitionDur,
            addFillerTime: !releaseAtFocus);

        if (releaseAtFocus)
        {
            ResetTargetPosToCurrent();
            panVelocity = Vector3.zero;
            currentState = CameraState.FreeControl;
        }
        else if (timeBeforeRelease > 0f)
        {
            yield return new WaitForSeconds(timeBeforeRelease);
            yield return RestoreFreeControlCor();
        }

        active = null;
    }

    public void RestoreLastFreeControl()
    {
        if (active != null)
        {
            StopCoroutine(active);
        }
        active = StartCoroutine(RestoreFreeControlCor());
    }

    private IEnumerator RestoreFreeControlCor()
    {
        zoomDist = Mathf.Clamp(lastStateZoom, minZoomDistance, maxZoomDistance);
        Vector3 zoomedOutPosition = targetPos + targetDir * -zoomDist;

        yield return LerpTransform(
            transform,
            zoomedOutPosition,
            Quaternion.LookRotation(targetDir),
            transitionDur);

        currentState = CameraState.FreeControl;
        active = null;
    }

    public void FocusCameraCinematic(HashSet<Vector3> locations, float releaseTimeAfterFocus = -1f)
    {
        if (locations == null || locations.Count == 0) return;

        FocusPose pose = CalculateCinematicFocusPose(locations);

        if (active != null)
        {
            StopCoroutine(active);
        }
        currentState = CameraState.Focusing;

        active = StartCoroutine(FocusCameraCoroutine(
            pose.Position,
            pose.Rotation,
            releaseTimeAfterFocus));
    }

    private FocusPose CalculateCinematicFocusPose(HashSet<Vector3> locations)
    {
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

        float t = Mathf.Clamp(maxDistToCenter / (8 * 1.73205f * BattleField.Instance.meter), 0f, 1f);
        float lowerbound = Mathf.Lerp(30, 60, t);

        float pitchDeg =  Random.Range(lowerbound, 75f);
        float pitchRad = pitchDeg * Mathf.Deg2Rad;

        float yawDeg = Random.Range(-15f, 15f);
        if (yawDeg < 10 && yawDeg > 0) {yawDeg = 0; }
        if (yawDeg > -10 && yawDeg < 0) {yawDeg = 0; }
        float yawRad = yawDeg * Mathf.Deg2Rad;

        float x = Mathf.Sin(yawRad) * Mathf.Cos(pitchRad);
        float y = Mathf.Sin(pitchRad);
        float z = -Mathf.Cos(yawRad) * Mathf.Cos(pitchRad);

        Vector3 lookDir = new Vector3(x, y, z).normalized;
        Quaternion cameraRotation = Quaternion.LookRotation(-lookDir, Vector3.up);
        return CalculateFocusPose(
            locations,
            cameraRotation,
            new Vector2(0.5f, 0.5f));
    }

    private IEnumerator FocusCameraCoroutine(
        Vector3 targetPosition,
        Quaternion targetRotation,
        float releaseTimeAfterFocus)
    {
        yield return LerpTransform(
            transform,
            targetPosition,
            targetRotation,
            transitionDur);

        if (releaseTimeAfterFocus > 0f)
        {
            yield return new WaitForSeconds(releaseTimeAfterFocus);
            currentState = CameraState.FreeControl;
        }

        active = null;
    }

    public void FocusCameraOffsetForReactions(HashSet<Vector3> locations, Vector3 reactorLocation)
    {
        if (locations == null || locations.Count == 0) return;

        Quaternion cameraRotation = Quaternion.LookRotation(targetDir, Vector3.up);
        FocusPose pose = CalculateFocusPose(
            locations,
            cameraRotation,
            new Vector2(0.5f, 0.5f),
            reactionFocusLeftPaddingPixels);

        zoomDist = Mathf.Min(pose.Distance, maxZoomDistance);
        targetPos = CalculateFocusTargetPosition(pose, zoomDist);
        if (pose.Distance > maxZoomDistance)
        {
            Rect safeViewport = GetFocusSafeViewport(reactionFocusLeftPaddingPixels);
            Vector3 center = pose.Centroid;
            Vector3 centroidTarget = targetPos;
            Vector3 cameraForward = pose.Rotation * Vector3.forward;
            bool locationsFit = false;

            // The bounding sphere can overestimate the needed zoom, so check the
            // actual points before shifting the shot toward the reactor.
            for (int i = 0; i < Mathf.Max(1, reactionFocusMaxRecenterIterations); i++)
            {
                Vector3 candidateTarget = centroidTarget + (center - pose.Centroid);
                Vector3 candidatePosition = candidateTarget - cameraForward * zoomDist;
                if (ReactionLocationsFit(
                    locations, reactorLocation, candidatePosition, pose.Rotation, safeViewport))
                {
                    targetPos = candidateTarget;
                    locationsFit = true;
                    break;
                }

                center = Vector3.Lerp(center, reactorLocation, 0.5f);
            }

            if (!locationsFit)
            {
                targetPos = centroidTarget + (reactorLocation - pose.Centroid);
            }
        }
        Vector3 focusPosition = targetPos - (pose.Rotation * Vector3.forward) * zoomDist;

        if (active != null)
        {
            StopCoroutine(active);
        }
        currentState = CameraState.Focusing;
        active = StartCoroutine(PointToFocusAndReleaseCoroutine(
            focusPosition,
            pose.Rotation));
    }

    private IEnumerator PointToFocusAndReleaseCoroutine(
        Vector3 position,
        Quaternion rotation,
        float transitionTime = 0.35f)
    {
        yield return LerpTransform(
            transform,
            position,
            rotation,
            transitionTime);

        currentState = CameraState.FreeControl;
        active = null;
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
            // if (Random.value < 0.5f && locations.Count > 0)
            // {
            //     FocusPose pose = CalculateCinematicFocusPose(locations);
            //     if (active != null)
            //     {
            //         StopCoroutine(active);
            //         active = null;
            //     }
            //     currentState = CameraState.Focusing;
            //     transform.SetPositionAndRotation(pose.Position, pose.Rotation);
            //     return;
            // }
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

            //Add some more weight to the destination
            locations.Add(BattleField.Instance.BoardToWorldSpace(m.Destination));
            locations.Add(BattleField.Instance.BoardToWorldSpace(m.Destination));

        }
        foreach (IActionBit bit in action.Bits)
        {
            if (bit is SingleTargetHit sth)
            {
                locations.Add(sth.Target.ObjectTransform.position);
            }
            if (bit is AOEHit aoe)
            {
                foreach (Vector3 v in aoe.GetAllThreatenedTargets().Select(t => t.ObjectTransform.position))
                {
                    locations.Add(v);
                }
                // foreach (Vector2Int v in aoe.TargetSpaces)
                // {
                //     locations.Add(BattleField.Instance.BoardToWorldSpace(v));
                // }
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

    private IEnumerator LerpTransform(
        Transform moved,
        Vector3 targetPos,
        Quaternion targetRot,
        float duration,
        bool addFillerTime = true)
    {
        Vector3 startPos = moved.position;
        Quaternion startRot = moved.rotation;

        float requiredTimeMove = Vector3.Distance(startPos, targetPos) / maxMoveSpeed;
        float requiredTimeRot = Quaternion.Angle(startRot, targetRot) / maxRotateSpeed;
        duration = Mathf.Max(duration, Mathf.Max(requiredTimeMove, requiredTimeRot));

        if (addFillerTime)
        {
            DuelManager.Instance.AddFillerTime(duration * 0.5f);
        }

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
