using UnityEngine;
using System.Collections;
using System.Collections.Generic;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;

public class EnemyController : MonoBehaviour
{
    [Header("Stats")]
    public int maxHealth = 3;
    private int currentHealth;
    private bool isAlive = true;
    
    [Header("Visual Effects")]
    public GameObject bloodEffectPrefab; // NEW: Drag Blood Prefab here

    [Header("Shooting")]
    public float shootInterval = 2.0f;
    public float shootIntervalJitter = 0.4f;
    public GameObject projectilePrefab;
    public float projectileSpeed = 3.0f;
    public Transform projectileSpawn;
    public string throwTriggerName = "Throw";

    [Header("Movement (Horizontal planes only, visible targets)")]
    public float moveSpeed = 0.8f;
    public float moveChangeIntervalMin = 0.8f;
    public float moveChangeIntervalMax = 1.6f;

    [Tooltip("If enemy goes offscreen, it will pick a new destination in view.")]
    public bool recenterIfOffscreen = true;

    [Header("Spawn/Move Target Sampling")]
    [Tooltip("How many tries to find a plane point in view for a new destination.")]
    public int planeSampleTries = 25;

    [Range(0.00f, 0.30f)]
    public float viewportMargin = 0.12f;

    [Header("Shot Spread")]
    public float spreadHorizontalDegrees = 5f;
    public float spreadVerticalDegrees = 5f;

    [Header("Distance from Player")]
    [Tooltip("Enemy will not go closer than this distance to camera.")]
    public float minDistanceFromCamera = 1.5f;

    [Header("Model Corrections")]
    [Tooltip("Adjust this to fix flying/sinking models (Negative = go down, Positive = go up).")]
    public float modelHeightCorrection = 0.0f;

    // refs
    private Transform targetCamera;
    private Camera cam;
    private ARRaycastManager raycastManager;
    private ARPlaneManager planeManager;

    // movement state
    private Vector3 targetWorldPos;
    private float nextMoveTime;

    private Animator anim;
    private Coroutine shootRoutine;

    static readonly List<ARRaycastHit> hits = new();

    [Header("Offscreen Rules")]
    [Tooltip("If true: enemy will FREEZE (stop moving/shooting) after grace time offscreen.")]
    public bool freezeWhenOffscreen = true;

    [Tooltip("How long it can be offscreen before freezing (prevents micro jitter freeze).")]
    public float offscreenGraceSeconds = 0.35f;

    [Tooltip("How long to wait offscreen before auto-despawning to free up slots.")]
    public float maxOffscreenDuration = 5.0f; // Reduced from 20.0 to 5.0

    private float offscreenSince = -1f;

    // Stabilizacja wysokości (żeby nie "pompowało" Y przy szumie plane)
    private bool hasLockedY = false;
    private float lockedY = 0f;

    // Hit feedback
    private Coroutine hitFeedbackCo;
    private Renderer[] renderers;
    private Color[] originalColors;

    // =========================
    // INIT
    // =========================
    void Awake()
    {
        anim = GetComponentInChildren<Animator>();
        renderers = GetComponentsInChildren<Renderer>();
        if (renderers != null)
        {
            originalColors = new Color[renderers.Length];
            for(int i=0; i<renderers.Length; i++)
            {
                if(renderers[i].material.HasProperty("_Color"))
                   originalColors[i] = renderers[i].material.color;
            }
        }
    }

    // Called by GameManager after Instantiate
    public void InitForPlanes(Transform arCam, ARRaycastManager rayMgr, ARPlaneManager planeMgr, float margin)
    {
        targetCamera = arCam;
        if (targetCamera != null) cam = targetCamera.GetComponent<Camera>();

        raycastManager = rayMgr;
        planeManager = planeMgr;
        viewportMargin = margin;
        
        // AUTO-CORRECTION: Apply height fix based on name if not set manually
        AutoApplyHeightCorrection();
        
        // Apply correction
        if (Mathf.Abs(modelHeightCorrection) > 0.001f)
        {
            float scale = transform.localScale.y; // Scale adjustment just in case
            transform.position += Vector3.up * (modelHeightCorrection * scale);
        }

        currentHealth = maxHealth;
        isAlive = true;

        // lock Y on init (enemy starts where spawned + correction)
        lockedY = transform.position.y;
        hasLockedY = true;

        // start: pick a target near lower-center (bardziej realne dla podłogi)
        PickNewDestinationOnPlane(forceCenter: true);

        if (shootRoutine != null)
            StopCoroutine(shootRoutine);

        shootRoutine = StartCoroutine(ShootLoop());
    }
    
