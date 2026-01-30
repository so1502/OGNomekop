using UnityEngine;
using System.Collections;
using System.Collections.Generic;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;
using Unity.XR.CoreUtils; // Needed for XROrigin

public class GameManager : MonoBehaviour
{
    public static GameManager Instance;

    public enum GameState { Scan, Play, GameOver }
    public GameState currentState = GameState.Scan;

    [Header("Gameplay Refs")]
    public GameObject[] enemyPrefabs;

    [Header("AR")]
    public ARRaycastManager raycastManager;
    public ARPlaneManager planeManager;
    public Transform arCamera;
    
    [Tooltip("Reference to AROcclusionManager - will be disabled during gameplay to prevent enemy clipping.")]
    public AROcclusionManager occlusionManager;
    
    [Tooltip("Disable AR occlusion during gameplay (fixes enemy clipping issue).")]
    public bool disableOcclusionDuringGame = true;

    public PlayerHealth playerHealth;

    [Header("Spawn: Visible horizontal planes only")]
    [Tooltip("How many tries to find a visible horizontal-plane point.")]
    public int visibleSpawnTries = 30;

    [Range(0.00f, 0.30f)]
    public float viewportMargin = 0.12f;

    [Header("Spawn Distance")]
    [Tooltip("Minimum distance from camera to spawn enemy.")]
    public float minSpawnDistance = 12.0f; // Significantly increased
    
    [Tooltip("Maximum distance from camera to spawn enemy.")]
    public float maxSpawnDistance = 18.0f; // Significantly increased 
    
    [Header("Enemy Scale & Position")]
    [Tooltip("Scale multiplier for spawned enemies (1.0 = normal, 2.0 = double size).")]
    public float enemyScaleMultiplier = 0.75f; // Reduced from 1.0 to 0.75 
    
    [Tooltip("Height offset to add so enemy feet are on ground (adjust based on model pivot).")]
    public float enemyHeightOffset = 0.0f;

    [Header("Fallback")]
    public float fallbackMaxDistance = 4.0f;
    public float fallbackMinDistance = 1.2f;

    [Header("Difficulty (base values)")]
    public float baseShootInterval = 2.0f;
    public float minShootInterval = 0.8f;
    public float shootIntervalStep = 0.15f;

    public float baseProjectileSpeed = 3.0f;
    public float maxProjectileSpeed = 8.0f;
    public float projectileSpeedStep = 0.5f;

    [Header("Level / Enemy Count")]
    [Range(1, 3)]
    public int maxSimultaneousEnemies = 1;

    [Header("Spawn Loop (fix for AR plane loss / despawns)")]
    [Tooltip("If true, GameManager will constantly ensure maxSimultaneousEnemies are present.")]
    public bool useSpawnLoop = true;

    [Tooltip("How often to try to refill enemies.")]
    public float spawnCheckInterval = 0.7f;

    private Coroutine spawnLoop;

    private readonly List<EnemyController> aliveEnemies = new();
    private int score = 0;
    public int Score => score;

    static readonly List<ARRaycastHit> hits = new();

    // Zapamiętanie “ziemi” dla fallbacków bez plane (żeby nie było w powietrzu)
    private bool hasGroundY = false;
    private float groundY = 0f;

    [Header("Editor Simulation (for testing without AR)")]
    [Tooltip("Enable simulation mode for Editor testing.")]
    public bool editorSimulationMode = true;
    
    [Tooltip("Ground Y level for Editor simulation (e.g. -1.5 to simulate floor below camera).")]
    public float editorGroundY = -1.5f;
    
    [Tooltip("Simulate a test plane in Editor for environment spawning.")]
    public bool editorSimulatePlane = true;
    
    [Tooltip("Size of simulated test plane.")]
    public float editorPlaneSize = 20f;

    [Header("Virtual World (Trees, Bushes, etc.)")]
    [Tooltip("Prefabs to randomly spawn on detected planes (trees, bushes, rocks, etc.)")]
    public GameObject[] environmentPrefabs;
    
    [Tooltip("Maximum number of environment objects to spawn.")]
    public int maxEnvironmentObjects = 8; // Reduced from 20 to 8
    
    [Tooltip("Minimum distance between environment objects.")]
    public float minDistanceBetweenObjects = 3.0f; // Increased from 1.0 to 3.0
    
