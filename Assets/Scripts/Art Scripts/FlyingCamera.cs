using UnityEngine;

public class FlyingCamera : MonoBehaviour
{
    [SerializeField, Min(0f)] private float moveSpeed = 10f;
    [SerializeField, Min(0f)] private float mouseSensitivity = 2f;
    [SerializeField, Tooltip("World-space center of the orbit.")] private Vector3 orbitCenter;
    [SerializeField, Tooltip("Orbit speed in degrees per second around the world Y axis.")] private float orbitSpeed = 30f;

    private bool isOrbiting;
    private float yaw;
    private float pitch;

    private void OnEnable()
    {
        Vector3 angles = transform.eulerAngles;
        yaw = angles.y;
        pitch = Mathf.DeltaAngle(0f, angles.x);
        LockCursor();
    }

    private void OnDisable()
    {
        if (Cursor.lockState == CursorLockMode.Locked)
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }
    }

    private void Update()
    {
        if (Input.GetKeyDown(KeyCode.Escape))
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }
        else if (Cursor.lockState != CursorLockMode.Locked && Input.GetMouseButtonDown(0))
        {
            LockCursor();
        }

        if (Input.GetKeyDown(KeyCode.O))
        {
            isOrbiting = !isOrbiting;
        }

        if (!isOrbiting && Cursor.lockState == CursorLockMode.Locked)
        {
            yaw += Input.GetAxis("Mouse X") * mouseSensitivity;
            pitch = Mathf.Clamp(pitch - Input.GetAxis("Mouse Y") * mouseSensitivity, -89f, 89f);
            transform.rotation = Quaternion.Euler(pitch, yaw, 0f);
        }

        Vector3 movement = Vector3.zero;
        if (Input.GetKey(KeyCode.W)) movement += transform.forward;
        if (Input.GetKey(KeyCode.S)) movement -= transform.forward;
        if (Input.GetKey(KeyCode.D)) movement += transform.right;
        if (Input.GetKey(KeyCode.A)) movement -= transform.right;
        if (Input.GetKey(KeyCode.E)) movement += Vector3.up;
        if (Input.GetKey(KeyCode.Q)) movement -= Vector3.up;

        transform.position += movement.normalized * moveSpeed * Time.deltaTime;

        if (isOrbiting)
        {
            Vector3 offset = transform.position - orbitCenter;
            Quaternion step = Quaternion.AngleAxis(orbitSpeed * Time.deltaTime, Vector3.up);
            Vector3 rotatedOffset = step * offset;
            transform.position = orbitCenter + rotatedOffset;

            if (rotatedOffset.x != 0f || rotatedOffset.z != 0f)
            {
                yaw = Mathf.Atan2(-rotatedOffset.x, -rotatedOffset.z) * Mathf.Rad2Deg;
                transform.rotation = Quaternion.Euler(pitch, yaw, 0f);
            }
        }
    }

    private static void LockCursor()
    {
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }
}