    void AutoApplyHeightCorrection()
    {
        // SIMPLE "HALF-HEIGHT" LOGIC (Same as Trees)
        // If Pivot is Center, and we want Pivot on Ground -> Move UP?
        // But user says Trees worked with Move DOWN (-height/2).
        // So we presume the same coordinate reality here.
        
        CapsuleCollider cap = GetComponent<CapsuleCollider>();
        if (cap != null)
        {
            float h = cap.height * transform.localScale.y; // World height
            
            // Reverting to HALF height now that GameManager is fixed.
            float offset = h * 0.5f; 
            
            // Move DOWN by half height
            transform.position -= new Vector3(0, offset, 0);
            
            Debug.Log($"[Half-Height Fix] {name}: Shifted Y by -{offset:F2}m (Total H: {h:F2}m)");
        }
        else
        {
            // Fallback for enemies without collider (e.g. Enemy 5 maybe?)
            // Just apply a generic drop
            transform.position -= new Vector3(0, 1.0f, 0); 
        }
    }

    // =========================
    // UPDATE
    // =========================
    void Update()
    {
        if (!isAlive || targetCamera == null || cam == null)
            return;

        bool visible = IsVisibleToCamera();

        // Offscreen handling -> FREEZE after grace time
        if (!visible)
        {
            if (offscreenSince < 0f) offscreenSince = Time.time;

            if (freezeWhenOffscreen && Time.time - offscreenSince >= offscreenGraceSeconds)
            {
                // freeze: do nothing (no move, no recenter)
                
                // check for despawn
                if (Time.time - offscreenSince >= maxOffscreenDuration)
                {
                    DespawnSelf();
                }
                return; 
            }
        }
        else
        {
            offscreenSince = -1f;
        }

        // offscreen -> recenter destination to visible plane (tylko jeśli nie zamrożony)
        if (recenterIfOffscreen && !visible)
            PickNewDestinationOnPlane(forceCenter: true);

        if (Time.time >= nextMoveTime)
            PickNewDestinationOnPlane(forceCenter: false);

        // move toward target on world plane point (Y stabilne)
        // But first check if we're too close to camera - if so, STOP moving closer
        float distToCamera = Vector3.Distance(
            new Vector3(transform.position.x, 0, transform.position.z),
            new Vector3(targetCamera.position.x, 0, targetCamera.position.z));
        
        if (distToCamera <= minDistanceFromCamera)
        {
            // At minimum distance - don't move, just face camera and attack
            // Stay in place
        }
        else
        {
            // Move towards target (which should be towards player)
            Vector3 next = Vector3.MoveTowards(transform.position, targetWorldPos, Time.deltaTime * moveSpeed);
            if (hasLockedY) next.y = lockedY;
            transform.position = next;
        }

        // face camera yaw-only
        Vector3 toCam = targetCamera.position - transform.position;
        toCam.y = 0f;
        if (toCam.sqrMagnitude > 0.0001f)
            transform.rotation = Quaternion.LookRotation(toCam);
    }

    // Lock Y position after animation updates to prevent "jumping" during throw
    void LateUpdate()
    {
        if (hasLockedY && isAlive)
        {
            Vector3 pos = transform.position;
            // Force Y to the spawn height (floor level)
            pos.y = lockedY;
            transform.position = pos;
        }
    }

    // =========================
    // VISIBILITY
    // =========================
    bool IsVisibleToCamera()
    {
        // Safety check
        if (cam == null) return false;
        
        Vector3 vp = cam.WorldToViewportPoint(transform.position);
        
        // Must be in front of camera
        if (vp.z <= 0f) return false;
        
        // Must be FULLY visible with margin (not just peeking)
        // Require position to be well within viewport (margin of 0.1 = 10% from edges)
        float margin = 0.15f;
        bool inViewport = vp.x >= margin && vp.x <= (1f - margin) && 
                          vp.y >= margin && vp.y <= (1f - margin);
        
        return inViewport;
    }
    