    [Tooltip("How often to try spawning new environment objects (seconds).")]
    public float environmentSpawnInterval = 2.0f;
    
    [Tooltip("Minimum distance from camera to spawn environment.")]
    public float minEnvironmentDistance = 3.0f;
    
    [Tooltip("Maximum distance from camera to spawn environment.")]
    public float maxEnvironmentDistance = 6.0f;
    
    [Tooltip("Scale multiplier for environment objects (0.25 = quarter size).")]
    public float environmentScaleMultiplier = 0.12f; // Reduced to 0.12
    
    // Permanent list of spawned environment objects
    private readonly List<GameObject> spawnedEnvironment = new();
    private Coroutine environmentSpawnLoop;

    private ARAnchorManager anchorManager; // NEW reference

    void Awake()
    {
        if (Instance == null) Instance = this;
        else if (Instance != this) Destroy(gameObject);
        
        arCamera = GameObject.FindWithTag("MainCamera")?.transform;

        // BRUTE FORCE FIND - Most Robust Method
        // Just find the components wherever they are in the scene
        anchorManager = FindAnyObjectByType<ARAnchorManager>();
        planeManager = FindAnyObjectByType<ARPlaneManager>();
        raycastManager = FindAnyObjectByType<ARRaycastManager>();
        occlusionManager = FindAnyObjectByType<AROcclusionManager>();
            
        // Disable occlusion if needed
        if (occlusionManager != null && disableOcclusionDuringGame)
        {
            occlusionManager.requestedEnvironmentDepthMode = EnvironmentDepthMode.Disabled;
            occlusionManager.requestedHumanDepthMode = HumanSegmentationDepthMode.Disabled;
            occlusionManager.requestedHumanStencilMode = HumanSegmentationStencilMode.Disabled;
            occlusionManager.enabled = false;
        }
    }

    void OnEnable()
    {
        if (planeManager != null)
            planeManager.planesChanged += OnPlanesChanged;
    }

    void OnDisable()
    {
        if (planeManager != null)
            planeManager.planesChanged -= OnPlanesChanged;
    }

    void OnPlanesChanged(ARPlanesChangedEventArgs args)
    {
        // Only hide new planes during PLAY. Let them be visible in SCAN.
        if (currentState == GameState.Play)
        {
            foreach (var plane in args.added) HidePlaneVisuals(plane);
            foreach (var plane in args.updated) HidePlaneVisuals(plane);
        }
    }

    void Start() => EnterScanState();

    public void SetEnemyCount(int count)
    {
        maxSimultaneousEnemies = Mathf.Clamp(count, 1, 3);
        // SpawnLoop will fill automatically
    }

    void EnterScanState()
    {
        currentState = GameState.Scan;
        score = 0;
        UIManager.Instance?.UpdateScore(score);
        UIManager.Instance?.ShowGameOver(false);
        Debug.Log("STATE: Scan - Mapping floor (visible).");
        
        // SHOW planes so user can debug map
        ShowPlaneVisualizations();
        
        // Start spawning environment while scanning
        if (environmentSpawnLoop != null) StopCoroutine(environmentSpawnLoop);
        environmentSpawnLoop = StartCoroutine(EnvironmentSpawnLoop());
    }

    public void StartGame()
    {
        // ... (existing logic)
        // Load difficulty from PlayerPrefs (set by StartScreen)
        int desiredCount = PlayerPrefs.GetInt("EnemyCount", 1);
        maxSimultaneousEnemies = Mathf.Clamp(desiredCount, 1, 3);

        CleanupScene();

        currentState = GameState.Play;
        score = 0;
        UIManager.Instance?.UpdateScore(score);
        UIManager.Instance?.ShowGameOver(false);
        playerHealth?.ResetHealth();
        
        // CRITICAL: Disable AR occlusion to prevent enemies from being clipped
        if (disableOcclusionDuringGame && occlusionManager != null)
        {
            occlusionManager.requestedEnvironmentDepthMode = EnvironmentDepthMode.Disabled;
            Debug.Log("AR Occlusion disabled for gameplay.");
        }

        Debug.Log("STATE: Play | Enemies=" + maxSimultaneousEnemies);
        
        // HIDE plane visualizations during gameplay
        HidePlaneVisualizations();

        if (useSpawnLoop)
        {
            if (spawnLoop != null) StopCoroutine(spawnLoop);
            spawnLoop = StartCoroutine(SpawnLoop());
        }
        else
        {
            for (int i = 0; i < maxSimultaneousEnemies; i++)
                SpawnEnemy();
        }
    }
    
