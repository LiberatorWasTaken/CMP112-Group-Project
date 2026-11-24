using UnityEngine;

public class ThirdPersonCamera : MonoBehaviour
{
    [Header("References")]
    public Transform target;

    [Header("Camera Settings")]
    public float distance = 5f;
    public float sensitivity = 2f;
    public float minAngle = -30f;
    public float maxAngle = 70f;
    public float smoothSpeed = 15f;

    private float yaw;
    private float pitch;

    void Start()
    {

        // Initialise camera rotation
        Vector3 angles = transform.eulerAngles;

        yaw = angles.y;
        pitch = angles.x;

        // Lock and hide cursor
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    void LateUpdate()
    {
        if (target == null)
            return;

        // Mouse input
        yaw += Input.GetAxis("Mouse X") * sensitivity;
        pitch -= Input.GetAxis("Mouse Y") * sensitivity;

        // Limit vertical rotation
        pitch = Mathf.Clamp(pitch, minAngle, maxAngle);

        // Calculate camera rotation
        Quaternion rotation = Quaternion.Euler(
            pitch,
            yaw,
            0f
        );

        // Calculate camera position
        Vector3 offset = rotation * new Vector3(
            0f,
            0f,
            -distance
        );

        Vector3 desiredPosition = target.position + offset;

        // Smoothly move camera
        transform.position = Vector3.Lerp(
            transform.position,
            desiredPosition,
            smoothSpeed * Time.deltaTime
        );

        transform.rotation = rotation;
    }
}