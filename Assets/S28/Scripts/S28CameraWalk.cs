using UnityEngine;
using UnityEngine.Rendering.Universal;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

// First-person camera controls for the S28 volume demonstration.
[RequireComponent(typeof(Camera), typeof(UniversalAdditionalCameraData))]
public sealed class S28CameraWalk : MonoBehaviour
{
    public Vector3 outsidePosition;
    public Vector3 insidePosition;
    public Vector3 viewDirection = Vector3.forward;
    public float moveSpeed = 2.2f;
    public float turnSpeed = 65f;
    private UniversalAdditionalCameraData cameraData;
    private bool demonstrating;
    private float elapsed;

    private void Awake()
    {
        cameraData = GetComponent<UniversalAdditionalCameraData>();
    }

    public void ResetOutside()
    {
        demonstrating = false;
        transform.position = outsidePosition;
        if (viewDirection.sqrMagnitude > 0.001f)
            transform.rotation = Quaternion.LookRotation(viewDirection, Vector3.up);
    }

    public void StartComparison()
    {
        ResetOutside();
        elapsed = 0f;
        cameraData.renderPostProcessing = false;
        demonstrating = true;
    }

    private void Update()
    {
        bool toggle = false, demo = false, outside = false, inside = false;
        float x = 0f, z = 0f, yaw = 0f, pitch = 0f;
#if ENABLE_INPUT_SYSTEM
        var kb = Keyboard.current;
        if (kb != null)
        {
            toggle = kb.pKey.wasPressedThisFrame;
            demo = kb.rKey.wasPressedThisFrame;
            outside = kb.digit1Key.wasPressedThisFrame;
            inside = kb.digit2Key.wasPressedThisFrame;
            x = (kb.dKey.isPressed ? 1 : 0) - (kb.aKey.isPressed ? 1 : 0);
            z = (kb.wKey.isPressed ? 1 : 0) - (kb.sKey.isPressed ? 1 : 0);
            yaw = (kb.rightArrowKey.isPressed ? 1 : 0) - (kb.leftArrowKey.isPressed ? 1 : 0);
            pitch = (kb.downArrowKey.isPressed ? 1 : 0) - (kb.upArrowKey.isPressed ? 1 : 0);
        }
#elif ENABLE_LEGACY_INPUT_MANAGER
        toggle = Input.GetKeyDown(KeyCode.P);
        demo = Input.GetKeyDown(KeyCode.R);
        outside = Input.GetKeyDown(KeyCode.Alpha1);
        inside = Input.GetKeyDown(KeyCode.Alpha2);
        x = (Input.GetKey(KeyCode.D) ? 1 : 0) - (Input.GetKey(KeyCode.A) ? 1 : 0);
        z = (Input.GetKey(KeyCode.W) ? 1 : 0) - (Input.GetKey(KeyCode.S) ? 1 : 0);
        yaw = (Input.GetKey(KeyCode.RightArrow) ? 1 : 0) - (Input.GetKey(KeyCode.LeftArrow) ? 1 : 0);
        pitch = (Input.GetKey(KeyCode.DownArrow) ? 1 : 0) - (Input.GetKey(KeyCode.UpArrow) ? 1 : 0);
#endif
        if (demo) StartComparison();
        if (outside) ResetOutside();
        if (inside)
        {
            ResetOutside();
            transform.position = insidePosition;
        }
        if (toggle)
        {
            demonstrating = false;
            cameraData.renderPostProcessing = !cameraData.renderPostProcessing;
        }
        if (x != 0 || z != 0 || yaw != 0 || pitch != 0) demonstrating = false;
        if (demonstrating)
        {
            elapsed += Time.unscaledDeltaTime;
            // 0–2 s: OFF; 2–4 s: ON outside; 4–9 s: move inside; 9–11 s: hold.
            cameraData.renderPostProcessing = elapsed >= 2f;
            float t = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(4f, 9f, elapsed));
            transform.position = Vector3.Lerp(outsidePosition, insidePosition, t);
            if (elapsed >= 11f) demonstrating = false;
            return;
        }
        float dt = Time.unscaledDeltaTime;
        Vector3 forward = Vector3.ProjectOnPlane(transform.forward, Vector3.up).normalized;
        Vector3 right = Vector3.ProjectOnPlane(transform.right, Vector3.up).normalized;
        transform.position += Vector3.ClampMagnitude(forward * z + right * x, 1f) * moveSpeed * dt;
        if (yaw != 0) transform.Rotate(Vector3.up, yaw * turnSpeed * dt, Space.World);
        if (pitch != 0)
        {
            Vector3 angles = transform.eulerAngles;
            float current = Mathf.DeltaAngle(0, angles.x);
            transform.rotation = Quaternion.Euler(Mathf.Clamp(current + pitch * turnSpeed * dt, -65, 65), angles.y, 0);
        }
    }
}