    // ...

    // Helper to spawn environment with RIGID ANCHOR
    void SpawnEnvironment(GameObject prefab, Vector3 pos, ARPlane plane = null)
    {
        Quaternion rot = Quaternion.Euler(0, Random.Range(0, 360), 0);
        
        GameObject finalObj = null;

        // METHOD A: Attach to Plane
        if (plane != null && anchorManager != null)
        {
            var pose = new Pose(pos, rot);
            ARAnchor anchor = anchorManager.AttachAnchor(plane, pose);
            if (anchor != null)
            {
                finalObj = Instantiate(prefab, anchor.transform);
                finalObj.transform.localPosition = Vector3.zero;
                finalObj.transform.localRotation = Quaternion.identity;
            }
        }

        // METHOD B: Fallback
        if (finalObj == null)
        {
            finalObj = Instantiate(prefab, pos, rot);
            if (finalObj.GetComponent<ARAnchor>() == null)
                finalObj.AddComponent<ARAnchor>();
        }

        spawnedEnvironment.Add(finalObj);
        finalObj.transform.localScale = Vector3.one * environmentScaleMultiplier;

        // --- AUTO HEIGHT CORRECTION (The "User Logic" Fix) ---
        // Measure the object and shift it down by half its height
        // This assumes Pivot is in the CENTER of the mesh.
        Renderer rend = finalObj.GetComponentInChildren<Renderer>();
        if (rend != null)
        {
            // We need unscaled height relative to the object root?
            // Actually simpler: just take bounds global Y size
            float height = rend.bounds.size.y; 
            
            // Shift DOWN by half height
            finalObj.transform.position -= new Vector3(0, height * 0.5f, 0);
            
            Debug.Log($"Auto-Corrected {finalObj.name} height by -{height * 0.5f:F2}m (Total H: {height:F2}m)");
        }
    }

    // ...

    void ShowPlaneVisualizations()
    {
        if (planeManager == null) return;
        foreach (var plane in planeManager.trackables)
        {
            // Re-enable Visualizer
            var visualizer = plane.GetComponent<UnityEngine.XR.ARFoundation.ARPlaneMeshVisualizer>();
            if (visualizer != null) visualizer.enabled = true;

            // Re-enable Renderers
            var meshRenderer = plane.GetComponent<MeshRenderer>();
            if (meshRenderer != null) meshRenderer.enabled = true;
            
            var lineRenderer = plane.GetComponent<LineRenderer>();
            if (lineRenderer != null) lineRenderer.enabled = true;
        }
    }

    void HidePlaneVisualizations()
    {
        if (planeManager == null) return;
        foreach (var plane in planeManager.trackables)
        {
            HidePlaneVisuals(plane);
        }
        Debug.Log("Plane visualizations hidden.");
    }

    void HidePlaneVisuals(ARPlane plane)
    {
        // 1. Disable the Visualizer script first (otherwise it re-enables the mesh)
        var visualizer = plane.GetComponent<UnityEngine.XR.ARFoundation.ARPlaneMeshVisualizer>();
        if (visualizer != null) visualizer.enabled = false;

        // 2. Disable Renderers
        var meshRenderer = plane.GetComponent<MeshRenderer>();
        if (meshRenderer != null) meshRenderer.enabled = false;
        
        var lineRenderer = plane.GetComponent<LineRenderer>();
        if (lineRenderer != null) lineRenderer.enabled = false;
        
        // Disable gameobject? No, we need physics.
    }

    public void PlayerDied()
    {
        Debug.Log("GAME OVER. Final Score = " + score);
        EndGame();
    }

    public void EndGame()
    {
        currentState = GameState.GameOver;

        if (spawnLoop != null)
        {
            StopCoroutine(spawnLoop);
            spawnLoop = null;
        }

        CleanupScene();
        UIManager.Instance?.ShowGameOver(true);
        Debug.Log("STATE: GameOver");
    }