    // Stricter check - enemy must be visible on screen to attack
    bool IsFullyVisibleToAttack()
    {
        if (cam == null) 
        {
            return false;
        }
        
        Vector3 vp = cam.WorldToViewportPoint(transform.position);
        
        // Must be in front of camera and on screen
        return vp.z > 0f && vp.x >= 0.05f && vp.x <= 0.95f && vp.y >= 0.05f && vp.y <= 0.95f;
    }

    // =========================
    // PLANE TARGET PICKING
    // =========================
    bool IsHorizontalPlaneHit(in ARRaycastHit hit)
    {
        if (planeManager == null) return true;

        var plane = planeManager.GetPlane(hit.trackableId);

        // Dla PlaneEstimated plane może być null -> wtedy dopuszczamy (nie blokujemy)
        if (plane == null) return true;

        return plane.alignment == PlaneAlignment.HorizontalUp ||
               plane.alignment == PlaneAlignment.HorizontalDown;
    }

    void PickNewDestinationOnPlane(bool forceCenter)
    {
        // if no raycastManager, just fallback
        if (raycastManager == null)
        {
            FallbackStepForward();
            return;
        }

        for (int i = 0; i < planeSampleTries; i++)
        {
            float vx, vy;

            if (forceCenter)
            {
                // bliżej centrum, ale trochę niżej (podłoga częściej tam “jest”)
                vx = 0.5f + Random.Range(-0.18f, 0.18f);
                vy = 0.62f + Random.Range(-0.10f, 0.10f);
            }
            else
            {
                vx = Random.Range(viewportMargin, 1f - viewportMargin);

                float vyMin = 0.25f;
                float vyMax = 0.70f;
                vy = Random.Range(vyMin, vyMax);

            }

            vx = Mathf.Clamp01(vx);
            vy = Mathf.Clamp01(vy);

            Vector2 screen = new Vector2(vx * Screen.width, vy * Screen.height);

            // zostawiamy PlaneEstimated, bo chcesz “działa jak nie ma plane”
            if (raycastManager.Raycast(screen, hits, TrackableType.PlaneWithinPolygon | TrackableType.PlaneEstimated))
            {
                for (int h = 0; h < hits.Count; h++)
                {
                    if (!IsHorizontalPlaneHit(hits[h])) continue;

                    targetWorldPos = hits[h].pose.position;

                    // KEY FIX: stabilizuj Y (nie “pompować” wysokości)
                    float y = hasLockedY ? lockedY : transform.position.y;
                    targetWorldPos.y = y;
                    
                    // Check if this destination is too close to camera
                    float distToTarget = Vector3.Distance(
                        new Vector3(targetWorldPos.x, 0, targetWorldPos.z),
                        new Vector3(targetCamera.position.x, 0, targetCamera.position.z));
                    
                    if (distToTarget < minDistanceFromCamera)
                    {
                        // Skip this point, try another
                        continue;
                    }

                    nextMoveTime = Time.time + Random.Range(moveChangeIntervalMin, moveChangeIntervalMax);
                    return;
                }
            }
        }

        // If we failed to find a plane in view, fallback
        FallbackStepForward();
    }

    void FallbackStepForward()
    {
        if (targetCamera == null)
        {
            // nie mamy kamery -> zostań
            targetWorldPos = transform.position;
            nextMoveTime = Time.time + 0.25f;
            return;
        }

        // step a bit forward on world XZ (FIX: wcześniej ustawiałaś target = current pos)
        Vector3 fwd = targetCamera.forward;
        fwd.y = 0f;
        if (fwd.sqrMagnitude < 0.0001f) fwd = transform.forward;
        fwd.Normalize();

        // Move TOWARDS camera (enemy wants to attack)
        targetWorldPos = transform.position - fwd * 0.5f;

        float y = hasLockedY ? lockedY : transform.position.y;
        targetWorldPos.y = y;

        nextMoveTime = Time.time + 0.25f;
    }

    // =========================
    // SHOOTING
    // =========================
    IEnumerator ShootLoop()
    {
        yield return new WaitForSeconds(Random.Range(0f, shootInterval));

        while (isAlive)
        {
            // nie strzelaj jeśli offscreen i “zamrożony”
            if (freezeWhenOffscreen && offscreenSince >= 0f && (Time.time - offscreenSince) >= offscreenGraceSeconds)
            {
                yield return null;
                continue;
            }

            // do not shoot if not FULLY visible on screen
            if (IsFullyVisibleToAttack())
            {
                if (anim != null && !string.IsNullOrEmpty(throwTriggerName))
                    anim.SetTrigger(throwTriggerName);
                else
                    SpawnProjectile();
            }

            float wait = shootInterval + Random.Range(-shootIntervalJitter, shootIntervalJitter);
            yield return new WaitForSeconds(Mathf.Max(0.2f, wait));
        }
    }

