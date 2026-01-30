using UnityEngine;
using System.Collections;

#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
using UnityEngine.InputSystem;
#endif

public class PlayerDash : MonoBehaviour
{
    [Header("Dash Settings")]
    public float dashDistance = 1.0f;
    public float dashDuration = 0.15f;
    public float cooldown = 1.0f;

    [Header("Tilt-to-Dash Settings")]
    public float tiltThreshold = 0.25f; // how much tilt required to dash

    private float lastDashTime;
    private bool isDashing = false;
    private Transform playerRoot;

    void Start()
    {
        playerRoot = transform.parent != null ? transform.parent : transform;
    }

    void Update()
    {
        if (!CanDash()) return;

        bool dashLeft = false;
        bool dashRight = false;

        // ---------- PC: SPACE ----------
#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
        if (Keyboard.current != null && Keyboard.current.spaceKey.wasPressedThisFrame)
#else
        if (Input.GetKeyDown(KeyCode.Space))
#endif
        {
            dashRight = true;
        }

        // ---------- ANDROID: TILT ----------
#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
        if (Accelerometer.current != null)
        {
            Vector3 tilt = Accelerometer.current.acceleration.ReadValue();

            if (tilt.x > tiltThreshold)
                dashRight = true;
            else if (tilt.x < -tiltThreshold)
                dashLeft = true;
        }
#else
        // Legacy fallback
        if (Input.acceleration.x > tiltThreshold)
            dashRight = true;
        else if (Input.acceleration.x < -tiltThreshold)
            dashLeft = true;
#endif

        // perform the dash
        if (dashRight)
            StartCoroutine(DashRoutine(Camera.main.transform.right));

        if (dashLeft)
            StartCoroutine(DashRoutine(-Camera.main.transform.right));
    }

    bool CanDash()
    {
        return !isDashing && (Time.time - lastDashTime > cooldown) && Camera.main != null && playerRoot != null;
    }

    IEnumerator DashRoutine(Vector3 dir)
    {
        isDashing = true;
        lastDashTime = Time.time;

        Vector3 start = playerRoot.position;
        Vector3 target = start + dir.normalized * dashDistance;

        float t = 0f;
        while (t < dashDuration)
        {
            t += Time.deltaTime;
            playerRoot.position = Vector3.Lerp(start, target, t / dashDuration);
            yield return null;
        }

        isDashing = false;
    }
}