    // =========================
    // SPAWN LOOP (refill)
    // =========================
    IEnumerator SpawnLoop()
    {
        while (currentState == GameState.Play)
        {
            aliveEnemies.RemoveAll(e => e == null);

            if (aliveEnemies.Count < maxSimultaneousEnemies)
            {
                SpawnEnemy();
                // Wait 1 second before spawning the next one (or checking again)
                yield return new WaitForSeconds(1.0f);
            }
            else
            {
                // Already full, check again shortly
                yield return new WaitForSeconds(1.0f);
            }
        }
    }

    // =========================
    // SPAWN: Improved Plane Detection
    // =========================
    // =========================
    // SPAWN: Improved Plane Detection
    // =========================
    
    bool TryGetVisiblePlanePoint(out Vector3 resultPos)
    {
        resultPos = default;
        if (planeManager == null || arCamera == null) return false;

        // STEP 1: Find ANY horizontal plane to get ground Y level
        float? detectedY = null;
        
        foreach (var plane in planeManager.trackables)
        {
            if (plane.alignment == PlaneAlignment.HorizontalUp ||
                plane.alignment == PlaneAlignment.HorizontalDown)
            {
                detectedY = plane.center.y;
                break;
            }
        }
        
        // If no plane found, can't spawn
        if (!detectedY.HasValue)
            return false;
        
        // Store ground Y for future use
        groundY = detectedY.Value;
        hasGroundY = true;
        
        // STEP 2: Calculate spawn position IN FRONT of camera at detected Y level
        Vector3 camFwd = arCamera.forward;
        camFwd.y = 0;
        
        // Add random spread (-45 to 45 degrees) so enemies don't stack
        camFwd = Quaternion.Euler(0, Random.Range(-45f, 45f), 0) * camFwd;
        
        if (camFwd.sqrMagnitude < 0.001f) 
            camFwd = Vector3.forward;
        camFwd.Normalize();
        
        // Spawn at distance in front of camera
        float spawnDist = Random.Range(minSpawnDistance, maxSpawnDistance);
        Vector3 spawnPos = arCamera.position + camFwd * spawnDist;
        
        // Enemy feet on detected plane Y
        spawnPos.y = detectedY.Value;
        
        resultPos = spawnPos;
        Debug.Log($"Spawning enemy at distance {spawnDist:F1}m, Y={detectedY.Value:F2}");
        return true;
    }

    // Old method kept for compatibility if needed, or largely replaced by logic above
    bool IsHorizontalPlaneHit(in ARRaycastHit hit)
    {
        if (planeManager == null) return true;
        var plane = planeManager.GetPlane(hit.trackableId);
        if (plane == null) return true; 
        return plane.alignment == PlaneAlignment.HorizontalUp ||
               plane.alignment == PlaneAlignment.HorizontalDown;
    }

    void SpawnEnemy()
    {
        if (enemyPrefabs == null || enemyPrefabs.Length == 0 || arCamera == null)
            return;

        GameObject enemyPrefab = enemyPrefabs[Random.Range(0, enemyPrefabs.Length)];

        // 1) Reliable Plane Scan (Iterate trackables)
        if (TryGetVisiblePlanePoint(out Vector3 pos))
        {
            if (!hasGroundY) { groundY = pos.y; hasGroundY = true; }
            
            // REMOVED manual offset. Let EnemyController handles its own height relative to pivot.
            // pos.y += enemyHeightOffset * enemyScaleMultiplier;
            
            Quaternion rot = YawLookAtCamera(pos);
            GameObject enemyGO = Instantiate(enemyPrefab, pos, rot);
            ConfigureEnemy(enemyGO);
            return;
        }

        /*
        // 2) Fallback: Random Raycast (Old "Visible" method) - kept as backup
        if (TryGetVisibleHorizontalPlanePointOLD(out Vector3 rayPos))
        {
            if (!hasGroundY) { groundY = rayPos.y; hasGroundY = true; }
            
            // Add height offset so feet are on ground
            rayPos.y += enemyHeightOffset * enemyScaleMultiplier;
            
            Quaternion rot = YawLookAtCamera(rayPos);
            GameObject enemyGO = Instantiate(enemyPrefab, rayPos, rot);
            ConfigureEnemy(enemyGO);
            return;
        }
        */

        /*
        // 3) Last fallback: Floating in front (Fixed Math)
        SpawnFallback(enemyPrefab);
        */
    }