    public void SpawnProjectile()
    {
        // Only shoot if FULLY visible on screen
        if (!IsFullyVisibleToAttack()) return;

        if (projectilePrefab == null || targetCamera == null) return;

        Vector3 spawnPos = projectileSpawn
            ? projectileSpawn.position
            : transform.position + transform.forward * 0.3f;

        Vector3 baseDir = (targetCamera.position - spawnPos).normalized;

        Quaternion spread =
            Quaternion.AngleAxis(Random.Range(-spreadHorizontalDegrees, spreadHorizontalDegrees), Vector3.up) *
            Quaternion.AngleAxis(Random.Range(-spreadVerticalDegrees, spreadVerticalDegrees), Vector3.right);

        Vector3 finalDir = (spread * baseDir).normalized;

        GameObject proj = Instantiate(projectilePrefab, spawnPos, Quaternion.LookRotation(finalDir));

        Projectile p = proj.GetComponent<Projectile>();
        if (p != null)
            p.Init(finalDir, projectileSpeed);
    }

    IEnumerator HitFeedbackRoutine()
    {
        // Scale pulse
        Vector3 baseScale = transform.localScale;
        transform.localScale = baseScale * 1.15f;

        // Color flash
        if (renderers != null)
        {
            for (int i = 0; i < renderers.Length; i++)
            {
                if (renderers[i] != null && renderers[i].material.HasProperty("_Color"))
                    renderers[i].material.color = Color.white;
            }
        }

        yield return new WaitForSeconds(0.08f);

        transform.localScale = baseScale;
        if (renderers != null)
        {
            for (int i = 0; i < renderers.Length; i++)
            {
                if (renderers[i] != null && renderers[i].material.HasProperty("_Color"))
                    renderers[i].material.color = originalColors[i];
            }
        }
    }

    // =========================
    // HEALTH / DEATH
    // =========================
    public void TakeDamage(int dmg)
    {
        if (!isAlive) return;
        
        // Spawn BLOOD!
        SpawnBloodEffect();

        currentHealth -= dmg;
        
        // Visual Hit Feedback
        if (hitFeedbackCo != null) StopCoroutine(hitFeedbackCo);
        hitFeedbackCo = StartCoroutine(HitFeedbackRoutine());

        if (currentHealth <= 0)
            Die();
    }
    
    void SpawnBloodEffect()
    {
        // Try to find a good spot (Chest height approx 1.2m up)
        Vector3 bloodPos = transform.position + Vector3.up * 1.2f;
        
        if (bloodEffectPrefab != null)
        {
            GameObject blood = Instantiate(bloodEffectPrefab, bloodPos, transform.rotation);
            Destroy(blood, 1.5f);
        }
        else
        {
            // PROCEDURAL BLOOD (If no prefab assigned)
            GameObject tempBlood = new GameObject("ProceduralBlood");
            tempBlood.transform.position = bloodPos;
            
            ParticleSystem ps = tempBlood.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.startColor = Color.red;
            main.startSize = 0.1f;
            main.startSpeed = 2.0f;
            main.startLifetime = 0.5f;
            main.duration = 0.1f;
            main.loop = false;
            
            var emit = ps.emission;
            emit.enabled = true;
            emit.SetBursts(new ParticleSystem.Burst[] { new ParticleSystem.Burst(0.0f, 10) }); // 10 drops
            
            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = 0.1f;
            
            ps.Play();
            Destroy(tempBlood, 1.0f);
        }
    }

    void Die()
    {
        if (!isAlive) return;

        isAlive = false;

        if (shootRoutine != null)
            StopCoroutine(shootRoutine);

        if (anim != null)
            anim.SetTrigger("Die");

        GameManager.Instance?.EnemyDefeated(this);

        Destroy(gameObject, 1.2f);
    }
    
    // Helper to remove enemy without scoring (e.g. walked away too far)
    void DespawnSelf()
    {
        Debug.Log("Enemy despawned (offscreen/timeout).");
        // Remove from list without adding score
        GameManager.Instance?.EnemyDespawned(this);
        Destroy(gameObject);
    }
}
