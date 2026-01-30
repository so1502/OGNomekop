using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;

using TMPro;
using UnityEngine.UI;

using UnityEngine.InputSystem;
using UnityEngine.InputSystem.EnhancedTouch;
using Touch = UnityEngine.InputSystem.EnhancedTouch.Touch;

public class ARTapToPlaceBoard : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private ARRaycastManager raycastManager;
    [SerializeField] private Transform boardRoot;
    [SerializeField] private Camera arCamera;

    [Header("Optional - Base Marker (Cube)")]
    [Tooltip("If assigned, will be hidden after placement (because you already have UI reticle).")]
    [SerializeField] private GameObject baseMarkerCube;

    [Header("Editor Test")]
    [SerializeField] private float editorPlaceDistance = 2.0f;

    [Header("Placement UI")]
    [SerializeField] private TMP_Text placementHintText;
    [SerializeField] private Image reticleImage;
    [SerializeField] private Color cantPlaceColor = Color.white;
    [SerializeField] private Color canPlaceColor = Color.green;

    static readonly List<ARRaycastHit> hits = new();
    private bool placed;

    void Start()
    {
        placed = false;

        if (boardRoot != null)
            boardRoot.gameObject.SetActive(false);

        // marker cube (optional): show during scan if you want, but default is on
        if (baseMarkerCube != null)
            baseMarkerCube.SetActive(true);

        if (reticleImage != null) reticleImage.raycastTarget = false;
        if (placementHintText != null) placementHintText.raycastTarget = false;

        Debug.Log("ARTapToPlaceBoard started (board hidden until placement).");
    }

    void OnEnable() => EnhancedTouchSupport.Enable();
    void OnDisable() => EnhancedTouchSupport.Disable();

    void UpdatePlacementUI()
    {
        if (placementHintText == null && reticleImage == null) return;

        Vector2 center = new Vector2(Screen.width * 0.5f, Screen.height * 0.5f);
        bool canPlace = raycastManager.Raycast(center, hits, TrackableType.PlaneWithinPolygon);

        if (placementHintText != null)
            placementHintText.text = canPlace ? "Tap to place" : "Move phone to find a surface";

        if (reticleImage != null)
            reticleImage.color = canPlace ? canPlaceColor : cantPlaceColor;
    }

    void Update()
    {
        if (placed) return;

        if (raycastManager == null || boardRoot == null || arCamera == null)
        {
            Debug.LogWarning("Placement missing references! Assign RaycastManager, BoardRoot, and ARCamera.");
            return;
        }

        UpdatePlacementUI();

#if UNITY_EDITOR
        if (Keyboard.current != null && Keyboard.current.pKey.wasPressedThisFrame)
        {
            PlaceBoardInFrontOfCamera_Editor();
            return;
        }
#endif

        if (Touch.activeTouches.Count == 0) return;

        var touch = Touch.activeTouches[0];
        if (touch.phase != UnityEngine.InputSystem.TouchPhase.Began)
            return;

        Vector2 tapPos = touch.screenPosition;

        if (raycastManager.Raycast(tapPos, hits, TrackableType.PlaneWithinPolygon))
        {
            Pose pose = hits[0].pose;

            boardRoot.SetPositionAndRotation(pose.position, pose.rotation);

            // Face board toward camera (yaw only)
            Vector3 forward = arCamera.transform.forward;
            forward.y = 0f;
            if (forward.sqrMagnitude > 0.001f)
                boardRoot.rotation = Quaternion.LookRotation(forward);

            boardRoot.gameObject.SetActive(true);
            placed = true;

            if (placementHintText != null) placementHintText.gameObject.SetActive(false);
            if (reticleImage != null) reticleImage.gameObject.SetActive(false);

            // ✅ hide cube marker after placement (optional)
            if (baseMarkerCube != null) baseMarkerCube.SetActive(false);

            Debug.Log("✅ BOARD PLACED at " + pose.position);
            GameManager.Instance?.StartGame();
        }
        else
        {
            Debug.Log("❌ Tap detected, but no AR plane hit at tap position");
        }
    }

#if UNITY_EDITOR
    private void PlaceBoardInFrontOfCamera_Editor()
    {
        Vector3 pos = arCamera.transform.position + arCamera.transform.forward * editorPlaceDistance;

        boardRoot.position = pos;

        Vector3 forward = arCamera.transform.forward;
        forward.y = 0f;
        if (forward.sqrMagnitude > 0.001f)
            boardRoot.rotation = Quaternion.LookRotation(forward);

        boardRoot.gameObject.SetActive(true);
        placed = true;

        if (placementHintText != null) placementHintText.gameObject.SetActive(false);
        if (reticleImage != null) reticleImage.gameObject.SetActive(false);

        if (baseMarkerCube != null) baseMarkerCube.SetActive(false);

        Debug.Log("✅ EDITOR PLACE (P) at " + pos);
        GameManager.Instance?.StartGame();
    }
#endif
}
