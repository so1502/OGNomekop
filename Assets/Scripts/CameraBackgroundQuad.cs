using UnityEngine;

#if UNITY_ANDROID && !UNITY_EDITOR
using UnityEngine.Android;
#endif

[RequireComponent(typeof(MeshRenderer))]
public class CameraBackgroundQuad : MonoBehaviour
{
    public Camera targetCamera;      // leave empty to use Camera.main

    private WebCamTexture _webCamTexture;

    void Start()
    {
        if (targetCamera == null)
            targetCamera = Camera.main;

        // 1) Position & scale quad to fill camera view
        MatchQuadToCamera();

#if UNITY_ANDROID && !UNITY_EDITOR
        // 2) Ask for permission on Android
        if (!Permission.HasUserAuthorizedPermission(Permission.Camera))
        {
            Permission.RequestUserPermission(Permission.Camera);
            Debug.Log("Requested camera permission.");
            return;
        }
#endif

        // 3) Start webcam
        if (WebCamTexture.devices.Length == 0)
        {
            Debug.LogWarning("No camera detected.");
            return;
        }

        WebCamDevice selectedDevice = WebCamTexture.devices[0];

#if UNITY_ANDROID && !UNITY_EDITOR
        // Prefer back camera on Android
        foreach (var dev in WebCamTexture.devices)
        {
            if (!dev.isFrontFacing)
            {
                selectedDevice = dev;
                break;
            }
        }
#endif

        _webCamTexture = new WebCamTexture(selectedDevice.name, Screen.width, Screen.height, 30);

        var renderer = GetComponent<MeshRenderer>();
        renderer.material.mainTexture = _webCamTexture;

        _webCamTexture.Play();
    }

    void MatchQuadToCamera()
    {
        if (targetCamera == null)
            targetCamera = Camera.main;

        // Distance from camera to this quad along forward axis
        float distance = Vector3.Dot(
            transform.position - targetCamera.transform.position,
            targetCamera.transform.forward
        );

        // Size of camera frustum at that distance
        float height = 2f * distance * Mathf.Tan(targetCamera.fieldOfView * 0.5f * Mathf.Deg2Rad);
        float width  = height * targetCamera.aspect;

        // Overscan a bit so we don't see edges
        float overscan = 1.05f;   // 5% bigger than needed
        transform.localScale = new Vector3(width * overscan, height * overscan, 1f);

        // Make quad face camera
        transform.rotation = targetCamera.transform.rotation;
    }

    void OnDisable()
    {
        if (_webCamTexture != null)
            _webCamTexture.Stop();
    }
}