    // Renamed old method to use as backup
    bool TryGetVisibleHorizontalPlanePointOLD(out Vector3 pos)
    {
        pos = default;
        if (raycastManager == null || arCamera == null) return false;

        for (int i = 0; i < visibleSpawnTries; i++)
        {
            float vx = Random.Range(viewportMargin, 1f - viewportMargin);
            float vy = Random.Range(viewportMargin, 0.75f);
            Vector2 screen = new Vector2(vx * Screen.width, vy * Screen.height);

            if (raycastManager.Raycast(screen, hits, TrackableType.PlaneWithinPolygon | TrackableType.PlaneEstimated))
            {
                for (int h = 0; h < hits.Count; h++)
                {
                    if (!IsHorizontalPlaneHit(hits[h])) continue;
                    pos = hits[h].pose.position;
                    return true;
                }
            }
        }
        return false;
    }

    void SpawnFallback(GameObject prefab)
    {
        Vector3 fwd = arCamera.forward;
        fwd.y = 0f;
        
        // Critical Fix: prevent zero vector
        if (fwd.sqrMagnitude < 0.001f) 
        {
            // If camera looking straight down/up, use Camera.up projected or just default forward
            fwd = Vector3.forward; 
        }
        fwd.Normalize();

        float dist = Random.Range(fallbackMinDistance, fallbackMaxDistance);
        Vector3 p2 = arCamera.position + fwd * dist;

        // Use Editor simulation ground Y if in Editor
        #if UNITY_EDITOR
        if (editorSimulationMode)
        {
            p2.y = editorGroundY;
        }
        else
        #endif
        {
            if (hasGroundY) p2.y = groundY;
            else p2.y = arCamera.position.y - 1.2f;
        }
        
        // Add height offset so feet are on ground
        p2.y += enemyHeightOffset * enemyScaleMultiplier;

        Quaternion rot = YawLookAtCamera(p2);
        GameObject enemyGO = Instantiate(prefab, p2, rot);
        ConfigureEnemy(enemyGO);
        
        Debug.LogWarning("Spawned enemy via Fallback (No plane found).");
    }

    Quaternion YawLookAtCamera(Vector3 worldPos)
    {
        Vector3 lookDir = (arCamera.position - worldPos);
        lookDir.y = 0f;
        return (lookDir.sqrMagnitude > 0.001f) ? Quaternion.LookRotation(lookDir) : Quaternion.identity;
    }

    void ConfigureEnemy(GameObject enemyGO)
    {
        // Apply scale multiplier
        enemyGO.transform.localScale *= enemyScaleMultiplier;
        
        var ec = enemyGO.GetComponent<EnemyController>();
        if (ec != null)
        {
            ApplyDifficultyTo(ec);
            ec.InitForPlanes(arCamera, raycastManager, planeManager, viewportMargin);
            aliveEnemies.Add(ec);
        }
    }

    // =========================
    // SCORE / EVENTS
    // =========================
    public void EnemyDefeated(EnemyController ec)
    {
        score++;
        UIManager.Instance?.UpdateScore(score);
        if (ec != null) aliveEnemies.Remove(ec);
        if (score % 5 == 0) IncreaseDifficulty();
    }

    public void EnemyDespawned(EnemyController ec)
    {
        if (ec != null) aliveEnemies.Remove(ec);
    }

    // =========================
    // DIFFICULTY
    // =========================
    void IncreaseDifficulty()
    {
        Debug.Log("Difficulty UP (score=" + score + ")");
    }

    void ApplyDifficultyTo(EnemyController ec)
    {
        int level = Mathf.FloorToInt(score / 5f);
        float shootInterval = Mathf.Max(minShootInterval, baseShootInterval - level * shootIntervalStep);
        float projSpeed = Mathf.Min(maxProjectileSpeed, baseProjectileSpeed + level * projectileSpeedStep);
        ec.shootInterval = shootInterval;
        ec.projectileSpeed = projSpeed;
    }

    // =========================
    // CLEANUP
    // =========================
    void CleanupScene()
    {
        // Clear Enemies
        foreach (var e in aliveEnemies)
            if (e != null) Destroy(e.gameObject);
        aliveEnemies.Clear();
        
        // Clear Projectiles
        CleanupProjectilesOnly();
        
        // Clear Environment (Trees/Bushes) - NEW!
        foreach (var env in spawnedEnvironment)
            if (env != null) Destroy(env);
        spawnedEnvironment.Clear();
    }

