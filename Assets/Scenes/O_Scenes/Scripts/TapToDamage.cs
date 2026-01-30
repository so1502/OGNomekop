using UnityEngine;

#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
using UnityEngine.InputSystem;
#endif

public class TapToDamage : MonoBehaviour
{
    [Header("References")]
    public Camera arCamera;
    public float rayDistance = 50f;
    public int damagePerTap = 1;
    public LayerMask enemyLayerMask = ~0; // Default to everything if not set

    void Start()
    {
        if (arCamera == null) arCamera = Camera.main;
    }

    void Update()
    {
#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
        // Mouse click (Editor / PC)
        if (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame)
        {
            Vector2 pos = Mouse.current.position.ReadValue();
            DetectHit(pos);
        }

        // Touch (Android / iOS)
        if (Touchscreen.current != null)
        {
            foreach (var t in Touchscreen.current.touches)
            {
                if (t.press.wasPressedThisFrame)
                {
                    Vector2 pos = t.position.ReadValue();
                    DetectHit(pos);
                    break;
                }
            }
        }
#else
        // Old Input System
        if (Input.GetMouseButtonDown(0))
            DetectHit(Input.mousePosition);

        if (Input.touchCount > 0 && Input.touches[0].phase == TouchPhase.Began)
            DetectHit(Input.touches[0].position);
#endif
    }

    void DetectHit(Vector2 screenPos)
    {
        if (arCamera == null) arCamera = Camera.main;
        if (arCamera == null) return;

        Ray ray = arCamera.ScreenPointToRay(new Vector3(screenPos.x, screenPos.y, 0f));
        
        // RaycastAll: Shoot THROUGH invisible walls/floors to find the enemy behind them
        RaycastHit[] hits = Physics.RaycastAll(ray, rayDistance, enemyLayerMask);
        
        foreach (var hit in hits)
        {
            // First check if we hit an enemy directly
            var enemy = hit.collider.GetComponentInParent<EnemyController>();
            if (enemy != null)
            {
                enemy.TakeDamage(damagePerTap);
                Debug.Log($"<color=green>HIT:</color> {enemy.name} at {hit.distance:F1}m.");
                
                // Spawn hit effect if you have one (optional)
                // Instantiate(hitEffect, hit.point, Quaternion.LookRotation(hit.normal));
                
                // Stop after hitting one enemy (so we don't pierce through multiple enemies)
                return;
            }
        }
    }
}