    void CleanupProjectilesOnly()
    {
        var allProjectiles = FindObjectsByType<Projectile>(FindObjectsSortMode.None);
        foreach (var p in allProjectiles)
            if (p != null) Destroy(p.gameObject);
    }

    // =========================
    // VIRTUAL WORLD (Environment)
    // =========================
    IEnumerator EnvironmentSpawnLoop()
    {
        // Wait a bit for planes to be detected
        yield return new WaitForSeconds(1.0f);
        
        while (true)
        {
            // Try to spawn environment if we haven't reached max
            if (environmentPrefabs != null && environmentPrefabs.Length > 0 
                && spawnedEnvironment.Count < maxEnvironmentObjects)
            {
                TrySpawnEnvironmentObject();
            }
            
            yield return new WaitForSeconds(environmentSpawnInterval);
        }
    }
    
    void TrySpawnEnvironmentObject()
    {
        if (arCamera == null) return;
        
        Vector3? spawnPoint = null;
        ARPlane chosenPlane = null; // Store detected plane
        
        #if UNITY_EDITOR
        // ... editor simulation ...
        if (editorSimulationMode && editorSimulatePlane)
        {
             // ... simplify just for update ...
            float halfSize = editorPlaneSize / 2f;
            float randomX = arCamera.position.x + Random.Range(-halfSize, halfSize);
            float randomZ = arCamera.position.z + Random.Range(-halfSize, halfSize);
            spawnPoint = new Vector3(randomX, editorGroundY, randomZ);
        }
        else
        #endif
        {
            if (planeManager == null) return;
            
            // Randomize plane order so we don't always pick the first one
            var planes = new List<ARPlane>();
            foreach(var p in planeManager.trackables) planes.Add(p);
            
            if (planes.Count > 0)
            {
                // Try up to 5 times to find a valid point
                for(int i=0; i<5; i++)
                {
                    var plane = planes[Random.Range(0, planes.Count)];
                     if (plane.alignment != PlaneAlignment.HorizontalUp &&
                        plane.alignment != PlaneAlignment.HorizontalDown)
                        continue;
                    
                    spawnPoint = GetRandomPointOnPlane(plane);
                    if (spawnPoint.HasValue) {
                         chosenPlane = plane; // FOUND IT
                         break;
                    }
                }
            }
        }
        
        if (!spawnPoint.HasValue) return;
        Vector3 randomPoint = spawnPoint.Value;
        
        // Check distance from camera
        float distFromCamera = Vector3.Distance(
            new Vector3(randomPoint.x, 0, randomPoint.z),
            new Vector3(arCamera.position.x, 0, arCamera.position.z));
        
        if (distFromCamera < minEnvironmentDistance || distFromCamera > maxEnvironmentDistance)
            return;
        
        // Check distance from other environment objects
        foreach (var obj in spawnedEnvironment)
        {
            if (obj == null) continue;
            float dist = Vector3.Distance(randomPoint, obj.transform.position);
            if (dist < minDistanceBetweenObjects) return; 
        }
        
        // Spawn random environment prefab
        if (environmentPrefabs == null || environmentPrefabs.Length == 0) return;
        
        GameObject prefab = environmentPrefabs[Random.Range(0, environmentPrefabs.Length)];
        
        // Use the new method with PLANE
        SpawnEnvironment(prefab, randomPoint, chosenPlane);
        
        Debug.Log($"Spawned environment object at {randomPoint} on plane {chosenPlane?.trackableId}.");
    }
    
    Vector3 GetRandomPointOnPlane(ARPlane plane)
    {
        // Get plane bounds and pick random point
        Vector3 center = plane.center;
        Vector2 size = plane.size;
        
        // Random offset within plane bounds (simplified - uses rectangular bounds)
        float randomX = Random.Range(-size.x / 2f, size.x / 2f);
        float randomZ = Random.Range(-size.y / 2f, size.y / 2f);
        
        // Transform to world space
        Vector3 localPoint = new Vector3(randomX, 0, randomZ);
        Vector3 worldPoint = plane.transform.TransformPoint(localPoint);
        
        // Use plane's Y
        worldPoint.y = center.y;
        
        return worldPoint;
    }
    
    // Optional: Call this to clear all environment (for game reset)
    public void ClearEnvironment()
    {
        foreach (var obj in spawnedEnvironment)
            if (obj != null) Destroy(obj);
        spawnedEnvironment.Clear();
    }
}
